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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Model;
using SpinYaff.Core.Notifications;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// The recipient resolvers (40-05): groups, administrators, moderators, watchers and the resolvers of extensions.
/// </summary>
[TestFixture]
[NonParallelizable]
public class RecipientResolverTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private int forum;

    private int topic;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
            {
                var registry = NotificationPipeline.Register(b);
                registry.Register(
                    new NotificationType
                        {
                            Key = "Test.Submitted",
                            Category = "Test",
                            Supported = NotificationChannels.InApp,
                            DefaultEnabled = NotificationChannels.InApp,
                            TitleTag = "SUBMITTED"
                        });

                b.RegisterType<SubmitterResolver>().As<IRecipientResolver>();
                b.RegisterInstance(new VapidConfiguration());
                b.Register(c => new SpinYaff.Core.Services.DataBroker(c.Resolve<SpinYaff.Types.Interfaces.Data.Stores.IPageLoadStore>())).AsSelf();
            },
            useDatabase: true);

        this.db = this.board.Database;
        this.forum = this.db.AddForum("Forum");
        this.topic = this.db.AddTopic(this.forum, this.db.AddUser("Poster"));
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The watchers are the users the mails of the watched topics went to: topic and forum watchers, who can read the forum, without 'no notifications', unapproved and deleted users")]
    public async Task Watchers_Are_The_Users_Of_The_Watch_Mails_Test()
    {
        // the watchers get the mails of their watched topics (the default of a new user is no notifications)
        void Watch(User u) => u.NotificationType = (int)UserNotificationSetting.TopicsISubscribeTo;

        var poster = this.db.AddUser("Writer", Watch);
        var topicWatcher = this.db.AddUser("TopicWatcher", Watch);
        var forumWatcher = this.db.AddUser("ForumWatcher", Watch);
        var both = this.db.AddUser("Both", Watch);
        var noNotification = this.db.AddUser("Quiet", u => u.NotificationType = (int)UserNotificationSetting.NoNotification);
        var unapproved = this.db.AddUser("Unapproved", u =>
        {
            Watch(u);
            u.Flags = 0;
        });
        var deleted = this.db.AddUser(
            "Deleted",
            u =>
            {
                Watch(u);
                u.Flags = (int)(UserFlags.Flags.IsApproved | UserFlags.Flags.IsDeleted);
            });
        var cannotRead = this.db.AddUser("CannotRead", Watch);

        foreach (var user in new[] { poster, topicWatcher, forumWatcher, both, noNotification, unapproved, deleted })
        {
            this.db.AddForumAccess(user, this.forum);
        }

        using (var connection = this.db.Open())
        {
            foreach (var user in new[] { poster, topicWatcher, both, noNotification, unapproved, cannotRead })
            {
                connection.Insert(new WatchTopic { UserID = user, TopicID = this.topic, Created = DateTime.UtcNow });
            }

            foreach (var user in new[] { forumWatcher, both, deleted })
            {
                connection.Insert(new WatchForum { UserID = user, ForumID = this.forum, Created = DateTime.UtcNow });
            }
        }

        var topicWatchers = await this.ResolveAsync(RecipientSpec.TopicWatchers(this.topic));
        var forumWatchers = await this.ResolveAsync(RecipientSpec.ForumWatchers(this.forum));

        topicWatchers.Should().BeEquivalentTo([poster, topicWatcher, both]);
        forumWatchers.Should().BeEquivalentTo([forumWatcher, both]);

        // the list of the watch mails today (without the poster and the users who can't read)
        var mailList = await this.board.Current.GetRepository<User>().WatchMailListAsync(this.topic, poster);
        var readers = await this.board.Resolve<IForumAccessService>().GetUserIdsWithRightAsync(this.forum, ForumRight.Read);

        topicWatchers.Union(forumWatchers).Where(u => u != poster).Should()
            .BeEquivalentTo(mailList.Where(u => readers.Contains(u.ID)).Select(u => u.ID));
    }

    [Test]
    [Description("A role is the members of the group of the name on the board; the admins are the approved members of the admin groups")]
    public async Task Role_And_Admins_Test()
    {
        var reviewer = this.db.AddUser("Reviewer");
        var admin = this.db.AddUser("Admin");
        var unapprovedAdmin = this.db.AddUser("UnapprovedAdmin", u => u.Flags = 0);
        var other = this.db.AddUser("Other", u => u.BoardID = TestDatabase.BoardId + 1);

        var reviewers = this.db.AddForumAccess(reviewer, this.forum);
        var admins = this.db.AddForumAccess(admin, this.forum, groupFlags: GroupFlags.Flags.IsAdmin);

        using (var connection = this.db.Open())
        {
            connection.UpdateOnly(() => new Group { Name = "Reviewers" }, g => g.ID == reviewers);
            connection.Insert(new UserGroup { UserID = unapprovedAdmin, GroupID = admins });

            var otherGroup = (int)connection.Insert(
                new Group { BoardID = TestDatabase.BoardId + 1, Name = "Reviewers", SortOrder = 1 },
                selectIdentity: true);
            connection.Insert(new UserGroup { UserID = other, GroupID = otherGroup });
        }

        (await this.ResolveAsync(RecipientSpec.Role("Reviewers"))).Should().BeEquivalentTo([reviewer]);
        (await this.ResolveAsync(RecipientSpec.Role("Reviewers", TestDatabase.BoardId + 1))).Should().BeEquivalentTo([other]);
        (await this.ResolveAsync(RecipientSpec.Role("Nobody"))).Should().BeEmpty();
        (await this.ResolveAsync(RecipientSpec.Admins())).Should().BeEquivalentTo([admin]);
    }

    [Test]
    [Description("The moderators of a forum are the users with the moderator access")]
    public async Task Forum_Moderators_Test()
    {
        var moderator = this.db.AddUser("Moderator");
        var member = this.db.AddUser("Member");

        this.db.AddForumAccess(moderator, this.forum, TestActors.ModeratorAccess);
        this.db.AddForumAccess(member, this.forum);

        (await this.ResolveAsync(RecipientSpec.ForumModerators(this.forum))).Should().BeEquivalentTo([moderator]);
    }

    [Test]
    [Description("An extension resolves its own recipients (the submitter of an item), together with a role")]
    public async Task Custom_Resolver_Test()
    {
        var submitter = this.db.AddUser("Submitter");
        var reviewer = this.db.AddUser("Reviewer");

        var reviewers = this.db.AddForumAccess(reviewer, this.forum);

        using (var connection = this.db.Open())
        {
            connection.UpdateOnly(() => new Group { Name = "Reviewers" }, g => g.ID == reviewers);
        }

        SubmitterResolver.Submitters[42] = submitter;

        var result = await this.board.Resolve<INotificationService>().SendAsync(
                         new NotificationRequest
                             {
                                 TypeKey = "Test.Submitted",
                                 Recipients = RecipientSpec.Union(
                                     RecipientSpec.Custom("Test.Submitter", 42),
                                     RecipientSpec.Role("Reviewers"))
                             });

        result.Recipients.Should().Be(2);

        using var db2 = this.db.Open();
        db2.Select<Activity>().Select(a => a.UserID).Should().BeEquivalentTo([submitter, reviewer]);
    }

    private async Task<IReadOnlyCollection<int>> ResolveAsync(RecipientSpec spec)
    {
        var resolver = this.board.Resolve<IEnumerable<IRecipientResolver>>().Single(r => r.Key == spec.GetType().Name);

        return await resolver.ResolveAsync(spec, CancellationToken.None);
    }

    /// <summary>
    /// The resolver of an extension: the submitter of an item.
    /// </summary>
    private sealed class SubmitterResolver : IRecipientResolver
    {
        public static Dictionary<int, int> Submitters { get; } = [];

        public string Key => "Test.Submitter";

        public Task<IReadOnlyCollection<int>> ResolveAsync(RecipientSpec spec, CancellationToken ct)
        {
            var id = (int)((RecipientSpec.CustomSpec)spec).Args;

            return Task.FromResult<IReadOnlyCollection<int>>(Submitters.TryGetValue(id, out var user) ? [user] : []);
        }
    }
}
