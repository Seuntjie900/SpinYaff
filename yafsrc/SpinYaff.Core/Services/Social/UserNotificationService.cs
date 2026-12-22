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

namespace SpinYaff.Core.Services.Social;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The notifications of a user (moved from the notification page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class UserNotificationService : IUserNotificationService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UserNotificationService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public UserNotificationService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public List<Tuple<Activity, User, Topic>> GetNotifications(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Activity>().Notifications(actor.UserId);
    }

    /// <inheritdoc />
    public void MarkAllRead(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        this.GetRepository<Activity>().MarkAllAsRead(actor.UserId);

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(actor.UserId));
    }

    /// <inheritdoc />
    public void MarkRead(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        this.GetRepository<Activity>().UpdateNotification(actor.UserId, messageId);
    }

    /// <inheritdoc />
    public void MarkAchievementRead(IForumActor actor, int achievementId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        this.GetRepository<Activity>().UpdateAchievementNotification(actor.UserId, achievementId);
    }

    /// <inheritdoc />
    public Task<int> MarkNotificationReadAsync(IForumActor actor, int notificationId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Activity>().MarkReadAsync(actor.UserId, notificationId);
    }

    /// <inheritdoc />
    public async Task<(List<Tuple<Activity, Topic>> Notifications, int Total)> GetNotificationPageAsync(
        IForumActor actor,
        int pageNumber,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var userId = actor.UserId;

        // the notifications of another user, of the unlocked achievements and of the types without activity flags
        // (the newest first, in the order of the paged list)
        var allActivities = await this.GetRepository<Activity>().GetPagedAsync(
                                a => a.UserID == userId && (a.FromUserID.HasValue || (a.Flags & 65536) == 65536 || (a.Flags == 0 && a.TypeKey != null))
                                                        && a.Notification);

        var achievements = allActivities.Exists(a => a.ActivityFlags.UnlockedAchievement)
                               ? this.Get<IAchievementService>().GetBoardAchievements(actor.BoardId).Select(a => a.ID)
                                   .ToHashSet()
                               : [];

        var topicIds = allActivities.Where(a => a.TopicID.HasValue).Select(a => a.TopicID.Value).Distinct().ToList();

        var topics = topicIds.Count > 0
                         ? (await this.GetRepository<Topic>().GetAsync(t => topicIds.Contains(t.ID))).ToDictionary(t => t.ID)
                         : [];

        // the topic name is shown: only topics the user can (still) read
        var readableForums = topicIds.Count > 0
                                 ? (await this.Get<IForumAccessService>().GetForumIdsWithRightAsync(actor, ForumRight.Read))
                                 .ToHashSet()
                                 : [];

        var registry = this.Get<INotificationTypeRegistry>();

        // the notifications that can be shown, paged after they are filtered (the notifications of deleted topics,
        // of topics in forums the user can't read anymore, of deleted achievements and of types that are not
        // registered anymore were left out after the paging: short or empty pages, and the total counted them)
        var visibleActivities = allActivities.Where(
            activity =>
                {
                    if (activity.Flags == 0 && activity.TypeKey is not null)
                    {
                        return registry.Get(activity.TypeKey) is not null;
                    }

                    if (activity.ActivityFlags.UnlockedAchievement)
                    {
                        return activity.AchievementID.HasValue && achievements.Contains(activity.AchievementID.Value);
                    }

                    return activity.TopicID.HasValue && activity.MessageID.HasValue && activity.FromUserID.HasValue
                           && topics.TryGetValue(activity.TopicID.Value, out var topic) && !topic.TopicFlags.IsDeleted
                           && readableForums.Contains(topic.ForumID);
                }).ToList();

        var notifications = visibleActivities.Skip(pageNumber * pageSize).Take(pageSize).Select(
            activity => Tuple.Create(
                activity,
                !activity.ActivityFlags.UnlockedAchievement && activity.TopicID.HasValue
                    ? topics.GetValueOrDefault(activity.TopicID.Value)
                    : null)).ToList();

        // the total only when the page has items
        var total = notifications.Count > 0 ? visibleActivities.Count : 0;

        return (notifications, total);
    }
}
