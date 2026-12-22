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

using SpinYaff.Configuration;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The moderation of the forums (moved from the moderation pages and the forum user dialog).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ModerationService : IModerationService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ModerationService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ModerationService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<(List<Category> Categories, List<ModerateForum> Forums)> GetOverviewAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // the moderators of any forum and the admins (the moderation index)
        if (!(actor.IsModeratorInAnyForum || actor.IsAdmin))
        {
            return ([], []);
        }

        this.EnsureActiveAccess(actor);

        var forums = this.GetRepository<Forum>().ModerateList(actor.UserId, actor.BoardId);

        var categories = await this.GetRepository<Category>().GetByBoardIdAsync(actor.BoardId);

        return ([.. categories.OrderBy(c => c.SortOrder)], forums);
    }

    /// <inheritdoc />
    public async Task<List<Tuple<Topic, Message, User>>> GetUnapprovedAsync(IForumActor actor, int forumId)
    {
        return await this.CanModerateAsync(actor, forumId)
                   ? await this.GetRepository<Message>().UnapprovedAsync(forumId)
                   : [];
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> ApproveMessageAsync(IForumActor actor, int forumId, int messageId)
    {
        var message = await this.GetModeratedMessageAsync(actor, forumId, messageId);

        if (message is null)
        {
            return ServiceResult<bool>.From(ServiceResult.AccessDenied());
        }

        // approved once (by another moderator, the button sent twice): the post would be counted
        // and the users notified again
        if (message.MessageFlags.IsApproved)
        {
            return ServiceResult.Ok(false);
        }

        await this.GetRepository<Message>().ApproveAsync(messageId, forumId);

        // the mentioned and quoted users are notified now (like for a post that doesn't need the approval)
        var author = await this.GetRepository<User>().GetByIdAsync(message.UserID);

        if (author is not null && !author.UserFlags.IsGuest && author.Activity)
        {
            await MentionHelper.NotifyMentionedAndQuotedUsersAsync(
                message.MessageText,
                forumId,
                message.TopicID,
                message.ID,
                message.UserID);
        }

        // send notification to watching users...
        await this.Get<ISendNotification>().ToWatchingUsersAsync(messageId);

        this.Get<IRaiseEvent>().Raise(new MessageApprovedEvent(messageId, actor.UserId));

        return ServiceResult.Ok(true);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> RejectMessageAsync(IForumActor actor, int forumId, int messageId)
    {
        var result = await this.EraseMessageAsync(actor, forumId, messageId);

        if (result.Succeeded)
        {
            this.Get<IRaiseEvent>().Raise(new MessageRejectedEvent(messageId, actor.UserId));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> ApproveMessagesAsync(IForumActor actor, int forumId, IEnumerable<int> messageIds)
    {
        var messages = await this.GetUnapprovedMessagesAsync(actor, forumId, messageIds);

        if (messages.Count == 0)
        {
            return ServiceResult<int>.From(ServiceResult.Fail("MODERATE_FORUM", "NOTHING_SELECTED"));
        }

        var approved = 0;

        foreach (var message in messages)
        {
            var result = await this.ApproveMessageAsync(actor, forumId, message.ID);

            if (result.Succeeded && result.Value)
            {
                approved++;
            }
        }

        return ServiceResult.Ok(approved);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> RejectMessagesAsync(IForumActor actor, int forumId, IEnumerable<int> messageIds)
    {
        var messages = await this.GetUnapprovedMessagesAsync(actor, forumId, messageIds);

        if (messages.Count == 0)
        {
            return ServiceResult<int>.From(ServiceResult.Fail("MODERATE_FORUM", "NOTHING_SELECTED"));
        }

        var deleted = 0;

        foreach (var message in messages)
        {
            if ((await this.RejectMessageAsync(actor, forumId, message.ID)).Succeeded)
            {
                deleted++;
            }
        }

        return ServiceResult.Ok(deleted);
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, User>> GetAuthorsAsync(IForumActor actor, int forumId, IEnumerable<int> userIds)
    {
        var ids = userIds?.Distinct().ToList() ?? [];

        if (ids.Count == 0 || !await this.CanModerateAsync(actor, forumId))
        {
            return [];
        }

        return (await this.GetRepository<User>().GetAsync(u => ids.Contains(u.ID))).ToDictionary(u => u.ID);
    }

    /// <inheritdoc />
    public async Task<List<ReportedMessage>> GetReportedAsync(IForumActor actor, int forumId)
    {
        return await this.CanModerateAsync(actor, forumId)
                   ? await this.GetRepository<MessageReported>().ListReportedAsync(forumId)
                   : [];
    }

    /// <inheritdoc />
    public async Task<Topic> GetMessageTopicAsync(IForumActor actor, int forumId, int messageId)
    {
        return await this.GetModeratedMessageAsync(actor, forumId, messageId) is null
                   ? null
                   : await this.GetRepository<Topic>().GetTopicFromMessageAsync(messageId);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> ResolveReportAsync(IForumActor actor, int forumId, int messageId)
    {
        if (await this.GetModeratedMessageAsync(actor, forumId, messageId) is null)
        {
            return ServiceResult.AccessDenied();
        }

        await this.GetRepository<Message>().ReportResolveAsync(messageId, actor.UserId);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> CopyOverReportedAsync(IForumActor actor, int forumId, int messageId)
    {
        var message = await this.GetModeratedMessageAsync(actor, forumId, messageId);

        if (message is null)
        {
            return ServiceResult.AccessDenied();
        }

        // update message text
        await this.GetRepository<MessageReported>().ReportCopyOverAsync(message);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteReportedMessageAsync(IForumActor actor, int forumId, int messageId)
    {
        var message = await this.GetModeratedMessageAsync(actor, forumId, messageId);

        var result = await this.EraseMessageAsync(actor, forumId, messageId);

        if (result.Succeeded && message is not null)
        {
            await this.Get<IModerationLog>().AddAsync(
                actor,
                ModerationActionType.DeletePost,
                message.UserID,
                await this.GetRepository<Topic>().GetByIdAsync(message.TopicID),
                message.ID);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<List<PagedTopic>> GetForumTopicsAsync(IForumActor actor, int forumId, int pageIndex, int pageSize)
    {
        if (!await this.CanModerateAsync(actor, forumId))
        {
            return [];
        }

        this.EnsureActiveAccess(actor);

        return this.GetRepository<Topic>().ListPaged(
            forumId,
            actor.UserId,
            DateTimeHelper.SqlDbMinTime(),
            pageIndex,
            pageSize,
            this.Get<BoardSettings>().UseReadTrackingByDatabase);
    }

    /// <inheritdoc />
    public Task<bool> IsTopicInForumAsync(int forumId, int topicId)
    {
        return this.GetRepository<Topic>().ExistsAsync(t => t.ID == topicId && t.ForumID == forumId);
    }

    /// <inheritdoc />
    public async Task<List<Tuple<User, UserForum, AccessMask>>> GetForumUsersAsync(
        IForumActor actor,
        int forumId,
        int? userId = null)
    {
        return await this.CanModerateAsync(actor, forumId) ? this.GetRepository<UserForum>().List(userId, forumId) : [];
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SetUserForumAccessAsync(IForumActor actor, int forumId, int userId, int accessMaskId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.IsAdmin)
        {
            return ServiceResult.AccessDenied();
        }

        // the ids are sent by the client, user, forum and access mask must belong to the board
        var boardId = actor.BoardId;
        var forum = await this.GetRepository<Forum>().GetByIdAsync(forumId);

        if (forum is null
            || !await this.GetRepository<Category>().ExistsAsync(c => c.ID == forum.CategoryID && c.BoardID == boardId)
            || !await this.GetRepository<User>().ExistsAsync(u => u.ID == userId && u.BoardID == boardId)
            || !await this.GetRepository<AccessMask>().ExistsAsync(a => a.ID == accessMaskId && a.BoardID == boardId))
        {
            return ServiceResult.NotFound();
        }

        // save permission
        this.GetRepository<UserForum>().Save(userId, forumId, accessMaskId);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public Task<ServiceResult> RemoveUserForumAccessAsync(IForumActor actor, int forumId, int userId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.IsAdmin)
        {
            return Task.FromResult(ServiceResult.AccessDenied());
        }

        this.GetRepository<UserForum>().Delete(userId, forumId);

        return Task.FromResult(ServiceResult.Ok());
    }

    /// <summary>
    /// The lists read the ActiveAccess rows, they are created by the page load of the user (here for any user;
    /// nothing is done when the rows exist, e.g. for the current user).
    /// </summary>
    private void EnsureActiveAccess(IForumActor actor)
    {
        this.GetRepository<ActiveAccess>().InsertPageAccess(actor.BoardId, actor.UserId, actor.IsGuest);
    }

    /// <summary>
    /// The moderators of the forum and the admins (the check of the moderation pages).
    /// </summary>
    private async Task<bool> CanModerateAsync(IForumActor actor, int forumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return actor.IsAdmin || await this.Get<IForumAccessService>().CanModerateAsync(actor, forumId);
    }

    /// <summary>
    /// Gets a message of the moderated forum (the ids are sent by the client).
    /// </summary>
    private async Task<Message> GetModeratedMessageAsync(IForumActor actor, int forumId, int messageId)
    {
        if (!await this.CanModerateAsync(actor, forumId))
        {
            return null;
        }

        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);

        if (message is null)
        {
            return null;
        }

        var topic = await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);

        return topic?.ForumID == forumId ? message : null;
    }

    /// <summary>
    /// Gets the selected posts of a forum that wait for the approval (at most 500, unknown ones left out).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum.</param>
    /// <param name="messageIds">The selected posts.</param>
    /// <returns>The posts.</returns>
    private async Task<List<Message>> GetUnapprovedMessagesAsync(IForumActor actor, int forumId, IEnumerable<int> messageIds)
    {
        var list = new List<Message>();

        foreach (var id in (messageIds ?? []).Distinct().Take(500))
        {
            if (await this.GetModeratedMessageAsync(actor, forumId, id) is { MessageFlags.IsApproved: false } message)
            {
                list.Add(message);
            }
        }

        return list;
    }

    private async Task<ServiceResult> EraseMessageAsync(IForumActor actor, int forumId, int messageId)
    {
        var message = await this.GetModeratedMessageAsync(actor, forumId, messageId);

        if (message is null)
        {
            return ServiceResult.AccessDenied();
        }

        await this.GetRepository<Message>().DeleteAsync(forumId, message.TopicID, message, true, string.Empty, true, true);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<List<MessageReporter>> GetReportersAsync(int messageId)
    {
        var reporters = await this.GetRepository<User>().MessageReportersAsync(messageId);

        return reporters.ConvertAll(
            r => new MessageReporter(r.Item2, r.Item1.ReportedNumber, r.Item1.ReportText, r.Item1.Reported));
    }

    /// <inheritdoc />
    public async Task<IList<AccessMask>> GetAssignableAccessMasksAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var masks = await this.GetRepository<AccessMask>().GetByBoardIdAsync(actor.BoardId);

        // only an admin can give the moderation access masks
        return actor.IsAdmin ? masks : [.. masks.Where(a => !a.AccessFlags.ModeratorAccess)];
    }
}
