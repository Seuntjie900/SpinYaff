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
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// The web push notifications to the devices of the users.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class PushChannel(IServiceLocator serviceLocator) : INotificationChannel, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public NotificationChannels Channel => NotificationChannels.Push;

    /// <inheritdoc />
    public async Task<int> DeliverAsync(IReadOnlyList<NotificationDelivery> deliveries, CancellationToken ct)
    {
        var delivered = 0;

        foreach (var delivery in deliveries.Where(d => d.Recipient.User is not null))
        {
            var notification = delivery.Request.PushContent is not null
                                   ? delivery.Request.PushContent(delivery.Recipient)
                                   : await this.GetDefaultAsync(delivery);

            if (notification is null)
            {
                continue;
            }

            delivered += await this.Get<ISendPushNotification>().SendAsync(delivery.Recipient.User, notification);
        }

        return delivered;
    }

    /// <summary>
    /// The default notification: the e-mail subject, the text of the notification list, the link of the request.
    /// </summary>
    /// <param name="delivery">The delivery.</param>
    /// <returns>The notification.</returns>
    private async Task<PushNotification> GetDefaultAsync(NotificationDelivery delivery)
    {
        var type = delivery.Type;
        var language = delivery.Recipient.LanguageFile;
        var localization = this.Get<ILocalization>();

        var fromUser = delivery.Request.FromUserId.HasValue
                           ? this.Get<IUserDisplayName>().GetNameById(delivery.Request.FromUserId.Value)
                           : string.Empty;

        var body = type.InboxTextTag.IsSet()
                       ? string.Format(
                           localization.GetText(type.TextPage, type.InboxTextTag, language),
                           fromUser,
                           GetTitle(delivery.Data))
                       : localization.GetText(type.TextPage, type.TitleTag, language);

        var counts = await this.GetRepository<Activity>().CountUnreadByTypeAsync(delivery.Recipient.User.ID);
        var registry = this.Get<INotificationTypeRegistry>();

        return new PushNotification
                   {
                       Title = EmailChannel.GetSubject(this.ServiceLocator, delivery),
                       Body = body,
                       Image = "/assets/apple-splash-1136-640.webp",
                       UnreadCount = counts.Where(c => registry.Get(c.Key)?.CountsAsAlert == true).Sum(c => c.Value),
                       Actions = new PushNotificationAction
                                     {
                                         Url = delivery.Request.Url,
                                         Action = localization.GetText("MESSAGEHISTORY", "TOMESSAGE", language),
                                         Close = localization.GetText("POSTS", "CLOSE_TEXT", language)
                                     }
                   };
    }

    /// <summary>
    /// The <c>Title</c> (or <c>title</c>) property of the payload.
    /// </summary>
    /// <param name="data">The payload (JSON).</param>
    /// <returns>The title, empty without one.</returns>
    internal static string GetTitle(string data)
    {
        if (data.IsNotSet())
        {
            return string.Empty;
        }

        try
        {
            using var document = JsonDocument.Parse(data);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return string.Empty;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, "Title", System.StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.String)
                {
                    return property.Value.GetString();
                }
            }
        }
        catch (JsonException)
        {
            // no title
        }

        return string.Empty;
    }
}
