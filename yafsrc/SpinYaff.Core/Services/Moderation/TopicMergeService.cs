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

namespace SpinYaff.Core.Services.Moderation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Merging and splitting topics (upstream YAF.NET c871640c65).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class TopicMergeService : ITopicMergeService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TopicMergeService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public TopicMergeService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<List<(Message Message, User Author)>> GetTopicPostsAsync(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null || !await this.Get<IForumAccessService>().CanModerateAsync(actor, topic.ForumID))
        {
            return [];
        }

        var messages = (await this.GetRepository<Message>().GetAsync(m => m.TopicID == topicId))
            .OrderBy(m => m.Position).ThenBy(m => m.Posted).ToList();

        var userIds = messages.Select(m => m.UserID).Distinct().ToList();

        var users = (await this.GetRepository<User>().GetAsync(u => userIds.Contains(u.ID))).ToDictionary(u => u.ID);

        return [.. messages.Select(m => (m, users.GetValueOrDefault(m.UserID)))];
    }

    /// <inheritdoc />
    public async Task<ServiceResult<Topic>> MergeAsync(
        IForumActor actor,
        int sourceTopicId,
        int targetTopicId,
        bool leavePointer,
        int linkDays)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var source = await this.GetRepository<Topic>().GetByIdAsync(sourceTopicId);
        var target = targetTopicId == 0 ? null : await this.GetRepository<Topic>().GetByIdAsync(targetTopicId);

        if (source is null || source.TopicMovedID.HasValue)
        {
            return ServiceResult<Topic>.From(ServiceResult.NotFound());
        }

        // another topic (not deleted, not the link of a moved topic) ...
        if (target is null || target.ID == source.ID || target.TopicFlags.IsDeleted || target.TopicMovedID.HasValue)
        {
            return ServiceResult<Topic>.From(ServiceResult.Fail("MERGETOPIC", "NO_TOPIC"));
        }

        // ... and the actor moderates both forums
        var access = this.Get<IForumAccessService>();

        if (!await access.CanModerateAsync(actor, source.ForumID) || !await access.CanModerateAsync(actor, target.ForumID))
        {
            return ServiceResult<Topic>.From(ServiceResult.AccessDenied());
        }

        await this.MergeTopicsAsync(source, target, leavePointer && this.Get<BoardSettings>().ShowMoved, linkDays);

        await this.Get<IModerationLog>().AddAsync(
            actor,
            ModerationActionType.MergeTopic,
            source.UserID,
            source,
            details: target.TopicName);

        return ServiceResult.Ok(target);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<(Topic Topic, int Moved)>> SplitAsync(
        IForumActor actor,
        int topicId,
        IList<int> messageIds,
        int targetTopicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);
        var target = targetTopicId == 0 ? null : await this.GetRepository<Topic>().GetByIdAsync(targetTopicId);

        if (topic is null)
        {
            return ServiceResult<(Topic, int)>.From(ServiceResult.NotFound());
        }

        // another topic (not deleted, not the link of a moved topic)
        if (target is null || target.ID == topic.ID || target.TopicFlags.IsDeleted || target.TopicMovedID.HasValue)
        {
            return ServiceResult<(Topic, int)>.From(ServiceResult.Fail("SPLITTOPIC", "NO_TOPIC"));
        }

        var access = this.Get<IForumAccessService>();

        if (!await access.CanModerateAsync(actor, topic.ForumID) || !await access.CanModerateAsync(actor, target.ForumID))
        {
            return ServiceResult<(Topic, int)>.From(ServiceResult.AccessDenied());
        }

        var moved = await this.MovePostsAsync(topic, messageIds, target.ID);

        if (moved > 0)
        {
            await this.Get<IModerationLog>().AddAsync(
                actor,
                ModerationActionType.SplitTopic,
                topic.UserID,
                topic,
                details: target.TopicName);
        }

        return moved == 0
                   ? ServiceResult<(Topic, int)>.From(ServiceResult.Fail("SPLITTOPIC", "NO_POSTS"))
                   : ServiceResult.Ok((target, moved));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<(Topic Topic, int Moved)>> SplitToNewTopicAsync(
        IForumActor actor,
        int topicId,
        IList<int> messageIds,
        int forumId,
        string subject)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null)
        {
            return ServiceResult<(Topic, int)>.From(ServiceResult.NotFound());
        }

        subject = subject?.Trim();

        if (subject.IsNotSet())
        {
            return ServiceResult<(Topic, int)>.From(ServiceResult.Fail("SPLITTOPIC", "NO_SUBJECT"));
        }

        var access = this.Get<IForumAccessService>();

        if (!await access.CanModerateAsync(actor, topic.ForumID) || !await access.CanModerateAsync(actor, forumId))
        {
            return ServiceResult<(Topic, int)>.From(ServiceResult.AccessDenied());
        }

        var posts = await this.GetSplitPostsAsync(topic, messageIds);

        if (posts.Count == 0)
        {
            return ServiceResult<(Topic, int)>.From(ServiceResult.Fail("SPLITTOPIC", "NO_POSTS"));
        }

        if (subject.Length > 100)
        {
            subject = subject[..100];
        }

        var newTopicId = await this.GetRepository<Topic>().CreateByMessageAsync(
                             posts[0].ID,
                             forumId,
                             this.Get<IBadWordReplace>().Replace(subject));

        var moved = await this.MovePostsAsync(topic, messageIds, newTopicId);

        await this.Get<IModerationLog>().AddAsync(
            actor,
            ModerationActionType.SplitTopic,
            topic.UserID,
            topic,
            details: subject);

        return ServiceResult.Ok((await this.GetRepository<Topic>().GetByIdAsync(newTopicId), moved));
    }

    /// <summary>
    /// The posts of a topic that can be split (not the first post), sorted by their dates.
    /// </summary>
    /// <param name="topic">The topic.</param>
    /// <param name="messageIds">The selected posts.</param>
    /// <returns>The posts.</returns>
    private async Task<List<Message>> GetSplitPostsAsync(Topic topic, IList<int> messageIds)
    {
        var ids = messageIds?.Distinct().ToList() ?? [];

        if (ids.Count == 0)
        {
            return [];
        }

        var topicId = topic.ID;

        return [.. (await this.GetRepository<Message>().GetAsync(m => m.TopicID == topicId && m.Position > 0 && ids.Contains(m.ID)))
            .OrderBy(m => m.Posted).ThenBy(m => m.ID)];
    }

    /// <summary>
    /// Moves the selected posts of a topic into another topic.
    /// </summary>
    /// <param name="topic">The topic of the posts.</param>
    /// <param name="messageIds">The selected posts.</param>
    /// <param name="targetTopicId">The other topic.</param>
    /// <returns>The number of moved posts.</returns>
    private async Task<int> MovePostsAsync(Topic topic, IList<int> messageIds, int targetTopicId)
    {
        var posts = await this.GetSplitPostsAsync(topic, messageIds);

        var messages = this.GetRepository<Message>();

        foreach (var post in posts)
        {
            // the answer of the topic is handled by the move (the topic loses it, the post is no answer)
            await messages.MoveAsync(await this.GetRepository<Topic>().GetByIdAsync(topic.ID), post, targetTopicId, false);
        }

        if (posts.Count > 0)
        {
            await messages.UpdateSearchIndexOfTopicAsync(targetTopicId);

            var target = await this.GetRepository<Topic>().GetByIdAsync(targetTopicId);

            await this.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(target.ForumID, targetTopicId));
            await this.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(topic.ForumID, topic.ID));

            this.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(target.ForumID));
            this.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(topic.ForumID));
        }

        return posts.Count;
    }

    /// <summary>
    /// Merges a topic into another topic (both are checked).
    /// </summary>
    /// <param name="source">The topic that is merged.</param>
    /// <param name="target">The topic it is merged into.</param>
    /// <param name="leavePointer">Leave a link in the old place.</param>
    /// <param name="linkDays">The days the link is shown.</param>
    /// <returns>A task.</returns>
    private async Task MergeTopicsAsync(Topic source, Topic target, bool leavePointer, int linkDays)
    {
        var topics = this.GetRepository<Topic>();
        var messages = this.GetRepository<Message>();

        var sourceId = source.ID;
        var targetId = target.ID;

        // the posts of both topics, sorted by their dates
        await messages.UpdateOnlyAsync(() => new Message { TopicID = targetId }, m => m.TopicID == sourceId);

        var posts = (await messages.GetAsync(m => m.TopicID == targetId)).OrderBy(m => m.Posted).ThenBy(m => m.ID).ToList();

        for (var position = 0; position < posts.Count; position++)
        {
            var post = posts[position];
            var newPosition = position;

            if (post.Position != newPosition)
            {
                await messages.UpdateOnlyAsync(() => new Message { Position = newPosition }, m => m.ID == post.ID);
            }
        }

        // the first post starts the topic, the posts that replied to no post reply to it
        var first = posts.FirstOrDefault();

        if (first is not null)
        {
            var firstId = first.ID;

            await messages.UpdateOnlyAsync(() => new Message { ReplyTo = null }, m => m.ID == firstId);
            await messages.UpdateOnlyAsync(
                () => new Message { ReplyTo = firstId },
                m => m.TopicID == targetId && m.ReplyTo == null && m.ID != firstId);

            var views = target.Views + source.Views;

            await topics.UpdateOnlyAsync(
                () => new Topic
                      {
                          Posted = first.Posted,
                          UserID = first.UserID,
                          UserName = first.UserName,
                          UserDisplayName = first.UserDisplayName,
                          Views = views
                      },
                t => t.ID == targetId);
        }

        // the answer: the other topic keeps its answer, else the answer of the merged topic is the answer
        if (source.AnswerMessageId is { } answerId)
        {
            if (target.AnswerMessageId is null)
            {
                await topics.SetAnswerMessageAsync(targetId, answerId);
            }
            else
            {
                var answer = await messages.GetByIdAsync(answerId);

                if (answer is not null)
                {
                    var flags = answer.MessageFlags;

                    flags.IsAnswer = false;

                    await messages.UpdateFlagsAsync(answerId, flags.BitValue);
                }
            }
        }

        if (target.PollID is null && source.PollID is not null)
        {
            var pollId = source.PollID;

            await topics.UpdateOnlyAsync(() => new Topic { PollID = pollId }, t => t.ID == targetId);
        }

        await this.MoveWatchesAsync(sourceId, targetId);
        await this.MoveTagsAsync(sourceId, targetId);
        await this.MoveDraftsAsync(sourceId, targetId);
        await this.MoveEventAsync(sourceId, targetId);

        await this.GetRepository<Activity>().UpdateOnlyAsync(() => new Activity { TopicID = targetId }, a => a.TopicID == sourceId);

        await this.GetRepository<Active>().UpdateOnlyAsync(() => new Active { TopicID = targetId }, a => a.TopicID == sourceId);

        // the links to the merged topic lead to the other topic
        await topics.UpdateOnlyAsync(() => new Topic { TopicMovedID = targetId }, t => t.TopicMovedID == sourceId);

        if (leavePointer)
        {
            await this.GetRepository<TopicReadTracking>().DeleteAsync(x => x.TopicID == sourceId);

            var linkDate = DateTime.UtcNow.AddDays(Math.Clamp(linkDays, 1, 36500));

            await topics.UpdateOnlyAsync(
                () => new Topic
                      {
                          TopicMovedID = targetId,
                          LinkDate = linkDate,
                          NumPosts = 0,
                          PollID = null,
                          AnswerMessageId = null,
                          LastMessageID = null,
                          LastMessageFlags = null
                      },
                t => t.ID == sourceId);

            await this.GetRepository<Forum>().UpdateOnlyAsync(
                () => new Forum
                      {
                          LastPosted = null,
                          LastTopicID = null,
                          LastMessageID = null,
                          LastUserID = null,
                          LastUserName = null,
                          LastUserDisplayName = null
                      },
                f => f.LastTopicID == sourceId);
        }
        else
        {
            // the topic has no posts anymore
            await topics.DeleteAsync(source.ForumID, sourceId, true);
        }

        // the posts are in the other topic (and maybe forum) now
        var postCount = (await messages.CountAsync(m => m.TopicID == targetId && (m.Flags & 8) != 8)).ToType<int>();

        await topics.UpdateOnlyAsync(() => new Topic { NumPosts = postCount }, t => t.ID == targetId);

        await messages.UpdateSearchIndexOfTopicAsync(targetId);

        await this.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(target.ForumID, targetId));

        this.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(target.ForumID));

        if (source.ForumID != target.ForumID)
        {
            this.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(source.ForumID));
        }
    }

    /// <summary>
    /// The watchers of the merged topic watch the other topic (once).
    /// </summary>
    /// <param name="sourceId">The merged topic.</param>
    /// <param name="targetId">The other topic.</param>
    /// <returns>A task.</returns>
    private async Task MoveWatchesAsync(int sourceId, int targetId)
    {
        var watches = this.GetRepository<WatchTopic>();

        var watching = (await watches.GetAsync(w => w.TopicID == targetId)).Select(w => w.UserID).ToList();

        await watches.UpdateOnlyAsync(
            () => new WatchTopic { TopicID = targetId },
            w => w.TopicID == sourceId && !watching.Contains(w.UserID));

        await watches.DeleteAsync(w => w.TopicID == sourceId);
    }

    /// <summary>
    /// The reply drafts of the merged topic are reply drafts of the other topic (a member who has a draft there keeps
    /// that one).
    /// </summary>
    /// <param name="sourceId">The merged topic.</param>
    /// <param name="targetId">The other topic.</param>
    /// <returns>A task.</returns>
    private async Task MoveDraftsAsync(int sourceId, int targetId)
    {
        var drafts = this.GetRepository<Draft>();

        var writers = (await drafts.GetAsync(d => d.TopicID == targetId)).Select(d => d.UserID).ToList();

        await drafts.UpdateOnlyAsync(
            () => new Draft { TopicID = targetId },
            d => d.TopicID == sourceId && !writers.Contains(d.UserID));

        await drafts.DeleteAsync(d => d.TopicID == sourceId);
    }

    /// <summary>
    /// The tags of the merged topic are tags of the other topic (once).
    /// </summary>
    /// <param name="sourceId">The merged topic.</param>
    /// <param name="targetId">The other topic.</param>
    /// <returns>A task.</returns>
    private async Task MoveTagsAsync(int sourceId, int targetId)
    {
        var tags = this.GetRepository<TopicTag>();

        var targetTags = (await tags.GetAsync(t => t.TopicID == targetId)).Select(t => t.TagID).ToHashSet();

        foreach (var tag in (await tags.GetAsync(t => t.TopicID == sourceId)).Where(t => !targetTags.Contains(t.TagID)))
        {
            await tags.InsertAsync(new TopicTag { TagID = tag.TagID, TopicID = targetId });
        }

        await tags.DeleteAsync(t => t.TopicID == sourceId);
    }

    /// <summary>
    /// The event of the merged topic is the event of the other topic, unless it has one (upstream YAF.NET 84ebda62ac);
    /// the event that is not kept is deleted with its attendees.
    /// </summary>
    /// <param name="sourceId">The merged topic.</param>
    /// <param name="targetId">The other topic.</param>
    /// <returns>A task.</returns>
    private async Task MoveEventAsync(int sourceId, int targetId)
    {
        var events = this.GetRepository<TopicEvent>();

        var source = (await events.GetAsync(e => e.TopicID == sourceId)).FirstOrDefault();

        if (source is null)
        {
            return;
        }

        if ((await events.GetAsync(e => e.TopicID == targetId)).Count > 0)
        {
            var sourceEventId = source.ID;

            await this.GetRepository<EventAttendee>().DeleteAsync(a => a.TopicEventID == sourceEventId);
            await events.DeleteAsync(e => e.ID == sourceEventId);

            return;
        }

        await events.UpdateOnlyAsync(() => new TopicEvent { TopicID = targetId }, e => e.TopicID == sourceId);
    }
}
