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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The data operations of <see cref="Activity"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IActivityStore
{
    /// <summary>
    /// Gets the Users notifications.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// Returns the List of Activity Notifications
    /// </returns>
    List<Tuple<Activity, User, Topic>> Notifications(int userId);

    /// <summary>
    /// Gets the User Timeline.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// Returns the User Timeline
    /// </returns>
    List<Tuple<Activity, Topic>> Timeline(int userId);

    /// <summary>
    /// The update notification.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    void UpdateNotification(int userId, int messageId);

    /// <summary>
    /// Sets all Notifications as read for the topic
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="topicId">
    /// The message id.
    /// </param>
    void UpdateAchievementNotification(int userId, int achievementId);

    void UpdateTopicNotification(int userId, int topicId);

    /// <summary>
    /// Mark all Notifications as read for the user
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    void MarkAllAsRead(int userId);

    int GetUnreadWatchTopics(int userId);

    /// <summary>
    /// Adds a notification (or an entry of the activity stream) of a notification type.
    /// </summary>
    /// <param name="userId">The user who gets the notification.</param>
    /// <param name="typeKey">The key of the notification type.</param>
    /// <param name="unread">If the notification is unread (counts for the badge).</param>
    /// <param name="fromUserId">The user who caused the notification.</param>
    /// <param name="entity">The entity the notification is about.</param>
    /// <param name="url">The link of the notification.</param>
    /// <param name="data">The payload (JSON).</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="messageId">The message.</param>
    /// <param name="achievementId">The achievement.</param>
    /// <returns>The id of the notification.</returns>
    Task<int> InsertNotificationAsync(int userId, string typeKey, bool unread, int? fromUserId = null, EntityRef entity = null, string url = null, string data = null, int? topicId = null, int? messageId = null, int? achievementId = null);

    /// <summary>
    /// Gets a page of the notifications of a user (<see cref="Notifications"/>), newest first.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="filterTypeKeys">The type keys to show; null for all.</param>
    /// <param name="pageIndex">The page (from 0).</param>
    /// <param name="pageSize">The size of the page.</param>
    /// <returns>The notifications with the user who caused them and their topic.</returns>
    Task<List<Tuple<Activity, User, Topic>>> GetInboxAsync(int userId, ICollection<string> filterTypeKeys, int pageIndex, int pageSize);

    /// <summary>
    /// Counts the unread notifications of a user by notification type.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The number of unread notifications by type key.</returns>
    Task<Dictionary<string, int>> CountUnreadByTypeAsync(int userId);

    /// <summary>
    /// Counts the unread notifications of a user by notification type.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The number of unread notifications by type key.</returns>
    Dictionary<string, int> CountUnreadByType(int userId);

    /// <summary>
    /// Marks a notification of the user as read.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="id">The id of the notification.</param>
    /// <returns>The number of notifications marked as read (0 when it is not a notification of the user).</returns>
    Task<int> MarkReadAsync(int userId, int id);

    /// <summary>
    /// Marks the notifications of the user about an entity as read (e.g. when the user opens the entity).
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="entity">The entity.</param>
    /// <returns>The number of notifications marked as read.</returns>
    Task<int> MarkReadByEntityAsync(int userId, EntityRef entity);
}
