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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The notification list of the forum: a row in the Activity table and the live badge (SignalR).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class InAppChannel(IServiceLocator serviceLocator) : INotificationChannel, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public NotificationChannels Channel => NotificationChannels.InApp;

    /// <inheritdoc />
    public async Task<int> DeliverAsync(IReadOnlyList<NotificationDelivery> deliveries, CancellationToken ct)
    {
        var delivered = 0;

        foreach (var delivery in deliveries.Where(d => d.Recipient.User is not null))
        {
            var request = delivery.Request;
            var user = delivery.Recipient.User;

            // a type that is no alert is stored as read (e.g. the new friends)
            await this.GetRepository<Activity>().InsertNotificationAsync(
                user.ID,
                delivery.Type.Key,
                delivery.Type.CountsAsAlert,
                request.FromUserId,
                request.Entity,
                request.Url,
                delivery.Data,
                request.TopicId,
                request.MessageId,
                request.AchievementId);

            if (delivery.Type.CountsAsAlert)
            {
                // the badge (SignalR) and the unread counts of the user
                this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));
                this.Get<IDataCache>().Remove(string.Format(Constants.Cache.ActiveUserLazyData, user.ID));
            }

            delivered++;
        }

        return delivered;
    }
}
