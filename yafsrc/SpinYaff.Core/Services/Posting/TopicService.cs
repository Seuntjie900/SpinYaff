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

namespace SpinYaff.Core.Services.Posting;

using System;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// Moderating and watching topics (moved from the Posts and Moderate/Forums pages and <c>PostsModalController</c>).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class TopicService : ITopicService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TopicService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public TopicService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> SetLockedAsync(IForumActor actor, int topicId, bool locked)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var (topic, failure) = await this.GetModeratedTopicAsync(actor, topicId);

        if (failure is not null)
        {
            return ServiceResult<bool>.From(failure);
        }

        var flags = topic.TopicFlags;

        if (flags.IsLocked == locked)
        {
            return ServiceResult.Ok(false);
        }

        flags.IsLocked = locked;

        this.GetRepository<Topic>().Lock(topic.ID, flags.BitValue);

        await this.Get<IModerationLog>().AddAsync(
            actor,
            locked ? ModerationActionType.LockTopic : ModerationActionType.UnlockTopic,
            topic.UserID,
            topic);

        return ServiceResult.Ok(true);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteTopicAsync(IForumActor actor, int topicId, bool eraseTopic)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var (topic, failure) = await this.GetModeratedTopicAsync(actor, topicId);

        if (failure is not null)
        {
            return failure;
        }

        await this.GetRepository<Topic>().DeleteAsync(topic.ForumID, topic.ID, eraseTopic);

        await this.Get<IModerationLog>().AddAsync(actor, ModerationActionType.DeleteTopic, topic.UserID, topic);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> MoveTopicAsync(
        IForumActor actor,
        int topicId,
        int forumId,
        bool leavePointer,
        int linkDays)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // the target is checked first (like the move dialog did)
        var current = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (current is not null && forumId == current.ForumID)
        {
            return ServiceResult.Fail(new ServiceError("MODERATE", "MOVE_TO_DIFFERENT", []), MessageTypes.danger);
        }

        var (topic, failure) = await this.GetModeratedTopicAsync(actor, topicId);

        if (failure is not null)
        {
            return failure;
        }

        // the topic can only be moved to a forum the user moderates (of this board)
        if (!await this.Get<IForumAccessService>().CanModerateAsync(actor, forumId))
        {
            return ServiceResult.AccessDenied();
        }

        await this.GetRepository<Topic>().MoveAsync(topic, topic.ForumID, forumId, leavePointer, linkDays);

        var newForum = await this.GetRepository<Forum>().GetByIdAsync(forumId);

        await this.Get<IModerationLog>().AddAsync(
            actor,
            ModerationActionType.MoveTopic,
            topic.UserID,
            topic,
            details: newForum?.Name);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<bool> CanConfirmVersionAsync(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);
        var forum = topic is null ? null : await this.GetRepository<Forum>().GetByIdAsync(topic.ForumID);

        if (actor.IsGuest || forum is null || !ProductVersions.IsOutdated(topic.Version, forum.Versions)
            || !await this.Get<IForumAccessService>().HasRightAsync(actor, forum.ID, ForumRight.Read))
        {
            return false;
        }

        if (await this.Get<IForumAccessService>().CanModerateAsync(actor, forum.ID))
        {
            return true;
        }

        if (topic.TopicFlags.IsLocked)
        {
            return false;
        }

        return topic.UserID == actor.UserId
               || topic.AnswerMessageId.HasValue
               && (await this.GetRepository<Message>().GetByIdAsync(topic.AnswerMessageId.Value))?.UserID == actor.UserId;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> ConfirmVersionAsync(IForumActor actor, int topicId)
    {
        if (!await this.CanConfirmVersionAsync(actor, topicId))
        {
            return ServiceResult<string>.From(ServiceResult.AccessDenied());
        }

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);
        var current = ProductVersions.Current((await this.GetRepository<Forum>().GetByIdAsync(topic.ForumID)).Versions);

        await this.GetRepository<Topic>().UpdateOnlyAsync(() => new Topic { Version = current }, t => t.ID == topicId);

        return ServiceResult.Ok(current);
    }

    /// <inheritdoc />
    public async Task<bool> IsWatchingAsync(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return false;
        }

        return (await this.GetRepository<WatchTopic>().CheckAsync(actor.UserId, topicId)).HasValue;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SetWatchAsync(IForumActor actor, int topicId, bool watch)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!watch)
        {
            await this.GetRepository<WatchTopic>().DeleteAsync(w => w.TopicID == topicId && w.UserID == actor.UserId);

            return ServiceResult.Ok();
        }

        // guests can't watch topics (the button is not shown to them)
        if (actor.IsGuest)
        {
            return ServiceResult.AccessDenied();
        }

        // a topic is watched once (the page can be outdated, e.g. a second tab)
        if (!await this.IsWatchingAsync(actor, topicId))
        {
            await this.GetRepository<WatchTopic>().AddAsync(actor.UserId, topicId);
        }

        return ServiceResult.Ok();
    }

    /// <summary>
    /// Loads a topic the actor moderates (or the actor is a board admin).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The topic, or the failure.</returns>
    private async Task<(Topic Topic, ServiceResult Failure)> GetModeratedTopicAsync(IForumActor actor, int topicId)
    {
        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null)
        {
            return (null, ServiceResult.NotFound());
        }

        // board admins too (the moderation page of a forum is open for them)
        return actor.IsAdmin || await this.Get<IForumAccessService>().HasRightAsync(actor, topic.ForumID, ForumRight.Moderate)
                   ? (topic, null)
                   : (null, ServiceResult.AccessDenied());
    }

    /// <inheritdoc />
    public async Task<bool> ToggleAnswerAsync(IForumActor actor, PagedMessage source)
    {
        // the flags of the page data can be outdated (e.g. the post was deleted by a moderator in the meantime),
        // writing them back would undo such changes
        var current = await this.GetRepository<Message>().GetByIdAsync(source.MessageID);

        if (current is null || current.MessageFlags.IsDeleted || actor.IsGuest
            || !actor.UserId.Equals(source.TopicOwnerID)
            || source.UserID.Equals(actor.UserId))
        {
            return false;
        }

        var messageFlags = new MessageFlags(current.Flags);

        if (messageFlags.IsAnswer)
        {
            // Remove Current Message
            messageFlags.IsAnswer = false;

            await this.GetRepository<Message>().UpdateFlagsAsync(source.MessageID, messageFlags.BitValue);

            await this.GetRepository<Topic>().RemoveAnswerMessageAsync(source.TopicID);
        }
        else
        {
            // Check for duplicates
            var answerMessageId = this.GetRepository<Topic>().GetAnswerMessage(source.TopicID);

            // the previous answer can be erased (then the topic got no new answer)
            var message = answerMessageId is null
                              ? null
                              : await this.GetRepository<Message>().GetByIdAsync(answerMessageId.Value);

            if (message != null)
            {
                var oldMessageFlags = new MessageFlags(message.Flags) { IsAnswer = false };

                await this.GetRepository<Message>().UpdateFlagsAsync(message.ID, oldMessageFlags.BitValue);
            }

            messageFlags.IsAnswer = true;

            await this.GetRepository<Topic>().SetAnswerMessageAsync(source.TopicID, source.MessageID);

            await this.GetRepository<Message>().UpdateFlagsAsync(source.MessageID, messageFlags.BitValue);
        }

        // the accepted answers make the experts of the forums (upstream YAF.NET d5bdb7e518)
        this.Get<IForumExpertsService>().Reset();

        return true;
    }
}
