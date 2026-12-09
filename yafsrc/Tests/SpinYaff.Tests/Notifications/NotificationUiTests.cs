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

namespace SpinYaff.Tests.Notifications;

using System.Threading;
using System.Threading.Tasks;

using Autofac;

using NSubstitute;


using SpinYaff.Core.Model;
using SpinYaff.Core.Notifications;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// The notification list of the types (40-06): the default text of a type, the renderer of a type, the counts of the
/// badge, the menu of the header and "mark as read" by id.
/// </summary>
[TestFixture]
[NonParallelizable]
public class NotificationUiTests : ServiceTestBase
{
    private const string Approved = "Test.Approved";

    private const string Rendered = "Test.Rendered";

    private const string Info = "Test.Info";

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        var registry = new NotificationTypeRegistry([new CoreNotificationTypes()]);

        registry.Register(
            new NotificationType
                {
                    Key = Approved,
                    Category = "Test",
                    Supported = NotificationChannels.InApp,
                    DefaultEnabled = NotificationChannels.InApp,
                    TextPage = "TEST",
                    TitleTag = "APPROVED",
                    InboxTextTag = "APPROVED_MSG",
                    Icon = "check"
                });
        registry.Register(
            new NotificationType
                {
                    Key = Rendered,
                    Category = "Test",
                    Supported = NotificationChannels.InApp,
                    DefaultEnabled = NotificationChannels.InApp,
                    TextPage = "TEST",
                    TitleTag = "RENDERED",
                    RendererType = typeof(TestRenderer)
                });
        registry.Register(
            new NotificationType
                {
                    Key = Info,
                    Category = "Test",
                    Supported = NotificationChannels.InApp,
                    DefaultEnabled = NotificationChannels.InApp,
                    TextPage = "TEST",
                    TitleTag = "INFO",
                    CountsAsAlert = false
                });

        NotificationPipeline.Register(builder, registry);

        var displayName = Substitute.For<IUserDisplayName>();
        displayName.GetNameById(Arg.Any<int>()).Returns(c => $"<User {c.Arg<int>()}>");

