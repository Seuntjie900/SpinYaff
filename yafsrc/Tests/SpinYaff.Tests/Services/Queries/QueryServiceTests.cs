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

using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// <see cref="ITopicQueryService"/> and <see cref="IForumQueryService"/>.
/// </summary>
[TestFixture]
public class QueryServiceTests : ServiceTestBase
{
    private int topicId;

    private int deletedId;

    private int hiddenForum;

    private ITopicQueryService Topics => this.Resolve<ITopicQueryService>();

    private IForumQueryService Forums => this.Resolve<IForumQueryService>();

    [SetUp]
    public void SetUp()
    {
        this.topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Discussion");

        for (var i = 0; i < 5; i++)
        {
            this.Database.AddMessage(
                this.topicId,
                this.Actors.MemberId,
                $"Post {i}",
                DateTime.UtcNow.AddMinutes(-10 + i));
        }

        this.deletedId = this.Database.AddMessage(
            this.topicId,
            this.Actors.MemberId,
            "Deleted",
            configure: m => m.Flags |= (int)MessageFlags.Flags.IsDeleted);

        this.hiddenForum = this.Database.AddForum("Hidden");
    }

    [Test]
    public async Task GetTopic_Needs_Read_Access()
    {
        (await this.Topics.GetTopicAsync(this.Actors.Guest, this.topicId)).TopicName.Should().Be("Discussion");
        (await this.Topics.GetTopicAsync(this.Actors.Guest, 99999)).Should().BeNull();

        var hiddenTopic = this.Database.AddTopic(this.hiddenForum, this.Actors.MemberId, "Secret");

        (await this.Topics.GetTopicAsync(this.Actors.Member, hiddenTopic)).Should().BeNull();
        (await this.Topics.GetPostsAsync(this.Actors.Member, hiddenTopic, 0, 10)).Should().BeEmpty();
    }

    [Test]
    public async Task Posts_Are_Paged()
    {
        var first = await this.Topics.GetPostsAsync(this.Actors.Member, this.topicId, 0, 2);
        var last = await this.Topics.GetPostsAsync(this.Actors.Member, this.topicId, 2, 2);

        first.Select(p => p.Message).Should().Equal("Post 0", "Post 1");
        last.Select(p => p.Message).Should().Equal("Post 4");
        first[0].TotalRows.Should().Be(5);
    }

    [Test]
    public async Task Deleted_Posts_Only_For_Moderators_Unless_Shown_To_All()
    {
        (await this.Topics.ShowDeletedAsync(this.Actors.Member, this.Actors.ForumId)).Should().BeFalse();
        (await this.Topics.ShowDeletedAsync(this.Actors.Moderator, this.Actors.ForumId)).Should().BeTrue();
        (await this.Topics.ShowDeletedAsync(this.Actors.Admin, this.Actors.ForumId)).Should().BeTrue();

        (await this.Topics.GetPostsAsync(this.Actors.Member, this.topicId, 0, 20)).Should().HaveCount(5);
        (await this.Topics.GetPostsAsync(this.Actors.Moderator, this.topicId, 0, 20)).Should().HaveCount(6);
        (await this.Topics.GetPostsAsync(this.Actors.Moderator, this.topicId, 0, 20, showDeleted: false)).Should()
            .HaveCount(5);

        this.Board.BoardSettings.ShowDeletedMessagesToAll = true;

        (await this.Topics.ShowDeletedAsync(this.Actors.Member, this.Actors.ForumId)).Should().BeTrue();
    }

