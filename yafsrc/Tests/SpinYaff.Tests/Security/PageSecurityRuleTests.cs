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

using System.Security.Claims;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

using NSubstitute;

using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Handlers;
using SpinYaff.Core.Model;
using SpinYaff.Core.Security;
using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Pages;

/// <summary>
/// The page security rules that the pages of the forum don't use (roles, forum right, policy), custom rules, the
/// security of the custom pages and the <see cref="ForumSecurityAttribute"/> of the controllers.
/// </summary>
[TestFixture]
[NonParallelizable]
public class PageSecurityRuleTests
{
    private TestBoardContext board;

    private IAuthorizationService authorization;

    private IActionResult accessDenied;

    private IActionResult loginRedirect;

    private int memberId;

    [SetUp]
    public void SetUp()
    {
        this.accessDenied = new ForbidResult();
        this.loginRedirect = new RedirectResult("/Account/Login");
        this.authorization = Substitute.For<IAuthorizationService>();

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterType<LocalizationProvider>().AsSelf().SingleInstance();
                b.RegisterType<Permissions>().As<IPermissions>().InstancePerLifetimeScope();
                b.RegisterInstance(this.authorization).As<IAuthorizationService>();
                b.RegisterInstance(Substitute.For<IDateTimeService>()).As<IDateTimeService>();
                b.RegisterType<ClosedSectionRule>().As<IPageSecurityRule>().InstancePerLifetimeScope();
            },
            useDatabase: true);

        this.board.LinkBuilder.AccessDenied().Returns(this.accessDenied);
        this.board.LinkBuilder.Redirect(ForumPages.Account_Login).Returns(this.loginRedirect);

        this.memberId = this.board.Database.AddUser("Member");
        this.board.LoginAs(this.memberId);

        ClosedSectionRule.Closed = false;
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A page with roles is for the members of one of the groups, a guest is sent to the login")]
    public async Task Role_Test()
    {
        var forumId = this.board.Database.AddForum();
        var groupId = this.board.Database.AddForumAccess(this.memberId, forumId);
        var groupName = this.board.Current.GetRepository<Group>().GetById(groupId).Name;

        (await this.EvaluateAsync(new PageSecurity { RequiredRoles = [groupName.ToUpperInvariant(), "Other"] })).Should()
            .BeNull("the member is in the group (the names are compared without case)");

        (await this.EvaluateAsync(new PageSecurity { RequiredRoles = ["Reviewers"] })).Should().BeSameAs(this.accessDenied);

        this.LogOut();

        (await this.EvaluateAsync(new PageSecurity { RequiredRoles = ["Reviewers"] })).Should().BeSameAs(this.loginRedirect);
        (await this.EvaluateAsync(new PageSecurity { RequiredRoles = [] })).Should().BeNull("no roles needed");
    }

    [Test]
    [Description("A page with a forum right needs the right in the forum of the page, a page without a forum is denied")]
    public async Task Forum_Right_Test()
    {
        var forumId = this.board.Database.AddForum();
        this.board.Database.AddForumAccess(this.memberId, forumId, AccessFlags.Flags.ReadAccess);

        var security = new PageSecurity { RequiredForumRight = ForumRight.Read };

        (await this.EvaluateAsync(security)).Should().BeSameAs(this.accessDenied, "no forum");

        this.board.SetPage(forumId);

        (await this.EvaluateAsync(security)).Should().BeNull();
        (await this.EvaluateAsync(new PageSecurity { RequiredForumRight = ForumRight.Post })).Should().BeSameAs(this.accessDenied);
    }

    [Test]
    [Description("A page with a policy asks the authorization service with the user of the request")]
    public async Task Policy_Test()
    {
        this.authorization.AuthorizeAsync(Arg.Any<ClaimsPrincipal>(), Arg.Any<object>(), "Content.Review")
            .Returns(AuthorizationResult.Success());
        this.authorization.AuthorizeAsync(Arg.Any<ClaimsPrincipal>(), Arg.Any<object>(), "Content.Admin")
            .Returns(AuthorizationResult.Failed());

        (await this.EvaluateAsync(new PageSecurity { Policy = "Content.Review" })).Should().BeNull();
        (await this.EvaluateAsync(new PageSecurity { Policy = "Content.Admin" })).Should().BeSameAs(this.accessDenied);

        this.LogOut();

        (await this.EvaluateAsync(new PageSecurity { Policy = "Content.Admin" })).Should().BeSameAs(this.loginRedirect);
    }

    [Test]
    [Description("The security of a custom page: registered users, moderators, admins with the page access")]
    public async Task Custom_Page_Audience_Test()
    {
        (await this.EvaluateAsync(new PageSecurity { Audience = PageAudience.Registered })).Should().BeNull();
        (await this.EvaluateAsync(new PageSecurity { Audience = PageAudience.Moderator })).Should().BeSameAs(this.accessDenied);
        (await this.EvaluateAsync(new PageSecurity { Audience = PageAudience.Admin })).Should().BeSameAs(this.accessDenied);

        this.board.PageLoad.IsAdmin = true;

        var info = new RedirectResult("/Info");
        this.board.LinkBuilder.RedirectInfoPage(InfoMessage.HostAdminPermissionsAreRequired).Returns(info);

        (await this.EvaluateAsync(new PageSecurity { Audience = PageAudience.Admin, AdminPageAccessGrantable = true }))
            .Should().BeSameAs(info, "the admin has no access to the page");
        (await this.EvaluateAsync(new PageSecurity { Audience = PageAudience.Admin })).Should().BeNull("every admin");

        await this.board.Current.GetRepository<AdminPageUserAccess>().InsertAsync(
            new AdminPageUserAccess { UserID = this.memberId, PageName = "Test/Secured" });

        (await this.EvaluateAsync(new PageSecurity { Audience = PageAudience.Admin, AdminPageAccessGrantable = true }))
            .Should().BeNull("the access is stored by the key of the custom page");
        (await this.EvaluateAsync(new PageSecurity { Audience = PageAudience.HostAdmin })).Should().BeSameAs(info);

        this.LogOut();

        (await this.EvaluateAsync(new PageSecurity { Audience = PageAudience.Registered })).Should().BeSameAs(this.loginRedirect);
    }

    [Test]
    [Description("A rule of an extension runs in its order, also before the account pages skip the checks")]
    public async Task Custom_Rule_Test()
    {
        (await this.EvaluateAsync(new PageSecurity { IsAccountPage = true })).Should().BeNull();

        ClosedSectionRule.Closed = true;

        (await this.EvaluateAsync(new PageSecurity { IsAccountPage = true })).Should().BeSameAs(ClosedSectionRule.Result);
    }

    [Test]
    [Description("The audience of the attribute follows the kind of page unless it is set")]
    public void Attribute_Audience_Default_Test()
    {
        Security(new ForumPageDescriptorAttribute("a/b") { Kind = PageKind.Admin }).Audience.Should().Be(PageAudience.Admin);
        Security(new ForumPageDescriptorAttribute("a/b") { Kind = PageKind.HostAdmin }).Audience.Should().Be(PageAudience.HostAdmin);
        Security(new ForumPageDescriptorAttribute("a/b") { Kind = PageKind.Moderate }).Audience.Should().Be(PageAudience.Moderator);
        Security(new ForumPageDescriptorAttribute("a/b") { Kind = PageKind.Profile }).Audience.Should().Be(PageAudience.Registered);
        Security(new ForumPageDescriptorAttribute("a/b")).Audience.Should().Be(PageAudience.Everyone);
        Security(new ForumPageDescriptorAttribute("a/b") { Kind = PageKind.Admin, Audience = PageAudience.Everyone }).Audience
            .Should().Be(PageAudience.Everyone, "set explicitly");
        Security(new ForumPageDescriptorAttribute("a/b") { Kind = PageKind.Account }).IsAccountPage.Should().BeTrue();

        static PageSecurity Security(ForumPageDescriptorAttribute attribute) =>
            attribute.ToDescriptor(typeof(PageSecurityRuleTests)).Security;
    }

    [Test]
    [Description("The security attribute of a controller action returns 401 to a guest and 403 to a user without access")]
    public async Task Controller_Attribute_Test()
    {
        var registered = new ForumSecurityAttribute { Audience = PageAudience.Registered };
        var admin = new ForumSecurityAttribute { Audience = PageAudience.Admin };

        (await this.RunActionAsync(registered)).Should().BeNull();
        (await this.RunActionAsync(admin)).Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(403);

        this.LogOut();

        (await this.RunActionAsync(registered)).Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(401);
    }

    private async Task<IActionResult> RunActionAsync(ForumSecurityAttribute attribute)
    {
        var descriptor = new ActionDescriptor { RouteValues = { ["controller"] = "Content", ["action"] = "Approve" } };
        var actionContext = new ActionContext(this.board.HttpContext, new RouteData(), descriptor);
        var executing = new ActionExecutingContext(actionContext, [], new Dictionary<string, object>(), null);

        var called = false;

        await attribute.OnActionExecutionAsync(
            executing,
            () =>
            {
                called = true;
                return Task.FromResult(new ActionExecutedContext(actionContext, [], null));
            });

        called.Should().Be(executing.Result is null);

        return executing.Result;
    }

    private void LogOut()
    {
        this.board.User.IsGuest = true;
        this.board.Current.MembershipUser = null;
        this.board.PageLoad.UserID = this.board.PageLoad.GuestUserID;
        this.board.PageLoad.IsAdmin = false;
    }

    private Task<IActionResult> EvaluateAsync(PageSecurity security)
    {
        var page = new PageDescriptor { Key = "Test/Secured", Kind = PageKind.Custom, Security = security };

        return this.board.Resolve<IPageSecurityPipeline>().EvaluateAsync(
            new PageSecurityContext { Page = page, Board = this.board.Current, Http = this.board.HttpContext });
    }

    /// <summary>
    /// A rule of an extension: the section is closed.
    /// </summary>
    private sealed class ClosedSectionRule : IPageSecurityRule
    {
        public static readonly IActionResult Result = new StatusCodeResult(503);

        public static bool Closed { get; set; }

        public int Order => 50;

        public Task<IActionResult> EvaluateAsync(PageSecurityContext context) =>
            Task.FromResult(Closed ? Result : null);
    }
}
