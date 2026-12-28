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

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// The moderation log with the appeals of the members (upstream YAF.NET d143930f7e). The member gets a notification
/// of the type <see cref="NotificationTypeKeys.ModerationAction"/> (and <see cref="NotificationTypeKeys.AppealDecided"/>),
/// whose entity is the entry.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ModerationLogService(IServiceLocator serviceLocator) : IModerationLog, IHaveServiceLocator
{
    /// <summary>
    /// The entity type of the notifications.
    /// </summary>
    public const string EntityType = "ModerationAction";

    /// <summary>
    /// The longest reason, details and subject.
    /// </summary>
    private const int MaxLength = 255;

    /// <summary>
    /// The longest appeal and answer.
    /// </summary>
    private const int MaxAppealLength = 1000;

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public async Task<ModerationAction> AddAsync(
        IForumActor actor,
        ModerationActionType action,
        int? userId,
        Topic topic = null,
        int? messageId = null,
        string reason = null,
        string details = null,
        int? itemId = null)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // a moderator who deletes or moves the own post does not moderate
        if (userId == actor.UserId)
        {
            return null;
        }

        var entry = new ModerationAction
                        {
                            BoardID = actor.BoardId,
                            Action = (int)action,
                            ModeratorID = actor.UserId,
                            UserID = userId,
                            ForumID = topic?.ForumID,
                            TopicID = topic?.ID,
                            MessageID = messageId,
                            ItemID = itemId,
                            Subject = Limit(topic?.TopicName, MaxLength),
                            Reason = Limit(reason, MaxLength),
                            Details = Limit(details, MaxLength),
                            Created = DateTime.UtcNow
                        };

        entry.ID = await this.GetRepository<ModerationAction>().InsertAsync(entry);

        await this.NotifyAsync(entry, false);

        return entry;
    }

    /// <inheritdoc />
    public async Task<ModerationLogPage> GetLogAsync(
        IForumActor actor,
        bool mine,
        bool openAppeals,
        int pageIndex,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var boardId = actor.BoardId;
        var userId = actor.UserId;

        var open = (int)AppealStatus.Open;
        var none = int.MaxValue;
        var status = openAppeals ? open : none;

        List<ModerationAction> actions;

        if (mine)
        {
            actions = await this.GetRepository<ModerationAction>().GetAsync(
                          a => a.BoardID == boardId && a.UserID == userId && (status == none || a.AppealStatus == status));
        }
        else if (actor.IsAdmin)
        {
            actions = await this.GetRepository<ModerationAction>().GetAsync(
                          a => a.BoardID == boardId && (status == none || a.AppealStatus == status));
        }
        else
        {
            // the forums the actor moderates, the ones the actor can read (not the warnings and suspensions of others)
            List<int?> moderated = [.. (await this.Get<IForumAccessService>().GetForumIdsWithRightAsync(actor, ForumRight.Moderate)).Select(id => (int?)id)];
            List<int?> readable = [.. (await this.Get<IForumAccessService>().GetForumIdsWithRightAsync(actor, ForumRight.Read)).Select(id => (int?)id)];
            List<int> personal = [.. Enum.GetValues<ModerationActionType>().Where(ModerationLogHelper.IsPersonal).Select(action => (int)action)];

            actions = await this.GetRepository<ModerationAction>().GetAsync(
                          a => a.BoardID == boardId && (status == none || a.AppealStatus == status)
                                                    && (a.UserID == userId || moderated.Contains(a.ForumID)
                                                        || readable.Contains(a.ForumID) && !personal.Contains(a.Action)));
        }

        var all = actions.OrderByDescending(a => a.Created).ThenByDescending(a => a.ID).ToList();

        var page = await this.CreatePageAsync(actor, [.. all.Skip(pageIndex * pageSize).Take(pageSize)]);

        page.Total = all.Count;

        return page;
    }

    /// <inheritdoc />
    public async Task<ModerationLogPage> GetDecidableAppealsAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var boardId = actor.BoardId;

        var open = await this.GetRepository<ModerationAction>().GetAsync(
                       a => a.BoardID == boardId && a.AppealStatus == (int)AppealStatus.Open);

        var page = await this.CreatePageAsync(actor, [.. open.OrderBy(a => a.Appealed).ThenBy(a => a.ID)]);

        // the total stays the number of all open appeals: the page shows how many others decide
        page.Actions = [.. page.Actions.Where(a => page.Decidable.Contains(a.ID))];

        return page;
    }

    /// <inheritdoc />
    public bool CanAppeal(ModerationAction action, int userId)
    {
        ArgumentNullException.ThrowIfNull(action);

        var days = this.Get<BoardSettings>().AppealDays;

        return days > 0 && action.UserID == userId && action.AppealStatus == (int)AppealStatus.None
               && ModerationLogHelper.IsAppealable((ModerationActionType)action.Action) && action.Created.AddDays(days) >= DateTime.UtcNow;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> AppealAsync(IForumActor actor, int actionId, string text)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var action = await this.GetRepository<ModerationAction>().GetByIdAsync(actionId);

        if (action is null || action.BoardID != actor.BoardId || actor.IsGuest || action.UserID != actor.UserId)
        {
            return ServiceResult.AccessDenied();
        }

        if (text.IsNotSet() || text.Trim().Length == 0)
        {
            return ServiceResult.Fail("MODERATION_LOG", "APPEAL_EMPTY");
        }

        if (!this.CanAppeal(action, actor.UserId))
        {
            return ServiceResult.Fail("MODERATION_LOG", "APPEAL_CLOSED");
        }

        var appealText = Limit(text, MaxAppealLength);
        var appealed = DateTime.UtcNow;

        var updated = await this.GetRepository<ModerationAction>().UpdateOnlyAsync(
                          () => new ModerationAction
                                    {
                                        AppealStatus = (int)AppealStatus.Open, AppealText = appealText, Appealed = appealed
                                    },
                          a => a.ID == action.ID && a.AppealStatus == (int)AppealStatus.None);

        return updated > 0 ? ServiceResult.Ok() : ServiceResult.Fail("MODERATION_LOG", "APPEAL_CLOSED");
    }

    /// <inheritdoc />
    public async Task<bool> CanDecideAsync(IForumActor actor, ModerationAction action)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(action);

        if (action.BoardID != actor.BoardId || action.AppealStatus != (int)AppealStatus.Open || action.UserID == actor.UserId)
        {
            return false;
        }

        if (actor.IsAdmin)
        {
            return true;
        }

        // another moderator decides, a suspension only an administrator
        if (action.ModeratorID == actor.UserId || !action.ForumID.HasValue
                                               || (ModerationActionType)action.Action is ModerationActionType.Suspend
                                                   or ModerationActionType.Unsuspend)
        {
            return false;
        }

        return (await this.Get<IForumAccessService>().GetForumIdsWithRightAsync(actor, ForumRight.Moderate))
            .Contains(action.ForumID.Value);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DecideAsync(IForumActor actor, int actionId, bool accept, string answer)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var action = await this.GetRepository<ModerationAction>().GetByIdAsync(actionId);

        if (action is null || !await this.CanDecideAsync(actor, action))
        {
            return ServiceResult.AccessDenied();
        }

        // a rejection needs a reason
        if (!accept && (answer.IsNotSet() || answer.Trim().Length == 0))
        {
            return ServiceResult.Fail("MODERATION_LOG", "ANSWER_MISSING");
        }

        var status = accept ? AppealStatus.Accepted : AppealStatus.Rejected;
        var decided = DateTime.UtcNow;
        var answerText = Limit(answer, MaxAppealLength);
        var decidedBy = actor.UserId;

        // only once (two moderators could decide at the same time)
        var updated = await this.GetRepository<ModerationAction>().UpdateOnlyAsync(
                          () => new ModerationAction
                                    {
                                        AppealStatus = (int)status, DecidedBy = decidedBy, Decided = decided, Answer = answerText
                                    },
                          a => a.ID == action.ID && a.AppealStatus == (int)AppealStatus.Open);

        if (updated == 0)
        {
            return ServiceResult.Fail("MODERATION_LOG", "APPEAL_CLOSED");
        }

        action.AppealStatus = (int)status;
        action.DecidedBy = decidedBy;
        action.Decided = decided;
        action.Answer = answerText;

        if (accept)
        {
            await this.UndoAsync(action);
        }

        await this.NotifyAsync(action, true);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task MarkNotificationsReadAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var userId = actor.UserId;

        var updated = await this.GetRepository<Activity>().UpdateOnlyAsync(
                          () => new Activity { Notification = false },
                          a => a.UserID == userId && a.EntityType == EntityType && a.Notification);

        if (updated > 0)
        {
            this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
        }
    }

    /// <summary>
    /// Limits a text to its length (trimmed, <see langword="null"/> for an empty text).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="length">The length.</param>
    /// <returns>The text.</returns>
    private static string Limit(string text, int length)
    {
        if (text.IsNotSet() || text.Trim().Length == 0)
        {
            return null;
        }

        text = text.Trim();

        return text.Length > length ? text[..length] : text;
    }

    /// <summary>
    /// Creates a page of entries with their users and topics and the entries the actor can decide.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="actions">The entries.</param>
    /// <returns>The page.</returns>
    private async Task<ModerationLogPage> CreatePageAsync(IForumActor actor, List<ModerationAction> actions)
    {
        var page = new ModerationLogPage { Actions = actions, Total = actions.Count };

        var userIds = actions.Select(a => a.ModeratorID)
            .Concat(actions.Where(a => a.UserID.HasValue).Select(a => a.UserID.Value))
            .Concat(actions.Where(a => a.DecidedBy.HasValue).Select(a => a.DecidedBy.Value)).Distinct().ToList();

        if (userIds.Count > 0)
        {
            page.Users = (await this.GetRepository<User>().GetAsync(u => userIds.Contains(u.ID))).ToDictionary(u => u.ID);
        }

        var topicIds = actions.Where(a => a.TopicID.HasValue).Select(a => a.TopicID.Value).Distinct().ToList();

        if (topicIds.Count > 0)
        {
            page.Topics = (await this.GetRepository<Topic>().GetAsync(t => topicIds.Contains(t.ID))).ToDictionary(t => t.ID);
        }

        if (actor.IsAdmin || actor.IsModeratorInAnyForum)
        {
            foreach (var action in actions.Where(a => a.AppealStatus == (int)AppealStatus.Open))
            {
                if (await this.CanDecideAsync(actor, action))
                {
                    page.Decidable.Add(action.ID);
                }
            }
        }

        return page;
    }

    /// <summary>
    /// Notifies the member about the action or the decision of the appeal.
    /// </summary>
    /// <param name="action">The entry.</param>
    /// <param name="decided">The appeal was decided.</param>
    /// <returns>A task.</returns>
    private async Task NotifyAsync(ModerationAction action, bool decided)
    {
        if (!action.UserID.HasValue)
        {
            return;
        }

        var user = await this.GetRepository<User>().GetByIdAsync(action.UserID.Value);

        if (user is null || user.UserFlags.IsGuest)
        {
            return;
        }

        await this.Get<INotificationService>().SendAsync(
            new NotificationRequest
                {
                    TypeKey = decided ? NotificationTypeKeys.AppealDecided : NotificationTypeKeys.ModerationAction,
                    Recipients = RecipientSpec.User(user.ID),
                    Entity = new EntityRef(EntityType, action.ID.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                    TopicId = action.TopicID,
                    MessageId = action.MessageID,
                    Url = $"{this.Get<ILinkBuilder>().GetLink(ForumPages.ModerationLog, new { mine = true })}#Action{action.ID}"
                });
    }

    /// <summary>
    /// Undoes the action of an accepted appeal where that is possible.
    /// </summary>
    /// <param name="action">The entry.</param>
    /// <returns>A task.</returns>
    private async Task UndoAsync(ModerationAction action)
    {
        switch ((ModerationActionType)action.Action)
        {
            case ModerationActionType.DeletePost when action.MessageID.HasValue:
                {
                    var message = await this.GetRepository<Message>().GetByIdAsync(action.MessageID.Value);

                    if (message is null || !message.MessageFlags.IsDeleted)
                    {
                        return;
                    }

                    var topic = await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);

                    if (topic is null)
                    {
                        return;
                    }

                    // the first post deletes the topic with it
                    if (message.Position == 0 && topic.TopicFlags.IsDeleted)
                    {
                        await this.GetRepository<Topic>().RestoreAsync(topic);
                    }
                    else
                    {
                        await this.GetRepository<Message>().RestoreAsync(topic.ForumID, topic.ID, message, false);
                    }

                    return;
                }

            case ModerationActionType.DeleteTopic when action.TopicID.HasValue:
                {
                    var topic = await this.GetRepository<Topic>().GetByIdAsync(action.TopicID.Value);

                    if (topic is not null && topic.TopicFlags.IsDeleted)
                    {
                        await this.GetRepository<Topic>().RestoreAsync(topic);
                    }

                    return;
                }

            case ModerationActionType.LockTopic when action.TopicID.HasValue:
                {
                    var topic = await this.GetRepository<Topic>().GetByIdAsync(action.TopicID.Value);

                    if (topic is null || !topic.TopicFlags.IsLocked)
                    {
                        return;
                    }

                    var flags = topic.TopicFlags;

                    flags.IsLocked = false;

                    this.GetRepository<Topic>().Lock(topic.ID, flags.BitValue);

                    return;
                }

            case ModerationActionType.Warn when action.ItemID.HasValue:
                {
                    var warningId = action.ItemID.Value;
                    var warnedId = action.UserID;

                    await this.GetRepository<UserWarning>().DeleteAsync(w => w.ID == warningId && w.UserID == warnedId);

                    return;
                }

            case ModerationActionType.Suspend when action.UserID.HasValue:
                {
                    var user = await this.GetRepository<User>().GetByIdAsync(action.UserID.Value);

                    if (user?.Suspended is null)
                    {
                        return;
                    }

                    await this.GetRepository<User>().SuspendAsync(user.ID);

                    this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(user.ID));

                    return;
                }
        }
    }
}
