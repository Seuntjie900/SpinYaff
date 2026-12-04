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

namespace YAF.Tests.EfParity;

using Autofac;

using YAF.Core.Data;
using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.EfParity.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data.Stores;
using YAF.Types.Models;

/// <summary>
/// 50-08: the core stores (board, forum, user, topic, message, active, page load) give the same results, rows and
/// events with EF as with OrmLite.
/// </summary>
[TestFixture]
[NonParallelizable]
public class CoreStoreParityTests
{
    private static readonly DateTime Now = DateTime.UtcNow.AddHours(-1);

    private ParityForum parity;

    private int adminId;

    private int friendId;

    private int guestId;

    private int categoryId;

    private int forumId;

    private int topicId;

    private int otherTopicId;

    private int deletedTopicId;

    private int announcementId;

    private int firstMessageId;

    private int replyId;

    private int unapprovedId;

    private int deletedMessageId;

    private static int BoardId => 1;

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.parity = await ParityForum.CreateAsync(
            "yaf_core",
            locator =>
            {
                var admin = ParitySeed.Admin(locator);
                this.adminId = admin.ID;
                this.friendId = ParitySeed.AddUser(locator, "friend");
                this.guestId = locator.GetRepository<User>().GetSingle(u => u.BoardID == BoardId && (u.Flags & 4) == 4).ID;

                var forum = locator.GetRepository<Forum>().GetAll().OrderBy(f => f.ID).First();
                this.forumId = forum.ID;
                this.categoryId = forum.CategoryID;

                var topics = locator.GetRepository<Topic>();
                var messages = locator.GetRepository<Message>();

                this.topicId = topics.Insert(
                    new Topic { ForumID = this.forumId, UserID = this.adminId, Posted = Now, TopicName = "First topic", Flags = 0, NumPosts = 2, Views = 5 });
                this.otherTopicId = topics.Insert(
                    new Topic { ForumID = this.forumId, UserID = this.friendId, Posted = Now.AddMinutes(10), TopicName = "Second topic", Flags = 0, NumPosts = 1, Views = 1, UserName = "Starter" });
                this.deletedTopicId = topics.Insert(
                    new Topic { ForumID = this.forumId, UserID = this.friendId, Posted = Now.AddDays(-60), TopicName = "Deleted topic", Flags = 8, NumPosts = 1 });
                this.announcementId = topics.Insert(
                    new Topic { ForumID = this.forumId, UserID = this.adminId, Posted = Now.AddMinutes(20), TopicName = "Announcement", Flags = 0, NumPosts = 1, Priority = 1 });

                this.firstMessageId = messages.Insert(
                    new Message { TopicID = this.topicId, UserID = this.adminId, Posted = Now, IP = "127.0.0.1", Flags = 16, Position = 0, MessageText = "first post" });
                this.replyId = messages.Insert(
                    new Message
                    {
                        TopicID = this.topicId, UserID = this.friendId, Posted = Now.AddMinutes(1), IP = "127.0.0.2", Flags = 16, Position = 1,
                        MessageText = "a reply", ReplyTo = this.firstMessageId, Edited = Now.AddMinutes(2), IsModeratorChanged = true
                    });
                this.unapprovedId = messages.Insert(
                    new Message { TopicID = this.topicId, UserID = this.friendId, Posted = Now.AddMinutes(3), IP = "127.0.0.2", Flags = 0, Position = 2, MessageText = "not approved" });
                var secondTopicMessage = messages.Insert(
                    new Message { TopicID = this.otherTopicId, UserID = this.friendId, Posted = Now.AddMinutes(10), IP = "127.0.0.2", Flags = 16, Position = 0, MessageText = "second topic", UserName = "Starter" });
                this.deletedMessageId = messages.Insert(
                    new Message { TopicID = this.deletedTopicId, UserID = this.friendId, Posted = Now.AddDays(-60), IP = "127.0.0.2", Flags = 24, Position = 0, MessageText = "deleted" });
                var announcementMessage = messages.Insert(
                    new Message { TopicID = this.announcementId, UserID = this.adminId, Posted = Now.AddMinutes(20), IP = "127.0.0.1", Flags = 16, Position = 0, MessageText = "news" });

                topics.UpdateOnly(
                    () => new Topic { LastMessageID = this.replyId, LastPosted = Now.AddMinutes(1), LastUserID = this.friendId, LastMessageFlags = 16 },
                    t => t.ID == this.topicId);
                topics.UpdateOnly(
                    () => new Topic { LastMessageID = secondTopicMessage, LastPosted = Now.AddMinutes(10), LastUserID = this.friendId, LastMessageFlags = 16 },
                    t => t.ID == this.otherTopicId);
                topics.UpdateOnly(
                    () => new Topic { LastMessageID = this.deletedMessageId, LastPosted = Now.AddDays(-60), LastUserID = this.friendId, LastMessageFlags = 24 },
                    t => t.ID == this.deletedTopicId);
                topics.UpdateOnly(
                    () => new Topic { LastMessageID = announcementMessage, LastPosted = Now.AddMinutes(20), LastUserID = this.adminId, LastMessageFlags = 16 },
                    t => t.ID == this.announcementId);
                locator.GetRepository<Forum>().UpdateOnly(
                    () => new Forum { LastTopicID = this.announcementId, LastMessageID = announcementMessage, LastPosted = Now.AddMinutes(20), LastUserID = this.adminId, NumTopics = 3, NumPosts = 4 },
                    f => f.ID == this.forumId);

                locator.GetRepository<WatchTopic>().Insert(new WatchTopic { TopicID = this.topicId, UserID = this.friendId, Created = Now });
                locator.GetRepository<WatchTopic>().Insert(new WatchTopic { TopicID = this.topicId, UserID = this.adminId, Created = Now });
                locator.GetRepository<Thanks>().Insert(new Thanks { ThanksFromUserID = this.friendId, ThanksToUserID = this.adminId, MessageID = this.firstMessageId, ThanksDate = Now });
                locator.GetRepository<ReputationVote>().Insert(new ReputationVote { ReputationFromUserID = this.friendId, ReputationToUserID = this.adminId, VoteDate = Now }, false);
                locator.GetRepository<TopicReadTracking>().Insert(new TopicReadTracking { TopicID = this.topicId, UserID = this.adminId, LastAccessDate = Now.AddMinutes(-5) }, false);
                locator.GetRepository<ForumReadTracking>().Insert(new ForumReadTracking { ForumID = this.forumId, UserID = this.adminId, LastAccessDate = Now.AddMinutes(-5) }, false);

                var actives = locator.GetRepository<Active>();
                actives.Insert(
                    new Active
                    {
                        SessionID = "admin-session", BoardID = BoardId, UserID = this.adminId, IP = "127.0.0.1", Login = Now, LastActive = DateTime.UtcNow,
                        ForumID = this.forumId, TopicID = this.topicId, Browser = "Firefox", Platform = "Windows", Flags = 5
                    },
                    false);
                actives.Insert(
                    new Active
                    {
                        SessionID = "guest-session", BoardID = BoardId, UserID = this.guestId, IP = "127.0.0.9", Login = Now, LastActive = DateTime.UtcNow,
                        ForumID = this.forumId, Browser = "Bot", Platform = "Linux", Flags = 11
                    },
                    false);
                actives.Insert(
                    new Active
                    {
                        SessionID = "friend-session", BoardID = BoardId, UserID = this.friendId, IP = "127.0.0.2", Login = Now.AddMinutes(-30), LastActive = DateTime.UtcNow,
                        Browser = "Chrome", Platform = "Mac", Flags = null
                    },
                    false);

                var access = locator.GetRepository<ActiveAccess>();
                access.InsertPageAccess(BoardId, this.adminId, false);
                access.InsertPageAccess(BoardId, this.friendId, false);
                access.InsertPageAccess(BoardId, this.guestId, true);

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
    public async Task Board()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Board>().PostStatsAsync(BoardId, true))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Board>().PostStatsAsync(BoardId, false))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Board>().PostStatsAsync(99, false))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Board>().StatsAsync(BoardId))).ShouldBeTheSame().OrmLite.Result.Posts.Should().BeGreaterThan(0);
        (await this.parity.RunAsync(l => l.GetRepository<Board>().GetAllBoardIdsAsync())).ShouldBeTheSame();
    }

    [Test]
    public async Task Forums()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Forum>().ListAll(BoardId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Forum>().ListAllWithAccess(BoardId, this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Forum>().ListParentForums(this.categoryId, null))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Forum>().ListParentForums(this.categoryId, this.forumId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Forum>().ListAllFromCategory(this.categoryId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Forum>().ListAllSorted(BoardId, this.adminId, string.Empty))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Forum>().ListReadAsync(BoardId, this.adminId, null, null, true, 0, 10))).ShouldBeTheSame().OrmLite.Result.Should().NotBeEmpty();
        (await this.parity.RunAsync(l => l.GetRepository<Forum>().ListReadAsync(BoardId, this.guestId, this.categoryId, null, false, 0, 1))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Forum>().ModerateList(this.adminId, BoardId))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<Forum>().UpdateStats(this.forumId);
                 return Task.FromResult(0);
             },
             "Forum")).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<Forum>().UpdateLastPost(this.forumId);
                 return Task.FromResult(0);
             },
             "Forum")).ShouldBeTheSame();
    }

    [Test]
    public async Task Users()
    {
        (await this.parity.RunAsync(l => l.GetRepository<User>().LatestAsync(BoardId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<User>().LastActiveAsync(BoardId, this.guestId, Now.AddDays(-1), 10))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<User>().WatchMailListAsync(this.topicId, this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<User>().GroupEmailCounts(BoardId)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<User>().LazyDataAsync(this.adminId, BoardId, true, true, true))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<User>().LazyDataAsync(this.friendId, BoardId, false, false, false))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<User>().ListAdminsAsync())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<User>().GetRecentUsersAsync())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<User>().GetForumModeratorsAsync())).ShouldBeTheSame();
    }

    [Test]
    public async Task Topics()
    {
        var since = Now.AddDays(-1);
        var to = DateTime.UtcNow.AddDays(1);

        (await this.parity.RunAsync(l => l.GetRepository<Topic>().GetTopicFromMessageAsync(this.replyId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().ListWatchedPaged(this.adminId, since, to, 0, 10, true)))).ShouldBeTheSame().OrmLite.Result.Should().NotBeEmpty();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().ListActivePaged(this.adminId, since, to, 0, 10, true)))).ShouldBeTheSame().OrmLite.Result.Should().NotBeEmpty();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().ListUnansweredPaged(this.adminId, since, to, 0, 10, false)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().ListByUserPaged(this.friendId, since, to, 0, 1, false)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().ListPaged(this.forumId, this.adminId, since, 0, 10, true)))).ShouldBeTheSame().OrmLite.Result.Should().NotBeEmpty();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().ListPaged(this.forumId, this.adminId, null, 0, 10, false)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().ListAnnouncementsPaged(this.forumId, this.guestId, 0, 10, false)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().RssLatest(BoardId, 10, this.adminId)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().RssList(this.forumId, this.adminId, 10)))).ShouldBeTheSame();

        foreach (var sort in new[] { 0, 1, 2, 3 })
        {
            (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().Latest(BoardId, 0, 10, this.adminId, true, true, sort)))).ShouldBeTheSame();
        }

        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().Latest(BoardId, this.categoryId, 1, this.friendId, false, false)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Topic>().GetDeletedTopicsAsync(BoardId, null))).ShouldBeTheSame().OrmLite.Result.Should().ContainSingle();
        (await this.parity.RunAsync(l => l.GetRepository<Topic>().GetDeletedTopicsAsync(BoardId, "Del"))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().GetDeletedTopicsPaged(BoardId, null, 0, 10)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Topic>().GetTopic(this.topicId)))).ShouldBeTheSame();
    }

    [Test]
    public async Task Topic_Writes()
    {
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<Topic>().UpdateLastPostAsync(this.topicId);
                 return 0;
             },
             "Topic")).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<Topic>().DeleteAsync(this.forumId, this.otherTopicId, false);
                 return 0;
             },
             "Topic",
             "Message",
             "User")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Topic>().PruneAsync(BoardId, 0, 30, true), "Topic", "Message")).ShouldBeTheSame().OrmLite.Result.Should().Be(1);
        (await this.parity.RunAsync(l => l.GetRepository<Topic>().PruneAsync(BoardId, this.forumId, 30, false), "Topic", "Message")).ShouldBeTheSame();
    }

    [Test]
    public async Task Messages()
    {
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetMessage(this.replyId)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetMessageAsTuple(this.replyId)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetMessageWithAccess(this.replyId, this.friendId)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetDeletedMessages(BoardId)))).ShouldBeTheSame().OrmLite.Result.Should().ContainSingle();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetDeletedMessagesPaged(BoardId, 0, 10)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().PostListPaged(this.topicId, this.friendId, false, false, DateTime.MinValue.AddYears(1902), DateTime.UtcNow.AddDays(1), 0, 10, 0)))).ShouldBeTheSame().OrmLite.Result.Should().HaveCount(2);
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().PostListPaged(this.topicId, this.adminId, false, true, DateTime.MinValue.AddYears(1902), DateTime.UtcNow.AddDays(1), 5, 1, 1)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().LastPosts(this.topicId)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetAllUserMessages(this.friendId).ToList()))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetAllUserMessagesWithAccess(BoardId, this.friendId, this.adminId, 10)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetAllSearchMessagesByForum(this.forumId, []).ToList()))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetAllSearchMessagesByForum(this.forumId, [], Now.AddMinutes(5)).ToList()))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().Replies(this.firstMessageId)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().FindUnread(this.topicId, this.replyId, DateTime.MinValue, false)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().FindUnread(this.topicId, 999999, Now.AddSeconds(30), false)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().FindUnread(this.topicId, null, DateTime.UtcNow.AddDays(1), true)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().FindUnread(this.topicId, null, DateTime.MinValue, false)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Message>().UnapprovedAsync(this.forumId))).ShouldBeTheSame().OrmLite.Result.Should().ContainSingle();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetUserLastPosted(this.friendId)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Message>().GetUserLastPosted(this.friendId, "10.0.0.1")))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<Message>().UpdateUserPostCountAsync(this.friendId);
                 return 0;
             },
             "User")).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<Message>().ReportResolveAsync(this.replyId, this.adminId);
                 return 0;
             },
             "Message")).ShouldBeTheSame();
    }

    [Test]
    public async Task Actives()
    {
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Active>().ListForum(this.forumId)))).ShouldBeTheSame().OrmLite.Result.Should().HaveCount(2);
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Active>().ListTopic(this.topicId)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Active>().List(true, 60)), "Active")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Active>().List(false, 60)), "Active")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Active>().List(true, 10)), "Active")).ShouldBeTheSame();

        foreach (var (guests, crawlers) in new[] { (true, true), (true, false), (false, true), (false, false) })
        {
            (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Active>().ListUsersPaged(this.adminId, guests, crawlers, 1, 10)))).ShouldBeTheSame();
        }

        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Active>().ListUsersPaged(this.adminId, true, true, 0, 1, hideHidden: true)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<Active>().Stats(BoardId)))).ShouldBeTheSame();
    }

    [Test]
    public async Task PageLoad()
    {
        static IPageLoadStore Store(YAF.Core.Context.BoardContext l) => DataEngineStores.Resolve<IPageLoadStore>(l.Get<ILifetimeScope>());

        (await this.parity.RunAsync(l => Task.FromResult(Store(l).GetType().Name))).Ef.Result.Should().Be("EfPageLoadStore");

        // a guest on the forum, a user on a message, a crawler on a topic
        (await this.parity.RunAsync(
             l => Task.FromResult(
                 Store(l).GetPageLoad("guest-session", BoardId, null, "127.0.0.9", "/", null, null, "board", "Bot", "Linux", "agent", null, this.forumId, null, null, false, false)),
             "Active")).ShouldBeTheSame("LastActive", "Login");
        (await this.parity.RunAsync(
             l => Task.FromResult(
                 Store(l).GetPageLoad("new-session", BoardId, l.GetRepository<User>().GetById(this.friendId).ProviderUserKey, "127.0.0.2", "/", null, null, "posts", "Chrome", "Mac", "agent", null, null, null, this.replyId, false, false)),
             "Active")).ShouldBeTheSame("LastActive", "Login");
        (await this.parity.RunAsync(
             l => Task.FromResult(
                 Store(l).GetPageLoad("crawler-session", BoardId, null, "127.0.0.9", "/", null, null, "topics", "Bot", "Linux", "agent", 999, null, this.topicId, null, true, false)),
             "Active")).ShouldBeTheSame("LastActive", "Login");
        (await this.parity.RunAsync(l => Store(l).BoardLayoutAsync(BoardId, this.adminId, 0, 10, 0, null))).ShouldBeTheSame();
    }

    /// <summary>
    /// The time of <c>GetPageLoad</c> (every request): a registered user on a message, after a warm-up. Explicit, the
    /// times go to the output (50-08 target: EF at most 10 % slower).
    /// </summary>
    [Test]
    [Explicit("a timing, not a check")]
    public async Task PageLoad_Timing()
    {
        const int Runs = 300;

        var times = await this.parity.RunAsync(
                        l =>
                        {
                            var store = DataEngineStores.Resolve<IPageLoadStore>(l.Get<ILifetimeScope>());
                            var userKey = l.GetRepository<User>().GetById(this.friendId).ProviderUserKey;

                            void Load() =>
                                store.GetPageLoad("timing-session", BoardId, userKey, "127.0.0.2", "/", null, null, "posts", "Chrome", "Mac", "agent", null, null, null, this.replyId, false, false);

                            for (var i = 0; i < 50; i++)
                            {
                                Load();
                            }

                            var watch = System.Diagnostics.Stopwatch.StartNew();

                            for (var i = 0; i < Runs; i++)
                            {
                                Load();
                            }

                            return Task.FromResult(watch.Elapsed.TotalMilliseconds / Runs);
                        });

        TestContext.Out.WriteLine($"GetPageLoad: OrmLite {times.OrmLite.Result:F2} ms, EF {times.Ef.Result:F2} ms");
    }

    [Test]
    public async Task Service_Queries()
    {
        // 50-09: the queries the services ran on OrmLite
        (await this.parity.RunAsync(l => l.GetRepository<User>().GetApprovedUserIdsAsync(BoardId))).ShouldBeTheSame().OrmLite.Result.Should().Contain(this.friendId);
        (await this.parity.RunAsync(l => Task.FromResult(l.GetRepository<User>().GetAvatars([this.adminId, this.friendId, 999])))).ShouldBeTheSame().OrmLite.Result.Should().HaveCount(2);

        foreach (var approved in new[] { true, false })
        {
            (await this.parity.RunAsync(
                 async l =>
                 {
                     var row = await l.GetRepository<User>().GetBoardUserAsync(this.friendId, BoardId, approved);

                     // the access row of a user is any of the user's rows (no order), so only its user is compared
                     return new { row.Item1, row.Item2, AccessUser = row.Item3.UserID };
                 })).ShouldBeTheSame();
        }

        (await this.parity.RunAsync(l => l.GetRepository<User>().GetBoardUserAsync(999, BoardId, true))).ShouldBeTheSame();

        // the name filters are a plain LIKE in both, on PostgreSQL it does not ignore the case
        foreach (var name in new[] { null, "FRI", "fri", "end", "nobody" })
        {
            (await this.parity.RunAsync(
                 l => Task.FromResult(
                     l.GetRepository<User>().GetUsersPaged(BoardId, 0, 10, name, null, null, false, null, null, true, false)))).ShouldBeTheSame();
        }

        (await this.parity.RunAsync(
             l => Task.FromResult(
                 l.GetRepository<User>().GetUsersPaged(BoardId, 0, 1, null, "PARITY", Now.AddYears(-1), false, 1, null, false, true)))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l => Task.FromResult(
                 l.GetRepository<User>().GetUsersPaged(BoardId, 1, 1, null, null, null, true, null, 1, true, true)))).ShouldBeTheSame();

        (await this.parity.RunAsync(
             l => Task.FromResult(
                 l.GetRepository<User>().ListMembersPaged(BoardId, null, null, char.MinValue, "riend", 0, 10, 1, null, null, null, null, null, 0))))
            .ShouldBeTheSame();

        foreach (var (letter, sorts) in new[] { ('F', new int?[] { 2, null, null, null, null }), ('#', new int?[] { 1, 2, 1, 2, 1 }), (char.MinValue, new int?[] { null, 1, null, 2, null }) })
        {
            (await this.parity.RunAsync(
                 l => Task.FromResult(
                     l.GetRepository<User>().ListMembersPaged(BoardId, 1, null, letter, null, 0, 10, sorts[0], sorts[1], sorts[2], sorts[3], sorts[4], 0, 3)))).ShouldBeTheSame();
        }

        // Contains, StartsWith and EndsWith are the same LIKE (with the case) on both
        (await this.parity.RunAsync(
             l => l.GetRepository<User>().GetAsync(u => u.Name.Contains("rie") || u.DisplayName.StartsWith("fr") || u.Email.EndsWith("TEST")))).ShouldBeTheSame()
            .OrmLite.Result.Should().ContainSingle();

        (await this.parity.RunAsync(
             async l =>
             {
                 var definition = await l.GetRepository<ProfileDefinition>().InsertAsync(
                                      new ProfileDefinition { BoardID = BoardId, Name = "Hobby", DataType = "Text", DefaultValue = string.Empty, Length = 50, ShowInUserInfo = true, ShowOnRegisterPage = false });

                 await l.GetRepository<ProfileCustom>().InsertAsync(new ProfileCustom { UserID = this.adminId, ProfileDefinitionID = definition, Value = "chess" }, false);
                 await l.GetRepository<ProfileCustom>().InsertAsync(new ProfileCustom { UserID = this.friendId, ProfileDefinitionID = definition, Value = "go" }, false);

                 return await l.GetRepository<ProfileCustom>().UsageCountsAsync(BoardId);
             },
             "ProfileDefinition",
             "ProfileCustom")).ShouldBeTheSame().OrmLite.Result.Should().ContainSingle().Which.Value.Should().Be(2);

        (await this.parity.RunAsync(
             async l =>
             {
                 var album = await l.GetRepository<UserAlbum>().InsertAsync(new UserAlbum { UserID = this.adminId, Title = "Album", Updated = Now });

                 foreach (var file in new[] { "a.png", "b.png" })
                 {
                     await l.GetRepository<UserAlbumImage>().InsertAsync(
                         new UserAlbumImage { AlbumID = album, FileName = file, Bytes = 1, ContentType = "image/png", Uploaded = Now, Downloads = 0 });
                 }

                 return l.GetRepository<UserAlbumImage>().CountByAlbums([album, 999]);
             },
             "UserAlbum",
             "UserAlbumImage")).ShouldBeTheSame().OrmLite.Result.Should().ContainSingle().Which.Value.Should().Be(2);

        (await this.parity.RunAsync(
             async l =>
             {
                 var repository = l.GetRepository<PrivateMessage>();

                 foreach (var (from, to, flags) in new[] { (this.adminId, this.friendId, 0), (this.friendId, this.adminId, 0), (this.adminId, this.friendId, 2), (this.friendId, this.adminId, 4) })
                 {
                     await repository.InsertAsync(
                         new PrivateMessage { FromUserId = from, ToUserId = to, Created = Now, Flags = flags, Body = "hello" });
                 }

                 await repository.MarkAllReadAsync(this.adminId);

                 return await repository.GetLastConversationIdsAsync(this.adminId);
             },
             "PrivateMessage")).ShouldBeTheSame().OrmLite.Result.Should().ContainSingle();
    }

}
