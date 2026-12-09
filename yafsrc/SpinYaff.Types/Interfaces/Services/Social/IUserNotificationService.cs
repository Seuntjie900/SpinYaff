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

namespace SpinYaff.Types.Interfaces.Services;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

using SpinYaff.Types.Models;

/// <summary>
/// The notifications of a user (the notification page; the notification inbox of 40-x replaces it).
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IUserNotificationService
{
    /// <summary>
    /// Gets the notifications of the actor.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The notifications with the user who caused them and the topic.</returns>
    List<Tuple<Activity, User, Topic>> GetNotifications(IForumActor actor);

    /// <summary>
    /// Marks all notifications of the actor as read.
    /// </summary>
    /// <param name="actor">The actor.</param>
    void MarkAllRead(IForumActor actor);

    /// <summary>
    /// Marks the notification of a message as read.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message.</param>
    void MarkRead(IForumActor actor, int messageId);

    /// <summary>
    /// Marks the notification of an unlocked achievement as read.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="achievementId">The achievement.</param>
    void MarkAchievementRead(IForumActor actor, int achievementId);

    /// <summary>
    /// Marks a notification of the actor as read by its id (any notification type).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="notificationId">The id of the notification.</param>
    /// <returns>The number of notifications marked as read (0 when it is not an unread notification of the actor).</returns>
    Task<int> MarkNotificationReadAsync(IForumActor actor, int notificationId);

    /// <summary>
    /// Gets a page of the notifications of the actor that another user caused, and of the unlocked achievements,
    /// with the topic of each notification of another user (the notification list of the header).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="pageNumber">The page (0 based).</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The notifications with their topic (<c>null</c> for an achievement, or when the topic is gone), and
    /// the total; the total is only counted when the page has items (0 otherwise).</returns>
    Task<(List<Tuple<Activity, Topic>> Notifications, int Total)> GetNotificationPageAsync(
        IForumActor actor,
        int pageNumber,
        int pageSize);
}
