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

namespace SpinYaff.Tests.Services.Moderation;

using System;
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// Merging and splitting topics (upstream YAF.NET TopicMergeSplitTests, on the service).
/// </summary>
[TestFixture]
public class TopicMergeServiceTests : ServiceTestBase
{
    private readonly DateTime start = DateTime.UtcNow.AddDays(-1);

    private ITopicMergeService Service => this.Resolve<ITopicMergeService>();

    [Test]
    [Description("The posts of both topics are sorted by their dates, the first post starts the topic, the merged topic is erased")]
    public async Task Merge_Sorts_Posts_By_Date_Test()
    {
        var target = this.AddTopic(this.Actors.MemberId, ("a1", 1), ("a3", 3));
        var source = this.AddTopic(this.Actors.ModeratorId, ("b2", 2), ("b4", 4));

        var result = await this.Service.MergeAsync(this.Actors.Moderator, source, target, false, 1);

        result.Succeeded.Should().BeTrue();
        result.Value.ID.Should().Be(target);

        var posts = this.Posts(target);

        posts.Select(m => m.MessageText).Should().Equal("a1", "b2", "a3", "b4");
        posts.Select(m => m.Position).Should().Equal(0, 1, 2, 3);
        posts[0].ReplyTo.Should().BeNull();
        posts.Skip(1).Should().AllSatisfy(m => m.ReplyTo.Should().Be(posts[0].ID));

        this.Board.Events.OfType<UpdateTopicLastPostEvent>().Should().Contain(e => e.TopicId == target);

        var topic = this.Topic(target);

        topic.NumPosts.Should().Be(4);
        topic.UserID.Should().Be(this.Actors.MemberId);

        this.Topic(source).Should().BeNull("the merged topic is erased");
    }

    [Test]
    [Description("Merging an older topic: its first post starts the topic, the starter of the topic changes")]
    public async Task Merge_Older_Topic_Test()
    {
        var target = this.AddTopic(this.Actors.MemberId, ("a2", 2));
        var source = this.AddTopic(this.Actors.ModeratorId, ("b1", 1), ("b3", 3));

        (await this.Service.MergeAsync(this.Actors.Moderator, source, target, false, 1)).Succeeded.Should().BeTrue();

        var posts = this.Posts(target);

        posts.Select(m => m.MessageText).Should().Equal("b1", "a2", "b3");
        posts[1].ReplyTo.Should().Be(posts[0].ID, "the old first post replies to the new first post");

        var topic = this.Topic(target);

        topic.UserID.Should().Be(this.Actors.ModeratorId);
        topic.Posted.Should().BeCloseTo(this.start.AddHours(1), TimeSpan.FromSeconds(1));
    }

