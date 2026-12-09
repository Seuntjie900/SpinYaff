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

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Hosting;

using NSubstitute;


using SpinYaff.Core.BBCode;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Notifications;
using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// The notification service and the channels of the forum (40-04): a request of a test type ends as a row in the
/// notification list, an e-mail and a push notification.
/// </summary>
[TestFixture]
[NonParallelizable]
public class NotificationServiceTests
{
    private const string Approved = "Test.Approved";

    private string webRoot;

    private TestBoardContext board;

    private TestDatabase db;

    private RecordingMailService mail;

    private ISendPushNotification push;

    private List<(int UserId, PushNotification Notification)> pushed;

    private RecordingChannel extensionChannel;

    private int alice;

    private int bob;

    private int carol;

    private INotificationService Service => this.board.Resolve<INotificationService>();

    [SetUp]
    public void SetUp()
    {
        this.webRoot = Path.Combine(Path.GetTempPath(), $"yaf-notify-{Guid.NewGuid():N}");
        Directory.CreateDirectory(this.webRoot);
        File.WriteAllText(Path.Combine(this.webRoot, "EmailTemplate.html"), "<html>{CONTENT}</html>");
        Directory.CreateDirectory(Path.Combine(this.webRoot, "languages"));
        File.Copy(
            Path.Combine(TestContext.CurrentContext.TestDirectory, "languages", "english.json"),
            Path.Combine(this.webRoot, "languages", "english.json"));

        var theme = Substitute.For<ITheme>();
        theme.BuildMappedThemePath(Arg.Any<string>()).Returns(c => Path.Combine(this.webRoot, c.Arg<string>()));

        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(this.webRoot);

        var displayName = Substitute.For<IUserDisplayName>();
        displayName.GetNameById(Arg.Any<int>()).Returns(c => $"User {c.Arg<int>()}");

        this.mail = new RecordingMailService();
        this.pushed = [];
        this.push = Substitute.For<ISendPushNotification>();
        this.push.SendAsync(Arg.Any<User>(), Arg.Any<PushNotification>()).Returns(
            c =>
            {
                this.pushed.Add((c.Arg<User>().ID, c.Arg<PushNotification>()));
                return 1;
            });

        this.extensionChannel = new RecordingChannel();

        var registry = new NotificationTypeRegistry([new CoreNotificationTypes()]);
        registry.Register(
            new NotificationType
                {
                    Key = Approved,
                    Category = "Test",
                    Supported = NotificationChannels.InApp | NotificationChannels.Email | NotificationChannels.Push
                                | RecordingChannel.Bit,
                    DefaultEnabled = NotificationChannels.InApp | NotificationChannels.Email | NotificationChannels.Push,
                    TextPage = "TEST",
                    TitleTag = "APPROVED",
                    InboxTextTag = "APPROVED_MSG",
                    EmailTemplate = "NOTIFICATION_ON_MEDAL_AWARDED",
                    EmailSubjectTag = "APPROVED_SUBJECT",
                    PayloadType = typeof(ApprovedPayload)
                });

        this.board = new TestBoardContext(
            b =>
            {
                NotificationPipeline.Register(b, registry);
                b.RegisterInstance(this.extensionChannel).As<INotificationChannel>();
                b.RegisterType<BBCodeService>().As<IBBCodeService>();
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(_ => _ => new ProcessReplaceRules());
                b.RegisterType<BoardInfo>().AsSelf();
                b.RegisterType<BoardFolders>().AsSelf();
                b.RegisterInstance(new BoardConfiguration());
                b.RegisterInstance(new VapidConfiguration { PublicKey = "public", PrivateKey = "private" });
                b.RegisterInstance(theme).As<ITheme>();
                b.RegisterInstance(environment).As<IWebHostEnvironment>();
                b.RegisterInstance(displayName).As<IUserDisplayName>();
                b.RegisterInstance(this.mail).As<IMailService>();
                b.RegisterInstance(this.push).As<ISendPushNotification>();
            },
            useDatabase: true);

        this.db = this.board.Database;

        this.board.BoardSettings.Name = "Test Forum";
        this.board.BoardSettings.ForumEmail = "forum@example.com";
        this.board.Localization
            .Add("TEST", "APPROVED_SUBJECT", "Approved on {0}")
            .Add("TEST", "APPROVED_MSG", "{0} approved {1}");

        this.alice = this.db.AddUser("Alice");
        this.bob = this.db.AddUser("Bob");
        this.carol = this.db.AddUser("Carol");

        this.board.PageUser.ID = this.alice;
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();

        try
        {
            Directory.Delete(this.webRoot, true);
        }
        catch (IOException)
        {
            // ignore
        }
    }

