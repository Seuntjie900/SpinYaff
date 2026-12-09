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


namespace SpinYaff.Tests.EfParity;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.EfParity.TestInfrastructure;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models;

/// <summary>
/// 50-07 group C: the tracking stores (watches, activity, event log) give the same results, rows and events with EF
/// as with OrmLite.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TrackingStoreParityTests
{
    private ParityForum parity;

    private int adminId;

    private int friendId;

    private int forumId;

    private int topicId;

    private int deletedTopicId;

    private static int BoardId => 1;

    private static DateTime Since => DateTime.UtcNow.AddDays(-1);

    private static DateTime Until => DateTime.UtcNow.AddDays(1);

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.parity = await ParityForum.CreateAsync(
            "yaf_tracking",
            locator =>
            {
                var admin = ParitySeed.Admin(locator);
                this.adminId = admin.ID;
                this.friendId = ParitySeed.AddUser(locator, "friend");

                var forum = locator.GetRepository<Forum>().GetAll().OrderBy(f => f.ID).First();
                this.forumId = forum.ID;

                var now = DateTime.UtcNow.AddHours(-2);
                var topics = locator.GetRepository<Topic>();
                this.topicId = topics.Insert(new Topic { ForumID = forum.ID, UserID = admin.ID, Posted = now, TopicName = "First", Flags = 0 });
                this.deletedTopicId = topics.Insert(new Topic { ForumID = forum.ID, UserID = admin.ID, Posted = now.AddMinutes(1), TopicName = "Second", Flags = 0 });
                topics.UpdateOnly(() => new Topic { Flags = 8 }, t => t.ID == this.deletedTopicId);

                locator.GetRepository<WatchForum>().Insert(new WatchForum { UserID = this.adminId, ForumID = this.forumId, Created = now });
                locator.GetRepository<WatchTopic>().Insert(new WatchTopic { UserID = this.adminId, TopicID = this.topicId, Created = now });
                locator.GetRepository<WatchTopic>().Insert(new WatchTopic { UserID = this.adminId, TopicID = this.deletedTopicId, Created = now });

                var activities = locator.GetRepository<Activity>();
                activities.Insert(new Activity { UserID = this.adminId, FromUserID = this.friendId, TopicID = this.topicId, Flags = 8192, Notification = true, Created = now.AddMinutes(2) });
                activities.Insert(new Activity { UserID = this.adminId, FromUserID = this.friendId, TopicID = this.deletedTopicId, Flags = 8192, Notification = true, Created = now.AddMinutes(3) });
                activities.Insert(new Activity { UserID = this.adminId, Flags = 65536, AchievementID = -5, Notification = true, Created = now.AddMinutes(4) });
                activities.Insert(new Activity { UserID = this.adminId, Flags = 0, TypeKey = "Parity.Event", Notification = false, Created = now.AddMinutes(5) });
                activities.Insert(new Activity { UserID = this.adminId, Flags = 1, TopicID = this.topicId, Notification = false, Created = now.AddMinutes(6) });
                activities.Insert(new Activity { UserID = this.adminId, Flags = 2, Notification = false, Created = now.AddMinutes(7) });

                var log = locator.GetRepository<EventLog>();
                log.Insert(new EventLog { EventTime = now, UserID = null, BoardID = null, Source = "a", Description = "no user", Type = 0 });
                log.Insert(new EventLog { EventTime = now.AddMinutes(1), UserID = this.adminId, BoardID = BoardId, Source = "b", Description = "board", Type = 1003 });
                log.Insert(new EventLog { EventTime = now.AddMinutes(2), UserID = this.friendId, BoardID = null, Source = "c", Description = "user board", Type = 2000 });
                log.Insert(new EventLog { EventTime = now.AddMinutes(3), UserID = this.friendId, BoardID = 99, Source = "d", Description = "other board", Type = 1 });
                log.Insert(new EventLog { EventTime = now.AddMinutes(4), UserID = this.adminId, BoardID = BoardId, Source = "e", Description = "info", Type = 1 });

                return Task.CompletedTask;
            });
    }

    [OneTimeTearDown]
    public async Task DisposeAsync()
    {
        if (this.parity != null)
        {
            await this.parity.DisposeAsync();
        }
    }

    [Test]
    public async Task Watches()
    {
        (await this.parity.RunAsync(l => l.GetRepository<WatchForum>().ListAsync(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<WatchTopic>().ListAsync(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<WatchTopic>().ListAsync(this.adminId, 1, 1))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<WatchForum>().CheckAsync(this.adminId, this.forumId))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<WatchForum>().AddAsync(this.friendId, this.forumId);
                 await l.GetRepository<WatchTopic>().AddAsync(this.friendId, this.topicId);
                 return true;
             },
             "WatchForum",
             "WatchTopic")).ShouldBeTheSame("Created");
    }

    [Test]
    public async Task Activities()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Activity>().Notifications(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Activity>().Timeline(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Activity>().GetUnreadWatchTopics(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Activity>().CountUnreadByType(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Activity>().CountUnreadByTypeAsync(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Activity>().GetInboxAsync(this.adminId, null, 0, 3))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 l.GetRepository<Activity>().UpdateTopicNotification(this.adminId, this.topicId);
                 await l.GetRepository<Activity>().InsertNotificationAsync(this.friendId, "Parity.Other", true, this.adminId, topicId: this.topicId);
                 l.GetRepository<Activity>().MarkAllAsRead(this.adminId);
                 return true;
             },
             "Activity")).ShouldBeTheSame("Created");
    }

    [Test]
    public async Task EventLog()
    {
        (await this.parity.RunAsync(l => l.GetRepository<EventLog>().ListPaged(BoardId, 1000, 30, 0, 10, Since, Until, null)))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<EventLog>().ListPaged(BoardId, 1000, 30, 1, 2, Since, Until, null)))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<EventLog>().ListPaged(BoardId, 1000, 30, 0, 10, Since, Until, 1)))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<EventLog>().ListPaged(BoardId, 1000, 30, 0, 10, Since, Until, null, true)))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<EventLog>().CountByType(BoardId, Since, Until))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<EventLog>().DeleteBoardEntriesAsync(BoardId, spamOnly: true), "EventLog"))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<EventLog>().DeleteBoardEntriesAsync(BoardId, includeGlobal: true), "EventLog"))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<EventLog>().DeleteOld(-48, 30);
                 return l.GetRepository<EventLog>().Count(e => true);
             },
             "EventLog")).ShouldBeTheSame();
    }
}