    [Test]
    [Description("The watches, tags and reply drafts of the merged topic go to the other topic without duplicates, the poll and answer too if it has none")]
    public async Task Merge_Moves_Watches_Tags_Drafts_Poll_And_Answer_Test()
    {
        var target = this.AddTopic(this.Actors.MemberId, ("a1", 1));
        var source = this.AddTopic(this.Actors.ModeratorId, ("b2", 2), ("b3", 3));
        var answer = this.Posts(source)[1].ID;

        this.Resolve<IRepository<WatchTopic>>().Insert(new WatchTopic { TopicID = target, UserID = this.Actors.MemberId, Created = DateTime.UtcNow });
        this.Resolve<IRepository<WatchTopic>>().Insert(new WatchTopic { TopicID = source, UserID = this.Actors.MemberId, Created = DateTime.UtcNow });
        this.Resolve<IRepository<WatchTopic>>().Insert(new WatchTopic { TopicID = source, UserID = this.Actors.ModeratorId, Created = DateTime.UtcNow });

        var shared = this.Resolve<IRepository<Tag>>().Insert(new Tag { BoardID = TestDatabase.BoardId, TagName = "shared" });
        var own = this.Resolve<IRepository<Tag>>().Insert(new Tag { BoardID = TestDatabase.BoardId, TagName = "own" });

        this.Resolve<IRepository<TopicTag>>().Insert(new TopicTag { TopicID = target, TagID = shared });
        this.Resolve<IRepository<TopicTag>>().Insert(new TopicTag { TopicID = source, TagID = shared });
        this.Resolve<IRepository<TopicTag>>().Insert(new TopicTag { TopicID = source, TagID = own });

        var drafts = this.Resolve<IRepository<Draft>>();

        drafts.Insert(new Draft { UserID = this.Actors.MemberId, TopicID = target, MessageText = "member target", Updated = DateTime.UtcNow });
        drafts.Insert(new Draft { UserID = this.Actors.MemberId, TopicID = source, MessageText = "member source", Updated = DateTime.UtcNow });
        drafts.Insert(new Draft { UserID = this.Actors.ModeratorId, TopicID = source, MessageText = "moderator source", Updated = DateTime.UtcNow });

        var poll = this.Resolve<IRepository<Poll>>().Insert(new Poll { Question = "Why?", UserID = this.Actors.ModeratorId });

        await this.Resolve<IRepository<Topic>>().UpdateOnlyAsync(
            () => new Topic { PollID = poll, AnswerMessageId = answer },
            t => t.ID == source);

        (await this.Service.MergeAsync(this.Actors.Moderator, source, target, false, 1)).Succeeded.Should().BeTrue();

        var watches = this.Resolve<IRepository<WatchTopic>>();

        (await watches.GetAsync(w => w.TopicID == target)).Select(w => w.UserID).Should()
            .BeEquivalentTo([this.Actors.MemberId, this.Actors.ModeratorId]);
        (await watches.GetAsync(w => w.TopicID == source)).Should().BeEmpty();

        (await this.Resolve<IRepository<TopicTag>>().GetAsync(t => t.TopicID == target)).Select(t => t.TagID).Should()
            .BeEquivalentTo([shared, own]);

        (await drafts.GetAsync(d => d.TopicID == target)).Select(d => (d.UserID, d.MessageText)).Should().BeEquivalentTo(
            [(this.Actors.MemberId, "member target"), (this.Actors.ModeratorId, "moderator source")],
            "a draft of the other topic is kept");
        (await drafts.GetAsync(d => d.TopicID == source)).Should().BeEmpty();

        var topic = this.Topic(target);

        topic.PollID.Should().Be(poll);
        topic.AnswerMessageId.Should().Be(answer);
    }

    [Test]
    [Description("The other topic keeps its answer, the answer of the merged topic is no answer anymore")]
    public async Task Merge_Keeps_Answer_Of_Target_Test()
    {
        var target = this.AddTopic(this.Actors.MemberId, ("a1", 1), ("a2", 2));
        var source = this.AddTopic(this.Actors.ModeratorId, ("b3", 3), ("b4", 4));
        var targetAnswer = this.Posts(target)[1].ID;
        var sourceAnswer = this.Posts(source)[1].ID;

        var topics = this.Resolve<IRepository<Topic>>();

        await topics.UpdateOnlyAsync(() => new Topic { AnswerMessageId = targetAnswer }, t => t.ID == target);
        await topics.UpdateOnlyAsync(() => new Topic { AnswerMessageId = sourceAnswer }, t => t.ID == source);
        await this.SetAnswerFlagAsync(sourceAnswer);

        (await this.Service.MergeAsync(this.Actors.Moderator, source, target, false, 1)).Succeeded.Should().BeTrue();

        this.Topic(target).AnswerMessageId.Should().Be(targetAnswer);
        this.Message(sourceAnswer).MessageFlags.IsAnswer.Should().BeFalse();
    }

    [Test]
    [Description("A link is left in the old place when the board shows moved topics; links to the merged topic lead to the other topic")]
    public async Task Merge_Leaves_Link_Test()
    {
        var target = this.AddTopic(this.Actors.MemberId, ("a1", 1));
        var source = this.AddTopic(this.Actors.ModeratorId, ("b2", 2));
        var olderLink = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "older link", t => t.TopicMovedID = source);

