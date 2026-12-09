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

/// <summary>
/// The ways a notification reaches a user. The bits 16 and higher are for the channels of extensions
/// (<c>INotificationChannel</c>).
/// </summary>
[Flags]
public enum NotificationChannels
{
    /// <summary>
    /// No channel.
    /// </summary>
    None = 0,

    /// <summary>
    /// The notification list of the forum (the <c>Activity</c> table), with the live badge.
    /// </summary>
    InApp = 1,

    /// <summary>
    /// An e-mail.
    /// </summary>
    Email = 2,

    /// <summary>
    /// A web push notification to the devices of the user.
    /// </summary>
    Push = 4,

    /// <summary>
    /// The daily digest (not delivered by the notification service yet).
    /// </summary>
    Digest = 8
}
