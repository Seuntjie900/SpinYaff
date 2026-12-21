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
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

using SpinYaff.Core.Model;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Deleting, restoring and moving messages (moved from the DeleteMessage, MoveMessage and MessageHistory pages).
/// </summary>
internal partial class PostingService
{
    /// <inheritdoc />
    public async Task<bool> CanDeleteAsync(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var (message, topic, forum) = await this.LoadMessageAsync(messageId);

        if (forum is null)
        {
            return false;
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);

        return this.CanDelete(actor, message, topic, forum, rights);
    }

    /// <inheritdoc />
    public async Task<bool> CanRestoreAsync(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var (message, topic, forum) = await this.LoadMessageAsync(messageId);

        if (forum is null)
        {
            return false;
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);

        return this.CanRestore(actor, message, topic, forum, rights);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<Topic>> DeleteMessageAsync(
        IForumActor actor,
        int messageId,
        string reason,
        bool deleteLinkedReplies,
        bool eraseMessage)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var (message, topic, forum) = await this.LoadMessageAsync(messageId);

        if (forum is null)
        {
            return ServiceResult<Topic>.From(ServiceResult.NotFound());
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);

        if (!this.CanDelete(actor, message, topic, forum, rights))
        {
            return ServiceResult<Topic>.From(ServiceResult.AccessDenied());
        }

        // the options are only shown to moderators (linked posts) and admins (erase), the
        // posted values can not be trusted: users only delete their own post
        var isModerator = rights.Moderate || actor.IsAdmin;

        await this.GetRepository<Message>().DeleteAsync(
            forum.ID,
            message.TopicID,
            message,
            actor.UserId != message.UserID,
            reason.EncodeToLength(HttpUtility.HtmlEncode, 100),
            deleteLinkedReplies && isModerator,
            eraseMessage && actor.IsAdmin);

        // the moderation log (not the own post)
        await this.Get<IModerationLog>().AddAsync(actor, ModerationActionType.DeletePost, message.UserID, topic, message.ID, reason);

        // the topic is gone (or has no post left) when its only post was deleted
        return ServiceResult.Ok(await this.GetRepository<Topic>().GetByIdAsync(message.TopicID));
    }

    /// <inheritdoc />
    public async Task<ServiceResult> RestoreMessageAsync(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var (message, topic, forum) = await this.LoadMessageAsync(messageId);

        if (forum is null)
        {
            return ServiceResult.NotFound();
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);

        if (!this.CanRestore(actor, message, topic, forum, rights))
        {
            return ServiceResult.AccessDenied();
        }

        // only moderators restore the replies too, they could have been deleted by a moderator
        await this.GetRepository<Message>().RestoreAsync(
            forum.ID,
            message.TopicID,
            message,
            rights.Moderate || actor.IsAdmin);

        await this.Get<IModerationLog>().AddAsync(actor, ModerationActionType.RestorePost, message.UserID, topic, message.ID);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> RestoreHistoryAsync(IForumActor actor, int messageId, string edited)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var (message, topic, forum) = await this.LoadMessageAsync(messageId);

        if (forum is null)
        {
            return ServiceResult.AccessDenied();
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);

        // only admins and moderators of the post's forum can restore an old version
        if (!(actor.IsAdmin || rights.Moderate))
        {
            return ServiceResult.AccessDenied();
        }

        // the time is sent with milliseconds in the invariant format (see the view), the database stores it
        // more exact (ticks): the version is the one with the same formatted time (a time range in the query
        // depends on how the database compares the stored times and missed versions)
        if (edited.IsNotSet())
        {
            return ServiceResult.NotFound();
        }

        var messageToRestore = (await this.GetRepository<MessageHistory>().GetAsync(m => m.MessageID == message.ID))
            .FirstOrDefault(m => m.Edited.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) == edited);

        if (messageToRestore is null)
        {
            return ServiceResult.NotFound();
        }

        var messageUser = await this.GetRepository<User>().GetByIdAsync(message.UserID);