    [Test]
    [Description("One request: a row in the list, an e-mail and a push notification per recipient, without the excluded user")]
    public async Task Send_Through_All_Channels_Test()
    {
        var result = await this.Service.SendAsync(
                         new NotificationRequest
                             {
                                 TypeKey = Approved,
                                 Recipients = RecipientSpec.Union(
                                     RecipientSpec.User(this.alice),
                                     RecipientSpec.Users([this.bob, this.carol, this.alice])),
                                 ExcludeUserId = this.carol,
                                 FromUserId = this.carol,
                                 Entity = new EntityRef("Test.Item", "42"),
                                 Url = "https://example.com/item/42",
                                 Payload = new ApprovedPayload { Title = "My item" },
                                 TemplateParams = { ["{medalname}"] = "Gold" }
                             });

        result.Recipients.Should().Be(2);
        result.Failures.Should().Be(0);
        result.Count(NotificationChannels.InApp).Should().Be(2);
        result.Count(NotificationChannels.Email).Should().Be(2);
        result.Count(NotificationChannels.Push).Should().Be(2);

        using (var connection = this.db.Open())
        {
            var rows = connection.Select<Activity>();

            rows.Select(r => r.UserID).Should().BeEquivalentTo([this.alice, this.bob]);
            rows.Should().OnlyContain(
                r => r.TypeKey == Approved && r.Notification && r.FromUserID == this.carol && r.EntityType == "Test.Item"
                     && r.EntityKey == "42" && r.Url == "https://example.com/item/42" && r.Flags == 0);
            rows[0].Data.Should().Contain("My item");
        }

        this.mail.Recipients.Should().BeEquivalentTo("alice@example.com", "bob@example.com");
        this.mail.Sent.Should().OnlyContain(m => m.Subject == "Approved on Test Forum");
        this.mail.Sent.Single(m => m.To.Mailboxes.Single().Address == "bob@example.com").TextBody.Should()
            .Contain("Hello Bob.").And.Contain("awarded the Gold on the Test Forum forum");

        this.pushed.Select(p => p.UserId).Should().BeEquivalentTo([this.alice, this.bob]);
        this.pushed[0].Notification.Title.Should().Be("Approved on Test Forum");
        this.pushed[0].Notification.Body.Should().Be($"User {this.carol} approved My item");
        this.pushed[0].Notification.Actions.Url.Should().Be("https://example.com/item/42");
        this.pushed[0].Notification.UnreadCount.Should().Be(1, "the new notification is in the list already");

        this.board.Events.OfType<ActivityNotificationEvent>().Should().HaveCount(2);
        this.extensionChannel.Delivered.Should().BeEmpty("the channel of the extension is not on by default");
    }

    [Test]
    [Description("The channels of each recipient: the choice of the user, the channel of an extension")]
    public async Task Channels_Per_User_Test()
    {
        var registry = this.board.Resolve<INotificationTypeRegistry>();
        var preferences = this.board.Resolve<INotificationPreferenceService>();

        var bobUser = this.board.Current.GetRepository<User>().GetById(this.bob);
        var carolUser = this.board.Current.GetRepository<User>().GetById(this.carol);

        await preferences.SetChannelsAsync(bobUser, registry.Get(Approved), NotificationChannels.InApp);
        await preferences.SetChannelsAsync(carolUser, registry.Get(Approved), NotificationChannels.Email | RecordingChannel.Bit);

        var result = await this.Service.SendAsync(
                         new NotificationRequest { TypeKey = Approved, Recipients = RecipientSpec.Users([this.bob, this.carol]) });

        result.Count(NotificationChannels.InApp).Should().Be(1);
        result.Count(RecordingChannel.Bit).Should().Be(1);
        this.mail.Recipients.Should().BeEquivalentTo("carol@example.com");
        this.pushed.Should().BeEmpty();
        this.extensionChannel.Delivered.Should().ContainSingle().Which.Recipient.User.ID.Should().Be(this.carol);
    }