    [Test]
    [Description("A topic whose only post waits for approval has no posts to show and is awaiting approval (no error is logged for it, bug #9); a topic with an approved post is not")]
    public async Task Topic_Of_An_Unapproved_Post_Is_Awaiting_Approval()
    {
        var waiting = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Held back");

        this.Database.AddMessage(
            waiting,
            this.Actors.MemberId,
            "Waits for a moderator",
            configure: m => m.Flags &= ~(int)MessageFlags.Flags.IsApproved);

        (await this.Topics.GetPostsAsync(this.Actors.Member, waiting, 0, 20)).Should().BeEmpty();
        (await this.Topics.IsAwaitingApprovalAsync(this.Actors.Member, waiting)).Should().BeTrue();
        (await this.Topics.IsAwaitingApprovalAsync(this.Actors.Guest, waiting)).Should().BeTrue();

        (await this.Topics.IsAwaitingApprovalAsync(this.Actors.Member, this.topicId)).Should()
            .BeFalse("the topic has approved posts");
        (await this.Topics.IsAwaitingApprovalAsync(this.Actors.Member, 99999)).Should()
            .BeFalse("there is no such topic");

        var hiddenTopic = this.Database.AddTopic(this.hiddenForum, this.Actors.MemberId, "Secret");

        this.Database.AddMessage(
            hiddenTopic,
            this.Actors.MemberId,
            "Secret and waiting",
            configure: m => m.Flags &= ~(int)MessageFlags.Flags.IsApproved);

        (await this.Topics.IsAwaitingApprovalAsync(this.Actors.Member, hiddenTopic)).Should()
            .BeFalse("the member can't read the topic");
    }

    [Test]
    public async Task FindMessage_Finds_The_First_Unread_Message()
    {
        var found = await this.Topics.FindMessageAsync(this.Actors.Member, this.topicId, null, DateTime.UtcNow.AddMinutes(-7.5));

        found.MessagePosition.Should().Be(3);

        var notReadable = await this.Topics.FindMessageAsync(this.Actors.Member, 99999, null, DateTime.UtcNow);

        notReadable.MessageID.Should().Be(0);
    }

    [Test]
    public async Task Next_And_Previous_Topic()
    {
        var older = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Older", t => t.LastPosted = DateTime.UtcNow.AddDays(-1));

        using (var db = this.Database.Open())
        {
            db.UpdateOnly(() => new Topic { LastPosted = DateTime.UtcNow }, t => t.ID == this.topicId);
        }

        (await this.Topics.GetAdjacentTopicAsync(this.Actors.Member, this.topicId, true))?.ID.Should().Be(older);
        (await this.Topics.GetAdjacentTopicAsync(this.Actors.Member, older, false))?.ID.Should().Be(this.topicId);
    }

    [Test]
    public async Task Topics_And_Announcements_Of_A_Forum()
    {
        var announcement = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Announcement", t => t.Priority = 2);
        this.Database.AddMessage(announcement, this.Actors.MemberId, "Read this");

        var topics = await this.Topics.GetTopicsAsync(this.Actors.Member, this.Actors.ForumId, DateTime.MinValue, 0, 20);
        var announcements = await this.Topics.GetAnnouncementsAsync(this.Actors.Member, this.Actors.ForumId, 0, 10);

        topics.Select(t => t.Subject).Should().Contain("Discussion").And.NotContain("Announcement");
        announcements.Select(t => t.Subject).Should().Equal("Announcement");

        (await this.Topics.GetTopicsAsync(this.Actors.Member, this.hiddenForum, DateTime.MinValue, 0, 20)).Should().BeEmpty();
    }

    [Test]
    public void Topic_Notifications_Are_Only_Marked_For_Members_With_Activity()
    {
        FluentActions.Invoking(() => this.Topics.MarkTopicNotificationsSeen(this.Actors.Guest, this.topicId))
            .Should().NotThrow();
        FluentActions.Invoking(() => this.Topics.MarkTopicNotificationsSeen(this.Actors.Member, this.topicId))
            .Should().NotThrow();
    }

    [Test]
    public void Readable_Forums_Of_Any_User()
    {
        this.Forums.GetReadableForums(this.Actors.Member).Select(f => f.ID).Should().Equal(this.Actors.ForumId);
        this.Forums.GetReadableForums(this.Actors.Member, 99999).Should().BeEmpty();
    }