        this.Board.BoardSettings.ShowMoved = true;

        (await this.Service.MergeAsync(this.Actors.Moderator, source, target, true, 3)).Succeeded.Should().BeTrue();

        var link = this.Topic(source);

        link.Should().NotBeNull();
        link.TopicMovedID.Should().Be(target);
        link.NumPosts.Should().Be(0);
        link.LinkDate.Should().BeCloseTo(DateTime.UtcNow.AddDays(3), TimeSpan.FromMinutes(1));

        this.Topic(olderLink).TopicMovedID.Should().Be(target);
    }

    [Test]
    [Description("No link without the board setting; members, links, deleted topics and the topic itself are refused")]
    public async Task Merge_Refused_Test()
    {
        var target = this.AddTopic(this.Actors.MemberId, ("a1", 1));
        var source = this.AddTopic(this.Actors.ModeratorId, ("b2", 2));
        var deleted = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "deleted", t => t.Flags |= 8);
        var link = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "link", t => t.TopicMovedID = target);

        (await this.Service.MergeAsync(this.Actors.Member, source, target, false, 1)).Succeeded.Should().BeFalse();
        (await this.Service.MergeAsync(this.Actors.Moderator, source, source, false, 1)).Succeeded.Should().BeFalse();
        (await this.Service.MergeAsync(this.Actors.Moderator, source, deleted, false, 1)).Succeeded.Should().BeFalse();
        (await this.Service.MergeAsync(this.Actors.Moderator, source, link, false, 1)).Succeeded.Should().BeFalse();
        (await this.Service.MergeAsync(this.Actors.Moderator, source, 0, false, 1)).Succeeded.Should().BeFalse();

        // a forum the moderator does not moderate
        var other = this.Database.AddForum("Other");
        this.Database.AddForumAccess(this.Actors.ModeratorId, other, TestDatabase.MemberAccess);
        var foreign = this.Database.AddTopic(other, this.Actors.MemberId, "foreign");
        this.Database.AddMessage(foreign, this.Actors.MemberId, "f1", this.start);

        (await this.Service.MergeAsync(this.Actors.Moderator, source, foreign, false, 1)).Succeeded.Should().BeFalse();

        this.Posts(source).Should().HaveCount(1, "nothing was merged");

        this.Board.BoardSettings.ShowMoved = false;

        (await this.Service.MergeAsync(this.Actors.Moderator, source, target, true, 1)).Succeeded.Should().BeTrue();

        this.Topic(source).Should().BeNull("no link when the board does not show moved topics");
    }

    [Test]
    [Description("Split into a new topic: the selected posts (never the first post) move, the first of them starts it; the subject is cut")]
    public async Task Split_To_New_Topic_Test()
    {
        var topic = this.AddTopic(this.Actors.MemberId, ("p1", 1), ("p2", 2), ("p3", 3), ("p4", 4));
        var posts = this.Posts(topic);

        var result = await this.Service.SplitToNewTopicAsync(
                         this.Actors.Moderator,
                         topic,
                         [posts[0].ID, posts[2].ID, posts[3].ID],
                         this.Actors.ForumId,
                         new string('s', 150));

        result.Succeeded.Should().BeTrue();
        result.Value.Moved.Should().Be(2, "the first post stays");
        result.Value.Topic.TopicName.Should().HaveLength(100);

        this.Posts(topic).Select(m => m.MessageText).Should().Equal("p1", "p2");
        this.Posts(result.Value.Topic.ID).Select(m => m.MessageText).Should().Equal("p3", "p4");
    }

    [Test]
    [Description("Split checks: nothing selected, no subject, invalid topic, no moderator")]
    public async Task Split_Refused_Test()
    {
        var topic = this.AddTopic(this.Actors.MemberId, ("p1", 1), ("p2", 2));
        var second = this.Posts(topic)[1].ID;

        (await this.Service.SplitToNewTopicAsync(this.Actors.Moderator, topic, [], this.Actors.ForumId, "new")).Succeeded.Should().BeFalse();
        (await this.Service.SplitToNewTopicAsync(this.Actors.Moderator, topic, [second], this.Actors.ForumId, "  ")).Succeeded.Should().BeFalse();
        (await this.Service.SplitToNewTopicAsync(this.Actors.Member, topic, [second], this.Actors.ForumId, "new")).Succeeded.Should().BeFalse();
        (await this.Service.SplitAsync(this.Actors.Moderator, topic, [second], topic)).Succeeded.Should().BeFalse();
        (await this.Service.SplitAsync(this.Actors.Moderator, topic, [second], 999999)).Succeeded.Should().BeFalse();

        this.Posts(topic).Should().HaveCount(2, "nothing was split");
    }

    [Test]
    [Description("Split into another topic: the posts move; the answer of the old topic is no answer anymore")]
    public async Task Split_To_Other_Topic_Moves_Answer_Test()
    {
        var topic = this.AddTopic(this.Actors.MemberId, ("p1", 1), ("p2", 2), ("p4", 4));
        var target = this.AddTopic(this.Actors.ModeratorId, ("t3", 3));
        var answer = this.Posts(topic)[1].ID;

        await this.Resolve<IRepository<Topic>>().UpdateOnlyAsync(() => new Topic { AnswerMessageId = answer }, t => t.ID == topic);
        await this.SetAnswerFlagAsync(answer);

        var result = await this.Service.SplitAsync(this.Actors.Moderator, topic, [answer], target);

        result.Succeeded.Should().BeTrue();
        result.Value.Moved.Should().Be(1);

        this.Posts(topic).Select(m => m.MessageText).Should().Equal("p1", "p4");
        this.Posts(target).Select(m => m.MessageText).Should().Contain("p2");
        this.Topic(topic).AnswerMessageId.Should().BeNull();
        this.Message(answer).MessageFlags.IsAnswer.Should().BeFalse();
    }

    [Test]
    [Description("The split page lists the posts of the topic with their authors, only for moderators")]
    public async Task Topic_Posts_For_Moderators_Test()
    {
        var topic = this.AddTopic(this.Actors.MemberId, ("p1", 1), ("p2", 2));

        var posts = await this.Service.GetTopicPostsAsync(this.Actors.Moderator, topic);

        posts.Select(p => p.Message.MessageText).Should().Equal("p1", "p2");
        posts.Should().OnlyContain(p => p.Author.ID == this.Actors.MemberId);

        (await this.Service.GetTopicPostsAsync(this.Actors.Member, topic)).Should().BeEmpty();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context; the subject of a new topic is filtered
        builder.RegisterType<BadWordReplace>().As<IBadWordReplace>();
    }

    private int AddTopic(int userId, params (string Text, int Hours)[] posts)
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, userId, $"Topic {posts[0].Text}");

        foreach (var (text, hours) in posts)
        {
            this.Database.AddMessage(topic, userId, text, this.start.AddHours(hours));
        }

        this.Resolve<IRepository<Topic>>().UpdateOnly(
            () => new Topic { NumPosts = posts.Length, Posted = this.start.AddHours(posts[0].Hours) },
            t => t.ID == topic);

        return topic;
    }

    private Topic Topic(int id) => this.Resolve<IRepository<Topic>>().GetById(id);

    private Message Message(int id) => this.Resolve<IRepository<Message>>().GetById(id);

    private System.Collections.Generic.List<Message> Posts(int topicId) =>
        [.. this.Resolve<IRepository<Message>>().Get(m => m.TopicID == topicId).OrderBy(m => m.Position)];

    private async Task SetAnswerFlagAsync(int messageId)
    {
        var message = this.Message(messageId);
        var flags = message.MessageFlags;

        flags.IsAnswer = true;

        await this.Resolve<IRepository<Message>>().UpdateOnlyAsync(() => new Message { Flags = flags.BitValue }, m => m.ID == messageId);
    }
}
