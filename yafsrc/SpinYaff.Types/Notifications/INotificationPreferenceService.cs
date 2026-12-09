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

namespace SpinYaff.Types.Notifications;

using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

using SpinYaff.Types.Models;

/// <summary>
/// The channels each user gets each notification type through: the mandatory channels, the channels the user chose,
/// the older settings of the user (for the types of the forum), or the default of the type; without the channels the
/// board does not offer.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface INotificationPreferenceService
{
    /// <summary>
    /// Gets the channels the board does not offer (e.g. the push notifications without VAPID keys).
    /// </summary>
    NotificationChannels BoardDisabledChannels { get; }

    /// <summary>
    /// Resolves the channels of a user for a type.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="type">The type.</param>
    /// <param name="stored">The channels the user chose for the type; null when the user did not change the default.</param>
    /// <returns>The channels.</returns>
    NotificationChannels Resolve(User user, NotificationType type, NotificationChannels? stored);

    /// <summary>
    /// Gets the channels users chose for a type.
    /// </summary>
    /// <param name="userIds">The users.</param>
    /// <param name="typeKey">The type key.</param>
    /// <returns>The channels by user (only the users who changed the default).</returns>
    Task<Dictionary<int, NotificationChannels>> GetStoredChannelsAsync(IReadOnlyCollection<int> userIds, string typeKey);

    /// <summary>
    /// Gets the channels of a user for a type.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="type">The type.</param>
    /// <returns>The channels.</returns>
    Task<NotificationChannels> GetEffectiveChannelsAsync(User user, NotificationType type);

    /// <summary>
    /// Gets the channels of a user for all types.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <returns>The channels per type, in the order of the registry.</returns>
    Task<List<NotificationPreference>> GetPreferencesAsync(User user);

    /// <summary>
    /// Saves the channels a user chose for a type. Only the supported channels are stored; when they are the
    /// channels the user would get without a choice, the choice is removed (the user follows the default again).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="type">The type.</param>
    /// <param name="channels">The channels.</param>
    /// <returns>A task.</returns>
    Task SetChannelsAsync(User user, NotificationType type, NotificationChannels channels);
}
