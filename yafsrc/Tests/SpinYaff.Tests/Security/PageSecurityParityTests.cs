/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Tests.Security;

using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Mvc;

using NSubstitute;

using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Handlers;
using SpinYaff.Core.Model;
using SpinYaff.Core.Pages;
using SpinYaff.Core.Security;
using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Pages;

/// <summary>
/// The page security rules give the same result as the security checks of <c>ForumPage</c> before 30-03 (copied
/// below as <see cref="LegacySecurityCheck"/>), for every page of the forum, every kind of user and the settings that
/// change the checks.
/// </summary>
[TestFixture]
[NonParallelizable]
public class PageSecurityParityTests
{
    /// <summary>
    /// The kinds of users.
    /// </summary>
    public enum UserKind
    {
        Guest,
        Member,
        SuspendedMember,
        Moderator,
        AdminWithoutPageAccess,
        AdminWithPageAccess,
        HostAdmin
    }

    private TestBoardContext board;

    private IActionResult accessDenied;

    private IActionResult loginRedirect;

    private int memberId;

    private int adminId;

    private int grantedAdminId;

    [SetUp]
    public async Task SetUp()
    {
        this.accessDenied = new ForbidResult();
        this.loginRedirect = new RedirectResult("/Account/Login");

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterType<LocalizationProvider>().AsSelf().SingleInstance();
                b.RegisterType<Permissions>().As<IPermissions>().InstancePerLifetimeScope();

                var dateTime = Substitute.For<IDateTimeService>();
                dateTime.GetUserDateTime(Arg.Any<DateTime>()).Returns(c => c.Arg<DateTime>());
                b.RegisterInstance(dateTime).As<IDateTimeService>();
            },
            useDatabase: true);

        this.board.Current.PageLinks = [];

        var links = this.board.LinkBuilder;
        links.AccessDenied().Returns(this.accessDenied);
        links.Redirect(ForumPages.Account_Login).Returns(this.loginRedirect);
        links.Redirect(ForumPages.Account_Login, Arg.Any<object>()).Returns(this.loginRedirect);
        links.RedirectInfoPage(Arg.Any<InfoMessage>()).Returns(c => new RedirectResult($"/Info/{c.Arg<InfoMessage>()}"));

        // the view permission settings: one of each
        this.board.BoardSettings.MembersListViewPermissions = (int)ViewPermissions.RegisteredUsers;
        this.board.BoardSettings.ActiveUsersViewPermissions = (int)ViewPermissions.Nobody;
        this.board.BoardSettings.ProfileViewPermissions = (int)ViewPermissions.Everyone;
        this.board.BoardSettings.SearchPermissions = (int)ViewPermissions.RegisteredUsers;

        this.memberId = this.board.Database.AddUser("Member");
        this.adminId = this.board.Database.AddUser("Admin");
        this.grantedAdminId = this.board.Database.AddUser("GrantedAdmin");

        // the granted admin has the access to every admin page, also the host pages (e.g. stored by an older version)
        foreach (var page in Enum.GetNames<ForumPages>().Where(p => p.StartsWith("Admin_", StringComparison.Ordinal)))
        {
            await this.board.Current.GetRepository<AdminPageUserAccess>().InsertAsync(
                new AdminPageUserAccess { UserID = this.grantedAdminId, PageName = page });
        }
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The rules and the old checks give the same result for every page, user and setting")]
    public async Task Pipeline_Matches_Legacy_Check_Test()
    {
        var pages = new BuiltInPageDescriptorProvider().GetDescriptors().ToList();

        var differences = new List<string>();
        var evaluated = 0;

        foreach (var user in Enum.GetValues<UserKind>())
        {
            foreach (var settings in Enumerable.Range(0, 8))
            {
                var requireLogin = (settings & 1) != 0;
                var hostManagesAccounts = (settings & 2) != 0;
                var disableRegistrations = (settings & 4) != 0;

                foreach (var page in pages)
                {
                    this.SetUser(user);

                    this.board.BoardSettings.RequireLogin = requireLogin;
                    this.board.BoardSettings.DisableRegistrations = disableRegistrations;
                    this.board.Configuration.HostManagesAccounts = hostManagesAccounts;

                    var legacy = this.LegacySecurityCheck(page, out var legacyBypass);

                    var context = new PageSecurityContext { Page = page, Board = this.board.Current };

                    var result = await this.board.Resolve<IPageSecurityPipeline>().EvaluateAsync(context);

                    evaluated++;

                    if (!SameResult(legacy, result) || (legacy is null && legacyBypass != context.SkipPageChecks))
                    {
                        differences.Add(
                            $"{page.Key} {user} requireLogin={requireLogin} hostManagesAccounts={hostManagesAccounts} "
                            + $"disableRegistrations={disableRegistrations}: before {Describe(legacy)}/{legacyBypass}, "
                            + $"now {Describe(result)}/{context.SkipPageChecks}");
                    }
                }
            }
        }

        evaluated.Should().Be(pages.Count * 7 * 8);
        differences.Should().BeEmpty();
    }

    [Test]
    [Description("The rules run in the order of the old checks")]
    public void Rule_Order_Test()
    {
        var pipeline = (PageSecurityPipeline)this.board.Resolve<IPageSecurityPipeline>();

        pipeline.Rules.Select(r => r.GetType().Name).Should().Equal(
            "HostManagedAccountsRule",
            "RegistrationDisabledRule",
            "AccountPageRule",
            "RequireLoginRule",
            "SuspensionRule",
            "RegisteredRule",
            "AdminRule",
            "HostAdminRule",
            "ModeratorRule",
            "ViewPermissionSettingRule",
            "RoleRule",
            "ForumRightRule",
            "PolicyRule");
    }

    /// <summary>
    /// The same result: the same object, or redirects to the same url.
    /// </summary>
    private static bool SameResult(IActionResult a, IActionResult b)
    {
        return ReferenceEquals(a, b) || (a is RedirectResult ra && b is RedirectResult rb && ra.Url == rb.Url);
    }

    private static string Describe(IActionResult result)
    {
        return result switch
        {
            null => "allowed",
            RedirectResult redirect => redirect.Url,
            _ => result.GetType().Name
        };
    }

    /// <summary>
    /// Sets the current user.
    /// </summary>
    private void SetUser(UserKind kind)
    {
        var board = this.board;

        board.User.Suspended = null;
        board.PageLoad.IsAdmin = false;
        board.PageLoad.IsModeratorAny = false;
        board.PageLoad.ModeratorAccess = false;

        switch (kind)
        {
            case UserKind.Guest:
                board.PageLoad.UserID = board.PageLoad.GuestUserID;
                board.User.IsGuest = true;
                board.Current.MembershipUser = null;
                return;
            case UserKind.AdminWithoutPageAccess:
                board.LoginAs(this.adminId);
                board.PageLoad.IsAdmin = true;
                break;
            case UserKind.AdminWithPageAccess:
                board.LoginAs(this.grantedAdminId);
                board.PageLoad.IsAdmin = true;
                break;
            case UserKind.HostAdmin:
                board.LoginAs(this.adminId);
                board.PageLoad.IsAdmin = true;
                board.PageUser.Flags |= (int)UserFlags.Flags.IsHostAdmin;
                break;
            default:
                board.LoginAs(this.memberId);
                break;
        }

        board.PageLoad.IsModeratorAny = kind == UserKind.Moderator;

        if (kind == UserKind.SuspendedMember)
        {
            board.User.Suspended = DateTime.UtcNow.AddDays(1);
        }
    }

    /// <summary>
    /// The security checks of <c>ForumPage.OnPageHandlerExecutionAsync</c> and <c>ModerateForumPage</c> before the
    /// rules (the flags of the page classes are the security of the descriptors, see BuiltInPageDescriptorTests).
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="bypass">The account page skipped the checks.</param>
    /// <returns>The result.</returns>
    private IActionResult LegacySecurityCheck(PageDescriptor page, out bool bypass)
    {
        bypass = false;

        var current = BoardContext.Current;
        var pageName = page.BuiltIn;
        var isAccountPage = page.Security.IsAccountPage;
        var isProtected = page.Security.IsProtected;
        var isRegisteredPage = page.Security.Audience == PageAudience.Registered;
        var isAdminPage = page.Security.Audience is PageAudience.Admin or PageAudience.HostAdmin;
        var isModeratePage = page.Security.Audience == PageAudience.Moderator;

        var links = current.Get<ILinkBuilder>();
        var permissions = current.Get<IPermissions>();

        if (current.Get<SpinYaff.Types.Objects.BoardConfiguration>().HostManagesAccounts &&
            pageName is ForumPages.Account_ForgotPassword
                or ForumPages.Account_ResetPassword or ForumPages.Account_Approve or ForumPages.Account_Authorize
                or ForumPages.Profile_ChangePassword or ForumPages.Profile_DeleteAccount or ForumPages.Admin_RegisterUser)
        {
            return links.AccessDenied();
        }

        if (pageName == ForumPages.Account_Register && current.BoardSettings.DisableRegistrations)
        {
            return links.AccessDenied();
        }

        if (isAccountPage)
        {
            bypass = true;
            return null;
        }

        if (current.BoardSettings.RequireLogin && current.IsGuest && isProtected)
        {
            var result = permissions.HandleRequest(ViewPermissions.RegisteredUsers);

            if (result != null)
            {
                return result;
            }
        }

        if (current.Globals.IsSuspendCheckEnabled && current.IsSuspended
                                                  && current.SuspendedUntil > DateTime.UtcNow)
        {
            return links.RedirectInfoPage(InfoMessage.Suspended);
        }

        if (isRegisteredPage && current.MembershipUser == null)
        {
            var result = permissions.HandleRequest(ViewPermissions.RegisteredUsers);

            if (result != null)
            {
                return result;
            }
        }

        if (isAdminPage)
        {
            if (!current.IsAdmin)
            {
                return links.AccessDenied();
            }

            var hasAccess = current.GetRepository<AdminPageUserAccess>().HasAccess(current.PageUserID, pageName.ToString());

            hasAccess = hasAccess || pageName == ForumPages.Admin_Admin;

            if (!current.PageUser.UserFlags.IsHostAdmin && (!hasAccess || pageName.IsHostAdminPage()))
            {
                return links.RedirectInfoPage(InfoMessage.HostAdminPermissionsAreRequired);
            }
        }

        var resultPermission = pageName switch
        {
            ForumPages.ActiveUsers => permissions.HandleRequest((ViewPermissions)current.BoardSettings.ActiveUsersViewPermissions),
            ForumPages.Members => permissions.HandleRequest((ViewPermissions)current.BoardSettings.MembersListViewPermissions),
            ForumPages.UserProfile or ForumPages.Albums or ForumPages.Album => permissions.HandleRequest(
                (ViewPermissions)current.BoardSettings.ProfileViewPermissions),
            ForumPages.Search => permissions.HandleRequest((ViewPermissions)current.BoardSettings.SearchPermissions),
            ForumPages.PrintTopic => permissions.HandleRequest(
                (ViewPermissions)current.BoardSettings.PrintTopicViewPermissions),
            _ => null
        };

        if (resultPermission != null)
        {
            return resultPermission;
        }

        if (isModeratePage)
        {
            var isModerator = current.PageForumID > 0 ? current.ForumModeratorAccess : current.IsModeratorInAnyForum;

            if (!(isModerator || current.IsAdmin))
            {
                return links.AccessDenied();
            }
        }

        return null;
    }
}
