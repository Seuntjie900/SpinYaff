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


namespace Sample.HelloExtension;

using SpinYaff.Types.Notifications;

/// <summary>
/// The notification of the extension: a member waves at the admins (the notification list of the forum, and push
/// notifications for the admins who switch them on). Registered with
/// <see cref="SpinYaff.Types.Interfaces.IForumExtensionBuilder.AddNotificationTypes(NotificationType[])"/>; the admins can
/// change the channels in their notification settings.
/// </summary>
public static class HelloNotifications
{
    /// <summary>
    /// The key of the type: prefixed with the extension.
    /// </summary>
    public const string WavedKey = "Hello.Waved";

    /// <summary>
    /// The entity of the notifications: opening the public page (it shows the greeting) marks them as read.
    /// </summary>
    public static readonly EntityRef PublicPage = new("Hello.Page", "Public");

    /// <summary>
    /// Gets the type: the text of the notification list is <c>HELLO/NOTIFY_WAVED_MSG</c> with the member (<c>{0}</c>)
    /// and the <see cref="WavePayload.Title"/> linked to the public page (<c>{1}</c>).
    /// </summary>
    public static NotificationType Waved =>
        new()
            {
                Key = WavedKey,
                Category = "Hello",
                Supported = NotificationChannels.InApp | NotificationChannels.Push,
                DefaultEnabled = NotificationChannels.InApp,
                TextPage = "HELLO",
                TitleTag = "NOTIFY_WAVED",
                InboxTextTag = "NOTIFY_WAVED_MSG",
                Icon = "hand-sparkles",
                PayloadType = typeof(WavePayload)
            };
}

/// <summary>
/// The payload of a wave (stored with the notification).
/// </summary>
public sealed class WavePayload
{
    /// <summary>
    /// Gets or sets the title: the text of the link in the notification list.
    /// </summary>
    public string Title { get; set; }
}