        await this.GetRepository<Message>().UpdateAsync(
            null,
            messageToRestore.Message,
            null,
            null,
            null,
            null,
            messageToRestore.EditReason,
            actor.UserId != message.UserID,
            actor.IsAdmin || rights.Moderate,
            topic,
            message,
            forum,
            messageUser,
            actor.UserId);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<Topic>> MoveMessageAsync(IForumActor actor, int messageId, int targetTopicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var (message, topic, forum) = await this.LoadMessageAsync(messageId);

        if (forum is null || !await this.Get<IForumAccessService>().HasRightAsync(actor, forum.ID, ForumRight.Moderate))
        {
            return ServiceResult<Topic>.From(ServiceResult.AccessDenied());
        }

        var target = targetTopicId == 0 ? null : await this.GetRepository<Topic>().GetByIdAsync(targetTopicId);

        // a message can only be moved to another topic (not deleted, not the link of a moved topic)
        if (target is null || target.ID == topic.ID || target.TopicFlags.IsDeleted || target.TopicMovedID.HasValue)
        {
            return ServiceResult<Topic>.From(ServiceResult.Fail("MOVEMESSAGE", "NO_TOPIC"));
        }

        // ... in a forum the user moderates (of this board)
        if (!await this.Get<IForumAccessService>().CanModerateAsync(actor, target.ForumID))
        {
            return ServiceResult<Topic>.From(ServiceResult.AccessDenied());
        }

        await this.GetRepository<Message>().MoveAsync(topic, message, target.ID, true);

        await this.Get<IModerationLog>().AddAsync(
            actor,
            ModerationActionType.MovePost,
            message.UserID,
            topic,
            message.ID,
            details: target.TopicName);

        return ServiceResult.Ok(target);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> SplitToNewTopicAsync(IForumActor actor, int messageId, int forumId, string subject)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var (message, topic, forum) = await this.LoadMessageAsync(messageId);

        if (forum is null || !await this.Get<IForumAccessService>().HasRightAsync(actor, forum.ID, ForumRight.Moderate))
        {
            return ServiceResult<int>.From(ServiceResult.AccessDenied());
        }

        if (subject.IsNotSet())
        {
            return ServiceResult<int>.From(ServiceResult.Fail("MOVEMESSAGE", "EMPTY_TOPIC"));
        }

        // the new topic can only be created in a forum the user moderates (of this board)
        if (!await this.Get<IForumAccessService>().CanModerateAsync(actor, forumId))
        {
            return ServiceResult<int>.From(ServiceResult.AccessDenied());
        }

        var topicId = await this.GetRepository<Topic>().CreateByMessageAsync(message.ID, forumId, subject);

        await this.GetRepository<Message>().MoveAsync(topic, message, topicId, true);

        await this.Get<IModerationLog>().AddAsync(
            actor,
            ModerationActionType.MovePost,
            message.UserID,
            topic,
            message.ID,
            details: subject);

        return ServiceResult.Ok(topicId);
    }

    /// <summary>
    /// Loads a message with its topic and forum.
    /// </summary>
    /// <param name="messageId">The message.</param>
    /// <returns>The message, topic and forum (<c>null</c> when one does not exist).</returns>
    private async Task<(Message Message, Topic Topic, Forum Forum)> LoadMessageAsync(int messageId)
    {
        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);
        var topic = message is null ? null : await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);
        var forum = topic is null ? null : await this.GetRepository<Forum>().GetByIdAsync(topic.ForumID);

        return (message, topic, forum);
    }

    /// <summary>
    /// Checks if the message is locked for the actor: locked by a moderator, or the lock period is over.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="message">The message.</param>
    /// <returns>Returns if the message is locked.</returns>
    private bool IsLocked(IForumActor actor, Message message)
    {
        // locked by a moderator
        if (message.MessageFlags.IsLocked)
        {
            return true;
        }

        if (actor.IsAdmin || this.BoardSettings.LockPosts <= 0)
        {
            return false;
        }

        // the lock period starts when the post was written, editing does not extend it
        return message.Posted.AddDays(this.BoardSettings.LockPosts) < DateTime.UtcNow;
    }

    /// <summary>
    /// Checks if the actor can delete a message (the rule of the delete button of the post).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="message">The message.</param>
    /// <param name="topic">The topic.</param>
    /// <param name="forum">The forum.</param>
    /// <param name="rights">The rights of the actor in the forum.</param>
    /// <returns>Returns if the actor can delete the message.</returns>
    private bool CanDelete(IForumActor actor, Message message, Topic topic, Forum forum, ForumRights rights)
    {
        return (!this.IsLocked(actor, message) && !forum.ForumFlags.IsLocked && !topic.TopicFlags.IsLocked
                && message.UserID == actor.UserId && (!actor.IsGuest || message.IP == actor.IpAddress)
                || rights.Moderate) && rights.Delete;
    }

    /// <summary>
    /// Checks if the actor can restore a deleted message (a message deleted by a moderator only moderators).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="message">The message.</param>
    /// <param name="topic">The topic.</param>
    /// <param name="forum">The forum.</param>
    /// <param name="rights">The rights of the actor in the forum.</param>
    /// <returns>Returns if the actor can restore the message.</returns>
    private bool CanRestore(IForumActor actor, Message message, Topic topic, Forum forum, ForumRights rights)
    {
        return message.MessageFlags.IsDeleted && this.CanDelete(actor, message, topic, forum, rights)
                                              && (!(message.IsModeratorChanged ?? false) || rights.Moderate);
    }
}
