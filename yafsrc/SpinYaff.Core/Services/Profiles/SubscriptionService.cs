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

namespace SpinYaff.Core.Services.Profiles;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Configuration;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Notifications;

/// <summary>
/// The subscriptions of a user (moved from the subscriptions page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class SubscriptionService : ISubscriptionService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SubscriptionService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public SubscriptionService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<(List<WatchForum> Forums, int Count)> GetWatchedForumsAsync(
        IForumActor actor,
        int pageIndex,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var list = await this.GetRepository<WatchForum>().ListAsync(actor.UserId, pageIndex, pageSize);
        var count = (int)await this.GetRepository<WatchForum>().CountAsync(w => w.UserID == actor.UserId);

        return (list, count);
    }

    /// <inheritdoc />
    public async Task<(List<WatchTopic> Topics, int Count)> GetWatchedTopicsAsync(
        IForumActor actor,
        int pageIndex,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var list = await this.GetRepository<WatchTopic>().ListAsync(actor.UserId, pageIndex, pageSize);
        var count = (int)await this.GetRepository<WatchTopic>().CountAsync(w => w.UserID == actor.UserId);

        return (list, count);
    }

    /// <inheritdoc />
    public Task<List<DeviceSubscription>> GetDeviceSubscriptionsAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<DeviceSubscription>().GetSubscriptionsByUserAsync(actor.UserId);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UpdateNotificationSettingsAsync(
        IForumActor actor,
        UserNotificationSetting setting,
        bool dailyDigest)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return ServiceResult.AccessDenied();
        }

        var autoWatchTopicsEnabled = setting == UserNotificationSetting.TopicsIPostToOrSubscribeTo;

        // the digest option is not shown (and not sent) when the digest is turned off, the user keeps the value
        if (!this.Get<BoardSettings>().AllowDigestEmail)
        {
            dailyDigest = actor.User.DailyDigest;
        }

        await this.GetRepository<User>().SaveNotificationAsync(
            actor.UserId,
            autoWatchTopicsEnabled,
            setting.ToInt(),
            dailyDigest);

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(actor.UserId));

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> UnwatchForumsAsync(IForumActor actor, IEnumerable<int> watchIds)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(watchIds);

        var ids = watchIds.ToList();

        // only own subscriptions (the ids are sent by the client)
        var deleted = await this.GetRepository<WatchForum>().DeleteAsync(w => ids.Contains(w.ID) && w.UserID == actor.UserId);

        return ServiceResult.Ok(deleted);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> UnwatchTopicsAsync(IForumActor actor, IEnumerable<int> watchIds)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(watchIds);

        var ids = watchIds.ToList();

        // only own subscriptions (the ids are sent by the client)
        var deleted = await this.GetRepository<WatchTopic>().DeleteAsync(w => ids.Contains(w.ID) && w.UserID == actor.UserId);

        return ServiceResult.Ok(deleted);
    }

    /// <inheritdoc />
    public Task SaveDeviceSubscriptionAsync(IForumActor actor, DeviceSubscription deviceSubscription)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<DeviceSubscription>().AddSubscriptionAsync(
            deviceSubscription,
            actor.UserId,
            actor.BoardId);
    }

    /// <inheritdoc />
    public Task DeleteDeviceSubscriptionAsync(IForumActor actor, string device)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<DeviceSubscription>().DeleteSubscriptionAsync(device, actor.UserId, actor.BoardId);
    }

    /// <inheritdoc />
    public Task<List<NotificationPreference>> GetPreferencesAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return actor.IsGuest || actor.User is null
                   ? Task.FromResult(new List<NotificationPreference>())
                   : this.Get<INotificationPreferenceService>().GetPreferencesAsync(actor.User);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SetPreferenceAsync(IForumActor actor, string typeKey, NotificationChannels channels)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest || actor.User is null)
        {
            return ServiceResult.AccessDenied();
        }

        var type = this.Get<INotificationTypeRegistry>().Get(typeKey);

        if (type is null)
        {
            return ServiceResult.NotFound();
        }

        await this.Get<INotificationPreferenceService>().SetChannelsAsync(actor.User, type, channels);

        return ServiceResult.Ok();
    }
}
