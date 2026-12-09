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

namespace SpinYaff.Core.Notifications;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// The channels each user gets each notification type through.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class NotificationPreferenceService(IServiceLocator serviceLocator) : INotificationPreferenceService, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public NotificationChannels BoardDisabledChannels =>

        // the push notifications are only sent with the VAPID keys (as before)
        this.Get<VapidConfiguration>().IsPwaEnabled() ? NotificationChannels.None : NotificationChannels.Push;

    /// <inheritdoc />
    public NotificationChannels Resolve(User user, NotificationType type, NotificationChannels? stored)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(type);

        var channels = stored.HasValue ? stored.Value & type.Supported : GetDefaultChannels(user, type);

        return (channels | type.Mandatory) & ~(this.BoardDisabledChannels & ~type.Mandatory);
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, NotificationChannels>> GetStoredChannelsAsync(
        IReadOnlyCollection<int> userIds,
        string typeKey)
    {
        ArgumentNullException.ThrowIfNull(userIds);

        if (userIds.Count == 0)
        {
            return [];
        }

        var ids = userIds is List<int> list ? list : [.. userIds];

        var rows = await this.GetRepository<UserNotificationPreference>()
                       .GetAsync(p => p.TypeKey == typeKey && ids.Contains(p.UserID));

        return rows.ToDictionary(p => p.UserID, p => (NotificationChannels)p.Channels);
    }

    /// <inheritdoc />
    public async Task<NotificationChannels> GetEffectiveChannelsAsync(User user, NotificationType type)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(type);

        var stored = await this.GetStoredChannelsAsync([user.ID], type.Key);

        return this.Resolve(user, type, stored.TryGetValue(user.ID, out var channels) ? channels : null);
    }

    /// <inheritdoc />
    public async Task<List<NotificationPreference>> GetPreferencesAsync(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var rows = await this.GetRepository<UserNotificationPreference>().GetAsync(p => p.UserID == user.ID);
        var stored = new Dictionary<string, NotificationChannels>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            stored[row.TypeKey] = (NotificationChannels)row.Channels;
        }

        return
        [
            .. this.Get<INotificationTypeRegistry>().All.Select(
                type =>
                {
                    NotificationChannels? channels = stored.TryGetValue(type.Key, out var value) ? value : null;

                    return new NotificationPreference(
                        type,
                        this.Resolve(user, type, channels),
                        channels,
                        type.Supported & ~type.Mandatory & ~this.BoardDisabledChannels);
                })
        ];
    }

    /// <inheritdoc />
    public async Task SetChannelsAsync(User user, NotificationType type, NotificationChannels channels)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(type);

        var repository = this.GetRepository<UserNotificationPreference>();

        await repository.DeleteAsync(p => p.UserID == user.ID && p.TypeKey == type.Key);

        // only the channels of the type (the mandatory channels are always on, the channels the board does not
        // offer stay stored for the time the board offers them)
        channels &= type.Supported;

        // the default again: no row, so the user follows a later change of the default (or of the older settings)
        if (channels == GetDefaultChannels(user, type))
        {
            return;
        }

        await repository.InsertAsync(
            new UserNotificationPreference { UserID = user.ID, TypeKey = type.Key, Channels = (int)channels });
    }

    /// <summary>
    /// The channels of a user who did not choose: for the types of the forum the older settings of the user (so
    /// nothing changes for them), otherwise the default of the type.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="type">The type.</param>
    /// <returns>The channels.</returns>
    private static NotificationChannels GetDefaultChannels(User user, NotificationType type)
    {
        var channels = type.DefaultEnabled;

        switch (type.Key)
        {
            case NotificationTypeKeys.WatchForumReply:
            case NotificationTypeKeys.WatchTopicReply:
                // the activity stream of the user, and the mails of the watched topics
                channels = Set(channels, NotificationChannels.InApp, user.Activity);
                channels = Set(
                    channels,
                    NotificationChannels.Email,
                    user.NotificationSetting != UserNotificationSetting.NoNotification);
                break;
            case NotificationTypeKeys.BecameFriends:
                channels = Set(channels, NotificationChannels.InApp, user.Activity);
                break;
        }

        return channels & type.Supported;
    }

    /// <summary>
    /// Switches a channel.
    /// </summary>
    private static NotificationChannels Set(NotificationChannels channels, NotificationChannels channel, bool on)
    {
        return on ? channels | channel : channels & ~channel;
    }
}
