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

namespace SpinYaff.Tests.Services.Queries;

using System;
using System.Linq;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// The service methods of the notification, subscription, stats, tags and search controllers, and of the topic
/// discussion view component (20-12 part 4).
/// </summary>
[TestFixture]
public class ControllerQueryServiceTests : ServiceTestBase
{
    [Test]
    public async Task The_Notification_Page_Has_The_Topics_And_The_Total()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "Thanked");
        var message = this.Database.AddMessage(topic, this.Actors.ModeratorId);

        using (var db = this.Database.Open())
        {
            db.Insert(this.Activity(topic, a => { a.FromUserID = this.Actors.ModeratorId; a.MessageID = message; }));
            db.Insert(this.Activity(topic, a => { a.FromUserID = this.Actors.ModeratorId; a.MessageID = message; }));

            // read, and an own activity without another user: not listed
            db.Insert(this.Activity(topic, a => { a.FromUserID = this.Actors.ModeratorId; a.MessageID = message; a.Notification = false; }));
            db.Insert(this.Activity(topic, _ => { }));
        }

        var notifications = this.Resolve<IUserNotificationService>();

        var (page, total) = await notifications.GetNotificationPageAsync(this.Actors.Member, 0, 1);

        page.Should().ContainSingle().Which.Item2.TopicName.Should().Be("Thanked");
        total.Should().Be(2);

        (await notifications.GetNotificationPageAsync(this.Actors.Member, 5, 1)).Total.Should().Be(0);
    }

    [Test]
    public async Task Save_And_Delete_The_Device_Subscription()
    {
        var subscriptions = this.Resolve<ISubscriptionService>();

        await subscriptions.SaveDeviceSubscriptionAsync(this.Actors.Member, Subscription("old"));
        await subscriptions.SaveDeviceSubscriptionAsync(this.Actors.Member, Subscription("new"));

        using (var db = this.Database.Open())
        {
            db.Select<DeviceSubscription>().Should().ContainSingle().Which.Should().BeEquivalentTo(
                new { UserID = this.Actors.MemberId, BoardID = TestDatabase.BoardId, Auth = "new" });
        }

        // only the device of the actor
        await subscriptions.DeleteDeviceSubscriptionAsync(this.Actors.Admin, "Mozilla/*");
        await subscriptions.DeleteDeviceSubscriptionAsync(this.Actors.Member, "Other");

        using (var db = this.Database.Open())
        {
            db.Count<DeviceSubscription>().Should().Be(1);
        }

        await subscriptions.DeleteDeviceSubscriptionAsync(this.Actors.Member, "Mozilla/*");

        using (var db = this.Database.Open())
        {
            db.Count<DeviceSubscription>().Should().Be(0);
        }
    }

    [Test]
    public async Task The_Statistics_And_Tags_Of_The_Board()
    {
        using (var db = this.Database.Open())
        {
            db.Insert(Active("a", TestDatabase.BoardId));
            db.Insert(Active("b", 2));
            db.Insert(new Tag { BoardID = TestDatabase.BoardId, TagName = "Mine" });
            db.Insert(new Tag { BoardID = 2, TagName = "Other" });
        }

        var members = this.Resolve<IMemberQueryService>();

        (await members.GetBoardActiveAsync(this.Actors.Member)).Select(a => a.SessionID).Should().Equal("a");
        (await members.GetRecentRegistrationsAsync(this.Actors.Member)).Should().Contain(u => u.ID == this.Actors.MemberId)
            .And.OnlyContain(u => u.BoardID == TestDatabase.BoardId);

        (await this.Resolve<ITopicQueryService>().GetBoardTagsAsync(this.Actors.Member)).Select(t => t.TagName)
            .Should().Equal("Mine");
    }

    [Test]
    public void Search_The_Readable_Forums()
    {
        var forums = this.Resolve<IForumQueryService>();

        this.Board.GrantAccess(this.Actors.MemberId, this.Actors.ForumId);

        var name = forums.GetForum(this.Actors.ForumId).Name;

        forums.SearchForums(this.Actors.Member, $"  {name} ").SelectMany(g => g.children)
            .Should().Contain(o => o.id == this.Actors.ForumId.ToString());
        forums.SearchForums(this.Actors.Member, "no such forum").Should().BeEmpty();
        forums.GetForum(9999).Should().BeNull();
    }

    [Test]
    public async Task The_Messages_Tags_And_Authors_Of_The_Posting_Pages()
    {
        var topics = this.Resolve<ITopicQueryService>();

        var hidden = this.Database.AddForum("Hidden");
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "Visible");
        var hiddenTopic = this.Database.AddTopic(hidden, this.Actors.ModeratorId, "Hidden");
        var first = this.Database.AddMessage(topic, this.Actors.ModeratorId, "First");
        var reply = this.Database.AddMessage(topic, this.Actors.MemberId, "Reply", replyTo: first);
        var hiddenMessage = this.Database.AddMessage(hiddenTopic, this.Actors.ModeratorId, "Hidden");

        this.Board.GrantAccess(this.Actors.MemberId, this.Actors.ForumId);

        topics.GetMessage(first).MessageText.Should().Be("First");
        topics.GetMessage(9999).Should().BeNull();
        topics.GetMessages([first, reply, 9999]).Select(m => m.ID).Should().BeEquivalentTo([first, reply]);
        topics.GetReplies(first).Select(m => m.ID).Should().Equal(reply);

        topics.CanReadMessage(this.Actors.Member, first).Should().BeTrue();
        topics.CanReadMessage(this.Actors.Member, hiddenMessage).Should().BeFalse();

        using (var db = this.Database.Open())
        {
            var tag = (int)db.Insert(new Tag { BoardID = TestDatabase.BoardId, TagName = "Tagged" }, selectIdentity: true);
            db.Insert(new TopicTag { TopicID = topic, TagID = tag });
        }

        topics.GetTopicTags(topic).Select(t => t.Item2.TagName).Should().Equal("Tagged");
        topics.GetTopicTags(hiddenTopic).Should().BeEmpty();

        (await this.Resolve<IMemberQueryService>().GetUserAsync(this.Actors.MemberId)).ID.Should().Be(this.Actors.MemberId);
        (await this.Resolve<IMemberQueryService>().GetUserAsync(9999)).Should().BeNull();

        // the site map: the forums the guest can read
        this.Board.GrantAccess(this.Actors.GuestId, this.Actors.ForumId);

        this.Resolve<IForumQueryService>().GetForumsWithAccess(TestDatabase.BoardId, this.Actors.GuestId)
            .Select(f => f.Item1.ID).Should().Contain(this.Actors.ForumId)
            .And.NotContain(hidden);
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context
    }

    private static DeviceSubscription Subscription(string key)
    {
        return new DeviceSubscription
               {
                   Device = "Mozilla/*",
                   UserAgent = "Mozilla/5.0",
                   EndPoint = $"https://fcm.googleapis.com/fcm/send/{key}",
                   P256dh = key,
                   Auth = key
               };
    }

    private static Active Active(string session, int boardId)
    {
        return new Active
               {
                   SessionID = session,
                   BoardID = boardId,
                   UserID = 1,
                   IP = "127.0.0.1",
                   Login = DateTime.UtcNow,
                   LastActive = DateTime.UtcNow,
                   Browser = "Firefox",
                   Platform = "Linux"
               };
    }

    private Activity Activity(int topicId, Action<Activity> configure)
    {
        var activity = new Activity
                       {
                           UserID = this.Actors.MemberId,
                           TopicID = topicId,
                           Created = DateTime.UtcNow,
                           Flags = 2,
                           Notification = true
                       };

        configure(activity);

        return activity;
    }
}
