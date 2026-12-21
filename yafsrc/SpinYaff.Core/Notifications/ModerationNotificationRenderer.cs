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

using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Services.Moderation;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// Renders the notifications of the moderation log: what a moderator did (with the topic) and the decision of an
/// appeal, linked to the entry of the log. A notification of a deleted entry is not shown.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
public class ModerationNotificationRenderer(IServiceLocator serviceLocator) : INotificationRenderer, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public async Task<RenderedNotification> RenderAsync(
        Activity notification,
        NotificationType type,
        NotificationView view,
        CancellationToken ct)
    {
        if (notification?.EntityType != ModerationLogService.EntityType
            || !int.TryParse(notification.EntityKey, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            return null;
        }

        var action = await this.GetRepository<ModerationAction>().GetByIdAsync(id);

        if (action is null)
        {
            return null;
        }

        var topic = action.TopicID.HasValue ? await this.GetRepository<Topic>().GetByIdAsync(action.TopicID.Value) : null;

        var decided = type?.Key == NotificationTypeKeys.AppealDecided;
        var description = ModerationLogHelper.Describe(BoardContext.Current, action, topic, false);
        var url = notification.Url;

        var text = view == NotificationView.List && url.IsSet()
                       ? $"<a href=\"{System.Net.WebUtility.HtmlEncode(url)}\">{description}</a>"
                       : description;

        var html = string.Format(
            this.Get<ILocalization>().GetText("NOTIFICATION", ModerationLogHelper.NotificationTag(decided, action)),
            text);

        return new RenderedNotification(
            decided ? "scale-balanced" : ModerationLogHelper.Icon((ModerationActionType)action.Action),
            html,
            url);
    }
}
