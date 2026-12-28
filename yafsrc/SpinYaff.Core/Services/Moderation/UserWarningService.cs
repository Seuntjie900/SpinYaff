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

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The warnings of members (upstream YAF.NET 3c56264a94).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class UserWarningService : IUserWarningService, IHaveServiceLocator
{
    /// <summary>
    /// The source of the log entries.
    /// </summary>
    private const string LogSource = "YAF.Pages.WarnUser";

    /// <summary>
    /// Initializes a new instance of the <see cref="UserWarningService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public UserWarningService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; }

    /// <summary>
    /// Checks if a warning makes the active points reach the limit (only the warning that reaches it suspends).
    /// </summary>
    /// <param name="before">The active points before the warning.</param>
    /// <param name="after">The active points after the warning.</param>
    /// <param name="limit">The limit of the board (0: warnings never suspend).</param>
    /// <returns><c>true</c> if the member is suspended.</returns>
    public static bool ReachesSuspension(int before, int after, int limit)
    {
        return limit > 0 && before < limit && after >= limit;
    }

    /// <inheritdoc />
    public async Task<User> GetWarnableAuthorAsync(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return (await this.GetWarnablePostAsync(actor, messageId))?.Author;
    }

    /// <inheritdoc />
    public async Task<(List<(UserWarning Warning, User Moderator)> Warnings, int ActivePoints)> GetWarningsAsync(
        IForumActor actor,
        int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var author = await this.GetWarnableAuthorAsync(actor, messageId);

        if (author is null)
        {
            return ([], 0);
        }

        var authorId = author.ID;

        var warnings = (await this.GetRepository<UserWarning>().GetAsync(w => w.UserID == authorId))
            .OrderByDescending(w => w.Created).ThenByDescending(w => w.ID).ToList();

        var moderatorIds = warnings.Select(w => w.WarnedBy).Distinct().ToList();

        var moderators = (await this.GetRepository<User>().GetAsync(u => moderatorIds.Contains(u.ID))).ToDictionary(u => u.ID);

        return ([.. warnings.Select(w => (w, moderators.GetValueOrDefault(w.WarnedBy)))], ActivePoints(warnings));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<(int ActivePoints, DateTime? SuspendedUntil)>> WarnAsync(
        IForumActor actor,
        int messageId,
        string reason,
        int points,
        int expireDays,
        bool sendMessage)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var post = await this.GetWarnablePostAsync(actor, messageId);

        if (post is null)
        {
            return ServiceResult<(int, DateTime?)>.From(ServiceResult.AccessDenied());
        }

        reason = reason?.Trim();

        if (reason.IsNotSet())
        {
            return ServiceResult<(int, DateTime?)>.From(ServiceResult.Fail("WARNUSER", "NO_REASON"));
        }

        if (reason.Length > 255)
        {
            reason = reason[..255];
        }

        points = Math.Clamp(points, 0, 1000);
        expireDays = Math.Clamp(expireDays, 0, 3650);

        var (message, topic, author) = post.Value;
        var authorId = author.ID;

        var warnings = this.GetRepository<UserWarning>();

        var before = ActivePoints(await warnings.GetAsync(w => w.UserID == authorId));

        var now = DateTime.UtcNow;

        var warningId = await warnings.InsertAsync(
            new UserWarning
                {
                    UserID = authorId,
                    MessageID = message.ID,
                    WarnedBy = actor.UserId,
                    Reason = reason,
                    Points = points,
                    Created = now,
                    Expires = expireDays > 0 ? now.AddDays(expireDays) : null
                });

        var after = ActivePoints(await warnings.GetAsync(w => w.UserID == authorId));

        await this.Get<IModerationLog>().AddAsync(
            actor,
            ModerationActionType.Warn,
            authorId,
            topic,
            message.ID,
            reason,
            points.ToString(System.Globalization.CultureInfo.InvariantCulture),
            warningId);

        this.Get<ILogger<UserWarningService>>().Log(
            actor.UserId,
            LogSource,
            $"User {author.DisplayOrUserName()} was warned by {actor.DisplayName} ({points} points, {after} active points) for the post {message.ID}: {reason}",
            EventLogTypes.Information);

        if (sendMessage)
        {
            await this.SendMessageAsync(actor, message, topic, author, reason, points, expireDays, after);
        }

        DateTime? until = null;

        var settings = this.Get<BoardSettings>();

        if (ReachesSuspension(before, after, settings.WarningSuspendPoints))
        {
            until = await this.SuspendAsync(actor, author, after, settings);
        }

        return ServiceResult.Ok((after, until));
    }

    /// <inheritdoc />
    public async Task<ServiceResult> RemoveAsync(IForumActor actor, int messageId, int warningId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var author = await this.GetWarnableAuthorAsync(actor, messageId);

        if (author is null)
        {
            return ServiceResult.AccessDenied();
        }

        var authorId = author.ID;

        var removed = await this.GetRepository<UserWarning>().DeleteAsync(w => w.ID == warningId && w.UserID == authorId);

        if (removed == 0)
        {
            return ServiceResult.NotFound();
        }

        this.Get<ILogger<UserWarningService>>().Log(
            actor.UserId,
            LogSource,
            $"A warning of the user {author.DisplayOrUserName()} was removed by {actor.DisplayName}.",
            EventLogTypes.Information);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, List<UserWarning>>> GetTopicWarningsAsync(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return [];
        }

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null)
        {
            return [];
        }

        var moderator = await this.Get<IForumAccessService>().CanModerateAsync(actor, topic.ForumID);

        var userId = actor.UserId;

        var messageIds = (await this.GetRepository<Message>().GetAsync(m => m.TopicID == topicId && (moderator || m.UserID == userId)))
            .Select(m => m.ID).ToList();

        if (messageIds.Count == 0)
        {
            return [];
        }

        var warnings = await this.GetRepository<UserWarning>().GetAsync(
                           w => w.MessageID != null && messageIds.Contains(w.MessageID.Value) && (moderator || w.UserID == userId));

        return warnings.GroupBy(w => w.MessageID!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(w => w.Created).ThenBy(w => w.ID).ToList());
    }

    /// <summary>
    /// The points of the warnings that did not expire.
    /// </summary>
    /// <param name="warnings">The warnings of a member.</param>
    /// <returns>The active points.</returns>
    private static int ActivePoints(IEnumerable<UserWarning> warnings)
    {
        var now = DateTime.UtcNow;

        return warnings.Where(w => w.Expires is null || w.Expires > now).Sum(w => w.Points);
    }

    /// <summary>
    /// Gets a post, its topic and its author if the actor may warn the author.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="messageId">The post.</param>
    /// <returns>The post, topic and author; <c>null</c> when the actor may not warn the author.</returns>
    private async Task<(Message Message, Topic Topic, User Author)?> GetWarnablePostAsync(IForumActor actor, int messageId)
    {
        if (actor.IsGuest)
        {
            return null;
        }

        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);

        var topic = message is null ? null : await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);

        if (topic is null || !await this.Get<IForumAccessService>().CanModerateAsync(actor, topic.ForumID))
        {
            return null;
        }

        var author = await this.GetRepository<User>().GetByIdAsync(message.UserID);

        if (author is null || author.ID == actor.UserId || author.UserFlags.IsGuest || author.UserFlags.IsHostAdmin)
        {
            return null;
        }

        var authorId = author.ID;

        var access = await this.GetRepository<VAccess>().GetUserAccessAsync(authorId);

        // admins are never warned, moderators only by admins
        if (access.Exists(v => v.IsAdmin > 0)
            || !actor.IsAdmin && access.Exists(v => v.IsForumModerator > 0 || v.ModeratorAccess > 0))
        {
            return null;
        }

        return (message, topic, author);
    }

    /// <summary>
    /// Tells the author about the warning in a private message (in the language of the moderator).
    /// </summary>
    /// <returns>A task.</returns>
    private Task SendMessageAsync(
        IForumActor actor,
        Message message,
        Topic topic,
        User author,
        string reason,
        int points,
        int expireDays,
        int activePoints)
    {
        var localization = this.Get<ILocalization>();

        var link = this.Get<ILinkBuilder>().GetAbsoluteLink(ForumPages.Post, new { m = message.ID, name = topic.TopicName });

        var expires = expireDays > 0
                          ? string.Format(localization.GetText("WARNUSER", "MESSAGE_EXPIRES"), expireDays)
                          : localization.GetText("WARNUSER", "MESSAGE_NEVER_EXPIRES");

        var body = string.Format(
            localization.GetText("WARNUSER", "MESSAGE_TEXT"),
            $"[url={link}]{topic.TopicName}[/url]",
            reason,
            points,
            expires,
            activePoints);

        return this.GetRepository<PrivateMessage>().InsertAsync(
            new PrivateMessage
                {
                    Body = body,
                    Created = DateTime.UtcNow,
                    Flags = new PrivateMessageFlags().BitValue,
                    FromUserId = actor.UserId,
                    ToUserId = author.ID
                });
    }

    /// <summary>
    /// Suspends the author whose warnings reached the limit of the board.
    /// </summary>
    /// <returns>The end of the suspension (UTC).</returns>
    private async Task<DateTime> SuspendAsync(IForumActor actor, User author, int activePoints, BoardSettings settings)
    {
        var until = DateTime.UtcNow.AddDays(Math.Clamp(settings.WarningSuspendDays, 1, 3650));

        // a longer suspension (e.g. by an admin) stays as it is
        if (author.Suspended > until)
        {
            return author.Suspended.Value;
        }

        var reason = string.Format(this.Get<ILocalization>().GetText("WARNUSER", "SUSPEND_REASON"), activePoints);

        await this.GetRepository<User>().SuspendAsync(author.ID, until, reason, actor.UserId);

        await this.Get<IModerationLog>().AddAsync(
            actor,
            ModerationActionType.Suspend,
            author.ID,
            reason: reason,
            details: until.ToString("o", System.Globalization.CultureInfo.InvariantCulture));

        if (settings.LogUserSuspendedUnsuspended)
        {
            this.Get<ILogger<UserWarningService>>().Log(
                actor.UserId,
                LogSource,
                $"User {author.DisplayOrUserName()} was suspended until {until} (UTC): {reason}",
                EventLogTypes.UserSuspended);
        }

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(author.ID));

        await this.Get<ISendNotification>().SendUserSuspensionNotificationAsync(
            this.Get<IDateTimeService>().GetUserDateTime(until, author.TimeZoneInfo),
            reason,
            author);

        return until;
    }
}
