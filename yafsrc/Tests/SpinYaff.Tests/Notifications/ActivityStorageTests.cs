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

using ServiceStack.OrmLite;

using System.Linq;
using System.Threading.Tasks;


using SpinYaff.Core.Extensions;
using SpinYaff.Data.Legacy.Migrations;
using SpinYaff.Core.Model;
using SpinYaff.Core.Notifications;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The storage of the notifications of the notification types in the Activity table (40-02).
/// </summary>
[TestFixture]
[NonParallelizable]
public class ActivityStorageTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private int alice;

    private int bob;

    private IRepository<Activity> Activities => this.board.Current.GetRepository<Activity>();

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(_ => { }, useDatabase: true);
        this.db = this.board.Database;

        this.alice = this.db.AddUser("Alice");
        this.bob = this.db.AddUser("Bob");
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The upgrade adds the columns and the index of the notification list, a second run changes nothing")]
    public void Migration_Test()
    {
        using var connection = this.db.OpenLegacy();

        foreach (var column in new[] { "TypeKey", "EntityType", "EntityKey", "Url", "Data" })
        {
            connection.DropColumn<Activity>(column);
        }

        connection.ColumnExists<Activity>(x => x.TypeKey).Should().BeFalse();

        new Migration1011 { Db = connection }.Up();

        connection.ColumnExists<Activity>(x => x.TypeKey).Should().BeTrue();
        connection.ColumnExists<Activity>(x => x.Data).Should().BeTrue();
        connection.GetSchemaDiff<Activity>().Changes
            .Should().NotContain(c => c.Type == SchemaChangeType.CreateIndex || c.Type == SchemaChangeType.AddColumn);

        FluentActions.Invoking(() => new Migration1011 { Db = connection }.Up()).Should().NotThrow();
    }

    [Test]
    [Description("The type of a row: its type key, or the type of its flags for the rows written before the types")]
    public void Type_Resolver_Test()
    {
        ActivityTypeResolver.GetTypeKey(new Activity { Flags = (int)ActivityFlags.Flags.WasQuoted })
            .Should().Be(NotificationTypeKeys.Quote);
        ActivityTypeResolver.GetTypeKey(new Activity { Flags = 0, TypeKey = "Content.Approved" })
            .Should().Be("Content.Approved");
        ActivityTypeResolver.GetTypeKey(new Activity { Flags = 0 }).Should().BeNull();

        foreach (var key in new[]
                     {
                         NotificationTypeKeys.Mention, NotificationTypeKeys.Quote, NotificationTypeKeys.ThanksReceived,
                         NotificationTypeKeys.ThanksGiven, NotificationTypeKeys.WatchForumReply,
                         NotificationTypeKeys.WatchTopicReply, NotificationTypeKeys.BecameFriends,
                         NotificationTypeKeys.AchievementUnlocked, NotificationTypeKeys.TopicCreated,
                         NotificationTypeKeys.ReplyCreated
                     })
        {
            ActivityTypeResolver.MapFromFlags(ActivityTypeResolver.GetFlags(key)).Should().Be(key);
        }

        ActivityTypeResolver.GetFlags("Content.Approved").Should().Be(0);
    }

    [Test]
    [Description("A notification without a topic or another user is in the notification list, not in the timeline")]
    public async Task Inbox_Keeps_Rows_Without_Topic_Test()
    {
        await this.Activities.InsertNotificationAsync(
            this.alice,
            "Content.Approved",
            true,
            entity: new EntityRef("Content.Submission", "42"),
            url: "/content/42",
            data: "{\"title\":\"Hello\"}");

        await this.Activities.InsertNotificationAsync(this.alice, NotificationTypeKeys.Mention, true, this.bob);

        // a stream entry is no notification (no other user)
        await this.Activities.InsertNotificationAsync(this.alice, NotificationTypeKeys.TopicCreated, false);

        var notifications = this.Activities.Notifications(this.alice);

        notifications.Select(n => ActivityTypeResolver.GetTypeKey(n.Item1)).Should()
            .BeEquivalentTo("Content.Approved", NotificationTypeKeys.Mention);

        var custom = notifications.Single(n => n.Item1.TypeKey == "Content.Approved").Item1;
        custom.Flags.Should().Be(0);
        custom.EntityKey.Should().Be("42");
        custom.Url.Should().Be("/content/42");
        custom.Data.Should().Contain("Hello");

        notifications.Single(n => n.Item1.TypeKey == NotificationTypeKeys.Mention).Item1.ActivityFlags.WasMentioned
            .Should().BeTrue("the types of the forum keep their flags");

        this.Activities.Timeline(this.alice).Select(t => t.Item1.TypeKey).Should()
            .NotContain("Content.Approved", "the timeline is the activity of the user");

        var filtered = await this.Activities.GetInboxAsync(this.alice, ["content.approved"], 0, 10);
        filtered.Should().ContainSingle().Which.Item1.TypeKey.Should().Be("Content.Approved");

        (await this.Activities.GetInboxAsync(this.alice, null, 1, 1)).Should().ContainSingle("the second page");
        (await this.Activities.GetInboxAsync(this.alice, null, 2, 1)).Should().BeEmpty();
    }

    [Test]
    [Description("The unread notifications are counted by type, the old rows by their flags")]
    public async Task Count_Unread_By_Type_Test()
    {
        using (var connection = this.db.Open())
        {
            // a row written before the notification types
            connection.Insert(
                new Activity
                    {
                        UserID = this.alice,
                        FromUserID = this.bob,
                        Flags = (int)ActivityFlags.Flags.WasMentioned,
                        Notification = true,
                        Created = DateTime.UtcNow
                    });
        }

        await this.Activities.InsertNotificationAsync(this.alice, NotificationTypeKeys.Mention, true, this.bob);
        await this.Activities.InsertNotificationAsync(this.alice, "Content.Approved", true);
        await this.Activities.InsertNotificationAsync(this.alice, "Content.Approved", false);
        await this.Activities.InsertNotificationAsync(this.bob, "Content.Approved", true);

        var counts = await this.Activities.CountUnreadByTypeAsync(this.alice);

        counts.Should().HaveCount(2);
        counts[NotificationTypeKeys.Mention].Should().Be(2);
        counts["content.approved"].Should().Be(1);
    }

    [Test]
    [Description("A notification is marked as read by its id (only for its user) or by its entity")]
    public async Task Mark_Read_Test()
    {
        var first = await this.Activities.InsertNotificationAsync(
            this.alice, "Content.Approved", true, entity: new EntityRef("Content.Submission", "42"));
        await this.Activities.InsertNotificationAsync(
            this.alice, "Content.Declined", true, entity: new EntityRef("Content.Submission", "42"));
        var other = await this.Activities.InsertNotificationAsync(
            this.alice, "Content.Approved", true, entity: new EntityRef("Content.Submission", "43"));

        (await this.Activities.MarkReadAsync(this.bob, first)).Should().Be(0, "it is not a notification of Bob");
        (await this.Activities.MarkReadAsync(this.alice, first)).Should().Be(1);
        (await this.Activities.MarkReadAsync(this.alice, first)).Should().Be(0, "it is read already");

        (await this.Activities.MarkReadByEntityAsync(this.alice, new EntityRef("Content.Submission", "42"))).Should().Be(1);

        this.Activities.GetById(other).Notification.Should().BeTrue("another entity");
        (await this.Activities.CountUnreadByTypeAsync(this.alice)).Values.Sum().Should().Be(1);
    }
}