    [Test]
    [Description("The types of extensions leave out unapproved, suspended and ignoring users; the types of the forum do not")]
    public async Task Filter_Recipients_Test()
    {
        var unapproved = this.db.AddUser("Unapproved", u => u.Flags = 0);
        var suspended = this.db.AddUser("Suspended", u => u.Suspended = DateTime.UtcNow.AddDays(1));

        using (var connection = this.db.Open())
        {
            connection.Insert(new IgnoreUser { UserID = this.bob, IgnoredUserID = this.alice });
        }

        var all = RecipientSpec.Users([this.bob, this.carol, unapproved, suspended]);

        var result = await this.Service.SendAsync(
                         new NotificationRequest { TypeKey = Approved, Recipients = all, FromUserId = this.alice });

        result.Recipients.Should().Be(1, "only Carol");

        result = await this.Service.SendAsync(
                     new NotificationRequest
                         {
                             TypeKey = NotificationTypeKeys.Mention, Recipients = all, FromUserId = this.alice, MessageId = 1
                         });

        result.Recipients.Should().Be(4, "the types of the forum choose their recipients themselves");
    }

    [Test]
    [Description("An e-mail address without a user only gets the e-mail; addresses that are no mail addresses get nothing")]
    public async Task Email_Recipients_Test()
    {
        var result = await this.Service.SendAsync(
                         new NotificationRequest
                             {
                                 TypeKey = Approved,
                                 Recipients = RecipientSpec.Union(
                                     RecipientSpec.Email("admin@example.com", "Admin", "english.json"),
                                     RecipientSpec.Email("ADMIN@example.com"),
                                     RecipientSpec.Email("not an address"),
                                     RecipientSpec.Email(" "))
                             });

        result.Recipients.Should().Be(2, "the same address once, an empty address is none");
        result.Count(NotificationChannels.Email).Should().Be(1);
        result.Count(NotificationChannels.InApp).Should().Be(0);
        this.mail.Sent.Should().ContainSingle().Which.TextBody.Should().Contain("Hello Admin.");
    }

    [Test]
    [Description("A failing channel is logged and does not fail the request or the other channels")]
    public async Task Channel_Error_Test()
    {
        this.mail.Delay = Task.FromException(new IOException("mail server down"));

        var result = await this.Service.SendAsync(
                         new NotificationRequest { TypeKey = Approved, Recipients = RecipientSpec.User(this.bob) });

        result.Failures.Should().Be(1);
        result.Count(NotificationChannels.InApp).Should().Be(1);
        result.Count(NotificationChannels.Push).Should().Be(1);
    }

    [Test]
    [Description("An unknown type, a payload of another type and an unknown resolver are errors of the caller")]
    public async Task Invalid_Request_Test()
    {
        await FluentActions.Awaiting(
                () => this.Service.SendAsync(new NotificationRequest { TypeKey = "Unknown", Recipients = RecipientSpec.User(this.bob) }))
            .Should().ThrowAsync<ArgumentException>();

        await FluentActions.Awaiting(
                () => this.Service.SendAsync(
                    new NotificationRequest { TypeKey = Approved, Recipients = RecipientSpec.User(this.bob), Payload = "text" }))
            .Should().ThrowAsync<ArgumentException>();

        await FluentActions.Awaiting(
                () => this.Service.SendAsync(
                    new NotificationRequest { TypeKey = Approved, Recipients = RecipientSpec.Custom("Unknown.Resolver") }))
            .Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    [Description("The notifications of an entity are marked as read when the user opens it")]
    public async Task Mark_Read_By_Entity_Test()
    {
        await this.Service.SendAsync(
            new NotificationRequest
                {
                    TypeKey = Approved, Recipients = RecipientSpec.User(this.bob), Entity = new EntityRef("Test.Item", "42")
                });

        (await this.Service.MarkReadAsync(this.bob, new EntityRef("Test.Item", "42"))).Should().Be(1);
        (await this.Service.MarkReadAsync(this.bob, new EntityRef("Test.Item", "42"))).Should().Be(0);
    }

    /// <summary>
    /// The payload of the test type.
    /// </summary>
    public sealed class ApprovedPayload
    {
        public string Title { get; set; }
    }

    /// <summary>
    /// A channel of an extension.
    /// </summary>
    private sealed class RecordingChannel : INotificationChannel
    {
        public const NotificationChannels Bit = (NotificationChannels)(1 << 16);

        public List<NotificationDelivery> Delivered { get; } = [];

        public NotificationChannels Channel => Bit;

        public Task<int> DeliverAsync(IReadOnlyList<NotificationDelivery> deliveries, CancellationToken ct)
        {
            this.Delivered.AddRange(deliveries);
            return Task.FromResult(deliveries.Count);
        }
    }
}
