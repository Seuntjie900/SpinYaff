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

namespace SpinYaff.Tests.Navigation;

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Authorization;

using NSubstitute;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Handlers;
using SpinYaff.Core.Model;
using SpinYaff.Core.Navigation;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Navigation;
using SpinYaff.Types.Pages;
using SpinYaff.Web.HtmlHelpers;

/// <summary>
/// The entries of an extension in the menus of the forum: the security of their pages, their conditions and
/// policies, their order and their active state.
/// </summary>
[TestFixture]
[NonParallelizable]
public class NavigationServiceTests
{
    private TestBoardContext board;

    private IAuthorizationService authorization;

    private int adminId;

    [SetUp]
    public void SetUp()
    {
        this.authorization = Substitute.For<IAuthorizationService>();
        this.authorization.AuthorizeAsync(Arg.Any<ClaimsPrincipal>(), Arg.Any<object>(), "Content.Review")
            .Returns(AuthorizationResult.Success());
        this.authorization.AuthorizeAsync(Arg.Any<ClaimsPrincipal>(), Arg.Any<object>(), "Content.Admin")
            .Returns(AuthorizationResult.Failed());

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterType<LocalizationProvider>().AsSelf().SingleInstance();
                b.RegisterType<ContentContributor>().As<INavigationContributor>().InstancePerLifetimeScope();
                b.RegisterInstance(this.authorization).As<IAuthorizationService>();
            },
            useDatabase: true);

        this.board.LinkBuilder.GetLink(Arg.Any<PageKey>(), Arg.Any<object>()).Returns(ci => $"/{ci.Arg<PageKey>().Value}");

        this.adminId = this.board.Database.AddUser("Admin");
        this.board.LoginAs(this.adminId);
        this.board.Current.PageLinks = [];

        _ = new MenuPage(ForumPages.Index);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The entries of the main menu: the condition, the policy and the audience of the page; in their order")]
    public async Task Main_Menu_Test()
    {
        var navigation = this.board.Resolve<INavigationService>();

        (await navigation.GetMenuAsync(NavMenu.Main)).Select(i => i.TextTag).Should()
            .Equal(["FIRST", "REVIEW", "MEMBERS_ONLY"], "the hidden entry and the entry of the failed policy are not shown");

        this.board.User.IsGuest = true;
        this.board.PageLoad.UserID = this.board.PageLoad.GuestUserID;

        (await navigation.GetMenuAsync(NavMenu.Main)).Select(i => i.TextTag).Should()
            .Equal(["FIRST", "REVIEW"], "the page of the last entry is for registered users");
    }

    [Test]
    [Description("A custom admin page in a section of the admin menu: for the admins with the access to it")]
    public async Task Admin_Menu_Test()
    {
        var navigation = this.board.Resolve<INavigationService>();

        this.board.PageLoad.IsAdmin = true;

        (await navigation.GetMenuAsync(NavMenu.Admin)).Select(i => i.Page).Should()
            .Equal([PageKey.From(ForumPages.Admin_Admin)], "the admin has the access to no page");

        var forumId = this.board.Database.AddForum();
        var groupId = this.board.Database.AddForumAccess(this.adminId, forumId);

        this.board.Resolve<IAdminPageAccessService>().SetGroupAccess(groupId, TestCustomAdminPage.Key, true);

        (await navigation.GetMenuAsync(NavMenu.Admin)).Select(i => i.Page).Should()
            .Equal(PageKey.From(ForumPages.Admin_Admin), new PageKey(TestCustomAdminPage.Key));

        var html = Render(await AdminMenuHtmlHelper.AdminMenuAsync(null));

        html.Should().Contain("href=\"/Test/Admin\"").And.Contain("ADMINMENU.SETTINGS", "in the settings section")
            .And.NotContain("admin_forums");

        this.board.PageLoad.IsAdmin = false;

        (await navigation.GetMenuAsync(NavMenu.Admin)).Should().BeEmpty("no admin");
    }

    [Test]
    [Description("An entry is active on its page and on the other pages it is active for")]
    public void Active_Test()
    {
        var navigation = this.board.Resolve<INavigationService>();
        var item = new NavItem(NavMenu.Main, string.Empty, 1, PageKey.From(ForumPages.Search), "TOOLBAR", "SEARCH", "search")
                       {
                           ActiveFor = [PageKey.From(ForumPages.Members)]
                       };

        navigation.IsActive(item).Should().BeFalse();

        _ = new MenuPage(ForumPages.Search);
        navigation.IsActive(item).Should().BeTrue();
        navigation.IsActive(item with { ActiveOnPage = false }).Should().BeFalse("only on the other pages");

        _ = new MenuPage(ForumPages.Members);
        navigation.IsActive(item).Should().BeTrue();

        _ = new MenuPage(ForumPages.Admin_Forums);
        navigation.IsActive(new NavSection(NavMenu.Admin, CoreNavigationContributor.AdminSettings, 10, "ADMINMENU", "SETTINGS", "cogs"))
            .Should().BeTrue();
    }

    private static string Render(Microsoft.AspNetCore.Html.IHtmlContent content)
    {
        using var writer = new StringWriter();

        content.WriteTo(writer, HtmlEncoder.Default);

        return writer.ToString();
    }

    /// <summary>
    /// The entries of an extension.
    /// </summary>
    private sealed class ContentContributor : INavigationContributor
    {
        public IEnumerable<NavItem> GetItems(ICurrentForumUser user) =>
        [
            new(NavMenu.Main, string.Empty, 30, new PageKey(TestCustomPage.Key), "CONTENT", "MEMBERS_ONLY", "lock"),
            new(NavMenu.Main, string.Empty, 20, new PageKey("Content/Review"), "CONTENT", "REVIEW", "check") { Policy = "Content.Review" },
            new(NavMenu.Main, string.Empty, 25, new PageKey("Content/Admin"), "CONTENT", "ADMIN", "cog") { Policy = "Content.Admin" },
            new(NavMenu.Main, string.Empty, 10, new PageKey("Content/List"), "CONTENT", "FIRST", "list"),
            new(NavMenu.Main, string.Empty, 15, new PageKey("Content/Hidden"), "CONTENT", "HIDDEN", "eye") { Visible = _ => false },
            new(NavMenu.Admin, CoreNavigationContributor.AdminSettings, 60, new PageKey(TestCustomAdminPage.Key), "CONTENT", "REVIEW", "check")
        ];
    }

    /// <summary>
    /// The current page.
    /// </summary>
    private sealed class MenuPage(ForumPages page) : ForumPage("DEFAULT", page);
}
