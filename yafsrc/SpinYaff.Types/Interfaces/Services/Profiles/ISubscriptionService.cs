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

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// The subscriptions of a user: the watched forums and topics and the notification settings (the subscriptions
/// page).
/// </summary>
public interface ISubscriptionService
{
    /// <summary>
    /// Gets a page of the forums the actor watches.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The watched forums and the number of all watched forums.</returns>
    Task<(List<WatchForum> Forums, int Count)> GetWatchedForumsAsync(IForumActor actor, int pageIndex, int pageSize);

    /// <summary>
    /// Gets a page of the topics the actor watches.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The watched topics and the number of all watched topics.</returns>
    Task<(List<WatchTopic> Topics, int Count)> GetWatchedTopicsAsync(IForumActor actor, int pageIndex, int pageSize);

    /// <summary>
    /// Gets the push notification subscriptions of the actor's devices.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The subscriptions.</returns>
    Task<List<DeviceSubscription>> GetDeviceSubscriptionsAsync(IForumActor actor);

    /// <summary>
    /// Saves the notification settings of the actor. The daily digest keeps its value when the digest is turned
    /// off.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="setting">The notification setting.</param>
    /// <param name="dailyDigest">The daily digest.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> UpdateNotificationSettingsAsync(IForumActor actor, UserNotificationSetting setting, bool dailyDigest);

    /// <summary>
    /// Removes watched forums of the actor (other users' entries are skipped).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="watchIds">The ids of the watch entries.</param>
    /// <returns>The number of removed entries.</returns>
    Task<ServiceResult<int>> UnwatchForumsAsync(IForumActor actor, IEnumerable<int> watchIds);

    /// <summary>
    /// Removes watched topics of the actor (other users' entries are skipped).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="watchIds">The ids of the watch entries.</param>
    /// <returns>The number of removed entries.</returns>
    Task<ServiceResult<int>> UnwatchTopicsAsync(IForumActor actor, IEnumerable<int> watchIds);

    /// <summary>
    /// Saves the push subscription of a device of the actor (a new one, or the renewed endpoint and keys of the
    /// subscription of that device).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="deviceSubscription">The subscription with the device and the user agent.</param>
    /// <returns>A task.</returns>
    Task SaveDeviceSubscriptionAsync(IForumActor actor, DeviceSubscription deviceSubscription);

    /// <summary>
    /// Deletes the push subscription of a device of the actor (when there is one).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="device">The device.</param>
    /// <returns>A task.</returns>
    Task DeleteDeviceSubscriptionAsync(IForumActor actor, string device);

    /// <summary>
    /// Gets the channels of the actor for each notification type (the notification settings).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The channels per type (empty for a guest).</returns>
    Task<List<NotificationPreference>> GetPreferencesAsync(IForumActor actor);

    /// <summary>
    /// Saves the channels the actor chose for a notification type.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="typeKey">The key of the notification type.</param>
    /// <param name="channels">The channels (the mandatory channels stay on).</param>
    /// <returns><see cref="ServiceFailure.NotFound"/> for an unknown type, <see cref="ServiceFailure.AccessDenied"/>
    /// for a guest.</returns>
    Task<ServiceResult> SetPreferenceAsync(IForumActor actor, string typeKey, NotificationChannels channels);
}
