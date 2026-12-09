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

using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Core.Security;
using SpinYaff.Core.Security.Authorization;
using SpinYaff.Core.Services.Actors;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Pages;

/// <summary>
/// The authorization of the forum: the requirements with the user of the forum and a resource, the user of a
/// principal, the policies, the claims of the forum and the access of the groups to the admin pages.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ForumAuthorizationTests
{
    private TestBoardContext board;

    private IAspNetUsersHelper usersHelper;

    private int memberId;

    private int otherId;

    private int forumId;

    private int groupId;

    private string groupName;

    [SetUp]
    public void SetUp()
    {
        this.usersHelper = Substitute.For<IAspNetUsersHelper>();

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterType<ForumActorFactory>().As<IForumActorFactory>().InstancePerLifetimeScope();
                b.RegisterInstance(this.usersHelper).As<IAspNetUsersHelper>();
                b.RegisterInstance(Substitute.For<IDateTimeService>()).As<IDateTimeService>();
            },
            useDatabase: true);

        this.memberId = this.board.Database.AddUser("Member");
        this.otherId = this.board.Database.AddUser("Other");
        this.forumId = this.board.Database.AddForum();
        this.groupId = this.board.Database.AddForumAccess(this.memberId, this.forumId, AccessFlags.Flags.ReadAccess);
        this.groupName = this.board.Current.GetRepository<Group>().GetById(this.groupId).Name;

        this.board.LoginAs(this.memberId);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The requirements of the forum are checked with the user of the forum, the groups are its roles")]
    public async Task Requirements_Test()
    {
        (await this.IsMetAsync(new ForumRegisteredRequirement())).Should().BeTrue();
        (await this.IsMetAsync(new ForumRoleRequirement("Editors", this.groupName.ToUpperInvariant()))).Should()
            .BeTrue("the names of the groups are compared without case");
        (await this.IsMetAsync(new ForumRoleRequirement("Editors"))).Should().BeFalse();
        (await this.IsMetAsync(new ForumAdminRequirement())).Should().BeFalse();
        (await this.IsMetAsync(new HostAdminRequirement())).Should().BeFalse();
        (await this.IsMetAsync(new ForumModeratorRequirement())).Should().BeFalse();

        this.board.BoardSettings.MembersListViewPermissions = (int)ViewPermissions.RegisteredUsers;
        (await this.IsMetAsync(new BoardPermissionSettingRequirement(s => s.MembersListViewPermissions))).Should().BeTrue();

        this.board.BoardSettings.MembersListViewPermissions = (int)ViewPermissions.Nobody;
        (await this.IsMetAsync(new BoardPermissionSettingRequirement(s => s.MembersListViewPermissions))).Should().BeFalse();

        this.LogOut();

        (await this.IsMetAsync(new ForumRegisteredRequirement())).Should().BeFalse();
        (await this.IsMetAsync(new ForumRoleRequirement(this.groupName))).Should().BeFalse("a guest is in no group");
    }

    [Test]
    [Description("The forum right is checked in the forum of the resource: a forum id, a topic, a message")]
    public async Task Forum_Right_Test()
    {
        var topicId = this.board.Database.AddTopic(this.forumId, this.memberId);
        var otherForumId = this.board.Database.AddForum();

        (await this.IsMetAsync(new ForumRightRequirement(ForumRight.Read), this.forumId)).Should().BeTrue();
        (await this.IsMetAsync(new ForumRightRequirement(ForumRight.Post), this.forumId)).Should().BeFalse();
        (await this.IsMetAsync(new ForumRightRequirement(ForumRight.Read), otherForumId)).Should().BeFalse();
        (await this.IsMetAsync(new ForumRightRequirement(ForumRight.Read), new Topic { ID = topicId, ForumID = this.forumId }))
            .Should().BeTrue();
        (await this.IsMetAsync(new ForumRightRequirement(ForumRight.Read), new Message { TopicID = topicId })).Should()
            .BeTrue("the forum of the topic of the message");
        (await this.IsMetAsync(new ForumRightRequirement(ForumRight.Read))).Should().BeFalse("the page has no forum");

        this.board.SetPage(this.forumId);

        (await this.IsMetAsync(new ForumRightRequirement(ForumRight.Read))).Should().BeTrue("the forum of the page");
    }

    [Test]
    [Description("The owner of an item, or a member of a group: a declined submission is visible to its author and the editors")]
    public async Task Owner_Test()
    {
        var own = new Submission(this.memberId);
        var others = new Submission(this.otherId);

        (await this.IsMetAsync(new OwnerRequirement(), own)).Should().BeTrue();
        (await this.IsMetAsync(new OwnerRequirement(), others)).Should().BeFalse();
        (await this.IsMetAsync(new OwnerRequirement())).Should().BeFalse("no item");
        (await this.IsMetAsync(new OwnerOrRoleRequirement("Editors"), others)).Should().BeFalse();
        (await this.IsMetAsync(new OwnerOrRoleRequirement("Editors", this.groupName), others)).Should().BeTrue();
        (await this.IsMetAsync(new OwnerOrRoleRequirement("Editors"), own)).Should().BeTrue();

        this.LogOut();

        (await this.IsMetAsync(new OwnerRequirement(), new Submission(this.board.PageLoad.GuestUserID))).Should()
            .BeFalse("a guest owns nothing");
    }

    [Test]
    [Description("The user of the forum of a principal: the claim of the forum, the user of the request, a guest, unknown")]
    public void Actor_Test()
    {
        var authorization = this.board.Resolve<IForumAuthorization>();

        authorization.GetActor(Principal(this.otherId)).UserId.Should().Be(this.otherId);
        authorization.GetActor(Principal(this.otherId)).Should().NotBeAssignableTo<ICurrentForumUser>();
        authorization.GetActor(Principal(this.memberId)).Should().BeAssignableTo<ICurrentForumUser>("the user of the request");
        authorization.GetActor(this.board.HttpContext.User).UserId.Should().Be(this.memberId, "as the page load found it");
        authorization.GetActor(null).UserId.Should().Be(this.memberId);
        authorization.GetActor(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Member")], "Cookies")))
            .UserId.Should().Be(this.memberId, "signed in as the user of the request");
        authorization.GetActor(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Stranger")], "Cookies")))
            .Should().BeNull("not the user of the request and without the claims of the forum");

        this.LogOut();

        authorization.GetActor(new ClaimsPrincipal(new ClaimsIdentity())).IsGuest.Should().BeTrue();
    }

    [Test]
    [Description("The handler meets the requirements of the forum of a policy, the others stay pending")]
    public async Task Handler_Test()
    {
        var role = new ForumRoleRequirement(this.groupName);
        var admin = new ForumAdminRequirement();
        var context = new AuthorizationHandlerContext([role, admin], Principal(this.memberId), null);

        await new ForumAuthorizationHandler(this.board.Resolve<IServiceLocator>()).HandleAsync(context);

        context.PendingRequirements.Should().Equal(admin);

        context = new AuthorizationHandlerContext([role], new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Stranger")], "Cookies")), null);

        await new ForumAuthorizationHandler(this.board.Resolve<IServiceLocator>()).HandleAsync(context);

        context.HasSucceeded.Should().BeFalse("an unknown user meets nothing");
    }

    [Test]
    [Description("The policies of the forum and of an extension with the authorization service of ASP.NET Core")]
    public async Task Policy_Test()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton(this.board.Resolve<IServiceLocator>());
        services.AddForumAuthorization(
            o => o.AddPolicy("Content.ViewDeclined", p => p.AddRequirements(new OwnerOrRoleRequirement("Editors"))));

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var member = Principal(this.memberId);

        (await authorization.AuthorizeAsync(member, new Submission(this.memberId), "Content.ViewDeclined")).Succeeded
            .Should().BeTrue("the author");
        (await authorization.AuthorizeAsync(member, new Submission(this.otherId), "Content.ViewDeclined")).Succeeded
            .Should().BeFalse();
        (await authorization.AuthorizeAsync(member, null, ForumPolicies.Registered)).Succeeded.Should().BeTrue();
        (await authorization.AuthorizeAsync(member, null, ForumPolicies.Admin)).Succeeded.Should().BeFalse();
        (await authorization.AuthorizeAsync(member, this.forumId, ForumPolicies.Moderator)).Succeeded.Should().BeFalse();
    }

    [Test]
    [Description("The registration replaces the default claims transformation, keeps the one of a host and adds the handler once")]
    public void Registration_Test()
    {
        var services = new ServiceCollection();

        services.AddAuthentication();
        services.AddForumAuthorization();
        services.AddForumAuthorization();

        services.Single(d => d.ServiceType == typeof(IClaimsTransformation)).ImplementationType.Should()
            .Be<ForumClaimsTransformation>();
        services.Count(d => d.ServiceType == typeof(IAuthorizationHandler) && d.ImplementationType == typeof(ForumAuthorizationHandler))
            .Should().Be(1);

        var host = new ServiceCollection();

        host.AddScoped<IClaimsTransformation, HostClaimsTransformation>();
        host.AddForumAuthorization();
        host.AddAuthentication();

        host.Single(d => d.ServiceType == typeof(IClaimsTransformation)).ImplementationType.Should()
            .Be<HostClaimsTransformation>();
    }

    [Test]
    [Description("The claims of the forum: the user, the board and the groups as roles, read once per request")]
    public async Task Claims_Transformation_Test()
    {
        var user = this.board.Current.GetRepository<User>().GetById(this.memberId);

        this.usersHelper.GetUserByNameAsync("Member").Returns(new AspNetUsers { Id = "key-member", UserName = "Member" });
        this.usersHelper.GetUserFromProviderUserKeyAsync("key-member").Returns(user);

        var transformation = new ForumClaimsTransformation(this.board.Resolve<IServiceLocator>());

        var principal = await transformation.TransformAsync(SignedIn("Member"));

        principal.FindFirst(ForumClaimTypes.UserId)!.Value.Should().Be(this.memberId.ToString());
        principal.FindFirst(ForumClaimTypes.BoardId)!.Value.Should().Be(user.BoardID.ToString());
        principal.IsInRole(this.groupName).Should().BeTrue();
        principal.Identity!.Name.Should().Be("Member", "the identity of the sign-in stays the first");

        (await transformation.TransformAsync(SignedIn("Member"))).IsInRole(this.groupName).Should().BeTrue();
        await this.usersHelper.Received(1).GetUserByNameAsync("Member");

        (await transformation.TransformAsync(principal)).Should().BeSameAs(principal, "it has the claims");

        var guest = new ClaimsPrincipal(new ClaimsIdentity());
        (await transformation.TransformAsync(guest)).Should().BeSameAs(guest);

        var stranger = SignedIn("Stranger");
        (await transformation.TransformAsync(stranger)).Should().BeSameAs(stranger, "no user of the forum");

        this.usersHelper.GetUserByNameAsync("Broken").Returns(Task.FromException<AspNetUsers>(new InvalidOperationException("no database")));
        var broken = SignedIn("Broken");
        (await transformation.TransformAsync(broken)).Should().BeSameAs(broken, "the error is not the request's");
    }

    [Test]
    [Description("A custom admin page granted to a group: its admins may use it without the access of their own")]
    public async Task Group_Page_Access_Test()
    {
        var info = new RedirectResult("/Info");
        this.board.LinkBuilder.RedirectInfoPage(InfoMessage.HostAdminPermissionsAreRequired).Returns(info);
        this.board.PageLoad.IsAdmin = true;

        var service = this.board.Resolve<IAdminPageAccessService>();

        (await this.EvaluateAdminPageAsync()).Should().BeSameAs(info);

        service.SetGroupAccess(this.groupId, TestCustomAdminPage.Key, true);

        service.GetGroupAccess(this.groupId).Should().Equal(TestCustomAdminPage.Key);
        (await this.EvaluateAdminPageAsync()).Should().BeNull("the group of the admin has the access");
        this.board.Current.GetRepository<AdminPageUserAccess>().ListGranted(this.memberId).Select(a => a.PageName)
            .Should().Contain(TestCustomAdminPage.Key, "the admin menu shows it");
        this.board.Current.GetRepository<AdminPageUserAccess>().List(this.memberId).Should()
            .BeEmpty("the access of the admin is not changed");

        service.SetGroupAccess(this.groupId, TestCustomAdminPage.Key, false);

        (await this.EvaluateAdminPageAsync()).Should().BeSameAs(info);

        service.SetGroupAccess(this.groupId, nameof(ForumPages.Admin_HostSettings), true);
        service.GetGroupAccess(this.groupId).Should().BeEmpty("the pages of the host admin can't be granted");
    }

    [Test]
    [Description("The page access of an admin lists the custom admin pages whose access can be granted, by their key")]
    public void Page_Access_List_Test()
    {
        var pages = this.board.Resolve<IAdminPageAccessService>().GetAccess(this.memberId).Select(a => a.PageName).ToList();

        pages.Should().Contain(TestCustomAdminPage.Key).And.Contain(nameof(ForumPages.Admin_Users));
        pages.Should().NotContain(TestCustomPage.Key).And.NotContain(nameof(ForumPages.Admin_HostSettings));
    }

    private static ClaimsPrincipal Principal(int userId) =>
        new(new ClaimsIdentity([new Claim(ForumClaimTypes.UserId, userId.ToString())], "Test"));

    private static ClaimsPrincipal SignedIn(string name) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], "Cookies"));

    private Task<bool> IsMetAsync(IForumRequirement requirement, object resource = null) =>
        this.board.Resolve<IForumAuthorization>().IsMetAsync(this.board.Resolve<ICurrentForumUser>(), requirement, resource);

    private Task<IActionResult> EvaluateAdminPageAsync() =>
        this.board.Resolve<IPageSecurityPipeline>().EvaluateAsync(
            new PageSecurityContext
                {
                    Page = TestPageRegistry.Instance.Get(TestCustomAdminPage.Key),
                    Board = this.board.Current,
                    Http = this.board.HttpContext
                });

    private void LogOut()
    {
        this.board.User.IsGuest = true;
        this.board.Current.MembershipUser = null;
        this.board.PageLoad.UserID = this.board.PageLoad.GuestUserID;
        this.board.PageLoad.IsAdmin = false;
    }

    /// <summary>
    /// An item of an extension with an author.
    /// </summary>
    private sealed record Submission(int OwnerUserId) : IHaveOwner;

    /// <summary>
    /// The claims transformation of a host.
    /// </summary>
    private sealed class HostClaimsTransformation : IClaimsTransformation
    {
        public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal) => Task.FromResult(principal);
    }
}