        builder.RegisterInstance(displayName).As<IUserDisplayName>();
        builder.RegisterInstance(new VapidConfiguration());
        builder.RegisterType<TestRenderer>().AsSelf().As<INotificationRenderer>();
    }

    [SetUp]
    public void SetUpTexts()
    {
        this.Board.Localization
            .Add("TEST", "APPROVED", "Approved")
            .Add("TEST", "APPROVED_MSG", "{0} approved {1}")
            .Add("TEST", "INFO", "Information");

        this.Board.LinkBuilder.GetUserProfileLink(Arg.Any<int>(), Arg.Any<string>())
            .Returns(c => $"/profile/{c.Arg<int>()}");
        this.Board.LinkBuilder.GetLink(ForumPages.Notification).Returns("/notifications");
    }

    [Test]
    [Description("The default text: the text of the type with the user and the title of the payload, encoded, linked in the list")]
    public async Task Default_Text_Test()
    {
        var id = await this.InsertAsync(Approved, "/items/1?a=1&b=2", """{"Title":"<b>Item</b>"}""");

        var notification = this.Get(id);

        var list = await this.Render(notification, NotificationView.List);

        list.Icon.Should().Be("check");
        list.Url.Should().Be("/items/1?a=1&b=2");
        list.Html.Should().Be(
            $"<a href=\"/profile/{this.Actors.ModeratorId}\">&lt;User {this.Actors.ModeratorId}&gt;</a> approved <a href=\"/items/1?a=1&amp;b=2\">&lt;b&gt;Item&lt;/b&gt;</a>");

        // the whole item of the menu is the link
        var dropdown = await this.Render(notification, NotificationView.Dropdown);

        dropdown.Html.Should().NotContain("<a ");
        dropdown.Html.Should().Contain("&lt;b&gt;Item&lt;/b&gt;");
    }

    [Test]
    [Description("Without a text of the notification list: the name of the type and the title; links to other schemes are left out")]
    public async Task Default_Without_Text_And_Unsafe_Link_Test()
    {
        var id = await this.InsertAsync(Info, "javascript:alert(1)", """{"title":"Plan"}""");

        var rendered = await this.Render(this.Get(id), NotificationView.List);

        rendered.Url.Should().BeNull();
        rendered.Icon.Should().Be("bell");
        rendered.Html.Should().Be("Information: <span class=\"fw-semibold\">Plan</span>");
    }

    [Test]
    [Description("A link of the forum or a web address; not another scheme or another host without a scheme")]
    public void Safe_Url_Test()
    {
        NotificationRenderService.GetSafeUrl("/forum/items/1").Should().Be("/forum/items/1");
        NotificationRenderService.GetSafeUrl("https://example.com/a").Should().Be("https://example.com/a");
        NotificationRenderService.GetSafeUrl(" http://example.com ").Should().Be("http://example.com");
        NotificationRenderService.GetSafeUrl("//evil.example.com").Should().BeNull();
        NotificationRenderService.GetSafeUrl("/\\evil.example.com").Should().BeNull();
        NotificationRenderService.GetSafeUrl("javascript:alert(1)").Should().BeNull();
        NotificationRenderService.GetSafeUrl("data:text/html,x").Should().BeNull();
        NotificationRenderService.GetSafeUrl("items/1").Should().BeNull();
        NotificationRenderService.GetSafeUrl(null).Should().BeNull();
    }

    [Test]
    [Description("The renderer of the type; a type that is not registered (anymore) is left out")]
    public async Task Renderer_And_Unknown_Type_Test()
    {
        var rendered = await this.InsertAsync(Rendered, "javascript:x", null);
        var unknown = await this.InsertAsync("Removed.Type", null, null);

        var result = await this.Render(this.Get(rendered), NotificationView.List);

        result.Html.Should().Be($"Rendered {rendered}");
        result.Icon.Should().Be("bell");
        result.Url.Should().BeNull();

        (await this.Render(this.Get(unknown), NotificationView.List)).Should().BeNull();
    }

    [Test]
    [Description("The badge counts the unread notifications of the types (the alerts), the menu of the header shows them, a notification is marked as read by its id (only the user's)")]
    public async Task Badge_Menu_And_Mark_Read_Test()
    {
        var first = await this.InsertAsync(Approved, "/items/1", null);
        // without a user (the menu showed only the notifications of another user and of the achievements)
        await this.InsertAsync(Approved, "/items/2", null, fromModerator: false);
        await this.InsertAsync(Info, null, null, unread: false);

        var data = await this.Board.Current.GetRepository<User>().LazyDataAsync(this.Actors.MemberId, TestDatabase.BoardId, false, false, false);

        data.CustomNotifications.Should().Be(2);

        this.Board.Current.GetRepository<Activity>().CountUnreadByType(this.Actors.MemberId).Should()
            .BeEquivalentTo(new Dictionary<string, int> { [Approved] = 2 });

        var notifications = this.Resolve<IUserNotificationService>();

        var (page, total) = await notifications.GetNotificationPageAsync(this.Actors.Member, 0, 10);

        total.Should().Be(2);
        page.Select(n => n.Item1.TypeKey).Should().OnlyContain(k => k == Approved);

        // another user can't mark it as read
        (await notifications.MarkNotificationReadAsync(this.Actors.Moderator, first)).Should().Be(0);
        (await notifications.MarkNotificationReadAsync(this.Actors.Member, first)).Should().Be(1);

        (await this.Board.Current.GetRepository<User>().LazyDataAsync(this.Actors.MemberId, TestDatabase.BoardId, false, false, false))
            .CustomNotifications.Should().Be(1);
    }

    private Task<RenderedNotification> Render(Activity notification, NotificationView view)
    {
        return this.Resolve<INotificationRenderService>().RenderAsync(notification, view, CancellationToken.None);
    }

    private Activity Get(int id)
    {
        using var db = this.Database.Open();

        return db.SingleById<Activity>(id);
    }

    private Task<int> InsertAsync(string typeKey, string url, string data, bool unread = true, bool fromModerator = true)
    {
        return this.Board.Current.GetRepository<Activity>().InsertNotificationAsync(
            this.Actors.MemberId,
            typeKey,
            unread,
            fromModerator ? this.Actors.ModeratorId : null,
            new EntityRef("Test.Item", "1"),
            url,
            data,
            null,
            null,
            null);
    }

    /// <summary>
    /// The renderer of a type of an extension.
    /// </summary>
    private sealed class TestRenderer : INotificationRenderer
    {
        public Task<RenderedNotification> RenderAsync(
            Activity notification,
            NotificationType type,
            NotificationView view,
            CancellationToken ct)
        {
            return Task.FromResult(new RenderedNotification(null, $"Rendered {notification.ID}", notification.Url));
        }
    }
}