    [Test]
    public async Task Watch_A_Forum()
    {
        (await this.Forums.SetForumWatchAsync(this.Actors.Guest, this.Actors.ForumId, true)).Error.Should()
            .BeEquivalentTo(new { Page = "TOPICS", Tag = "WARN_LOGIN_FORUMWATCH" });
        (await this.Forums.SetForumWatchAsync(this.Actors.Member, this.hiddenForum, true)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);

        await this.Forums.SetForumWatchAsync(this.Actors.Member, this.Actors.ForumId, true);
        (await this.Forums.IsWatchingForumAsync(this.Actors.Member, this.Actors.ForumId)).Should().BeTrue();

        await this.Forums.SetForumWatchAsync(this.Actors.Member, this.Actors.ForumId, false);
        (await this.Forums.IsWatchingForumAsync(this.Actors.Member, this.Actors.ForumId)).Should().BeFalse();
    }

    [Test]
    public async Task Watch_All_Readable_Forums()
    {
        (await this.Forums.WatchAllForumsAsync(this.Actors.Guest)).Failure.Should().Be(ServiceFailure.AccessDenied);

        await this.Forums.WatchAllForumsAsync(this.Actors.Member);
        await this.Forums.WatchAllForumsAsync(this.Actors.Member);

        (await this.Board.Current.GetRepository<WatchForum>().GetAsync(w => w.UserID == this.Actors.MemberId))
            .Select(w => w.ForumID).Should().Equal(this.Actors.ForumId);
    }

    [Test]
    public void Topic_Lists_Of_The_Account()
    {
        var hiddenTopic = this.Database.AddTopic(this.hiddenForum, this.Actors.MemberId, "Secret");
        this.Database.AddMessage(hiddenTopic, this.Actors.MemberId, "Secret post");

        var own = this.Topics.GetTopicList(this.Actors.Member, TopicListMode.User, DateTime.MinValue, 0, 20);

        own.Select(t => t.Subject).Should().Contain("Discussion").And.NotContain("Secret");

        this.Topics.GetTopicList(this.Actors.Member, (TopicListMode)99, DateTime.MinValue, 0, 20).Should().BeEmpty();
    }

    [Test]
    [Description("Unread Topics: the topics with a post newer than the read tracking of the topic and of its forum (database read tracking)")]
    public async Task Unread_Topics_Test()
    {
        this.Board.BoardSettings.UseReadTrackingByDatabase = true;

        var posted = DateTime.UtcNow.AddHours(-2);
        var otherForum = this.Database.AddForum("Read forum");

        this.Database.AddForumAccess(this.Actors.MemberId, otherForum);
        this.Board.GrantAccess(this.Actors.MemberId, otherForum);

        var unread = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "Unread", t => t.LastPosted = posted);
        var readTopic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "Read topic", t => t.LastPosted = posted);
        var readAgainLater = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "New post since", t => t.LastPosted = posted);
        var inReadForum = this.Database.AddTopic(otherForum, this.Actors.ModeratorId, "Forum read", t => t.LastPosted = posted);

        var topicRead = this.Board.Current.GetRepository<TopicReadTracking>();

        await topicRead.InsertAsync(new TopicReadTracking { UserID = this.Actors.MemberId, TopicID = readTopic, LastAccessDate = posted.AddMinutes(5) });
        await topicRead.InsertAsync(new TopicReadTracking { UserID = this.Actors.MemberId, TopicID = readAgainLater, LastAccessDate = posted.AddMinutes(-5) });

        await this.Board.Current.GetRepository<ForumReadTracking>().InsertAsync(
            new ForumReadTracking { UserID = this.Actors.MemberId, ForumID = otherForum, LastAccessDate = posted.AddMinutes(5) });

        var list = this.Topics.GetTopicList(this.Actors.Member, TopicListMode.Unread, DateTime.UtcNow.AddDays(-31), 0, 20);

        list.Select(t => t.TopicID).Should().Contain([unread, readAgainLater]).And.NotContain([readTopic, inReadForum]);
        list.Should().OnlyContain(t => t.TotalRows == list.Count);
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the query services are registered by the test board context
    }
}
