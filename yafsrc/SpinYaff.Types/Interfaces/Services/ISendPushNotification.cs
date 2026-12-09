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

using System.ComponentModel;

using System.Threading.Tasks;

using SpinYaff.Types.Models;

/// <summary>
/// The SendPushNotification Interface
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface ISendPushNotification
{
    /// <summary>
    /// Sends the new topic or reply browser push notification.
    /// </summary>
    /// <remarks>
    /// The forum sends the push notification of the watched topics through the notification service (see
    /// <see cref="GetTopicNotification"/>); this method is kept for the extensions.
    /// </remarks>
    /// <param name="user">The user.</param>
    /// <param name="message">The message.</param>
    /// <param name="newTopic">if set to <c>true</c> [new topic].</param>
    /// <param name="subject">The subject.</param>
    /// <param name="topicLink">The topic link.</param>
    /// <param name="languageFile">The language file of the user.</param>
    Task SendTopicPushNotificationAsync(User user, Message message, bool newTopic, string subject, string topicLink, string languageFile);

    /// <summary>
    /// Sends a push notification to the devices of a user (on the current board).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="notification">The notification.</param>
    /// <returns>The number of devices.</returns>
    Task<int> SendAsync(User user, SpinYaff.Types.Objects.PushNotification notification);

    /// <summary>
    /// Gets the push notification of a new topic or post, in the language of the user (not of the poster).
    /// </summary>
    /// <param name="message">The message (with its topic).</param>
    /// <param name="newTopic">If it is a new topic.</param>
    /// <param name="subject">The subject.</param>
    /// <param name="topicLink">The topic link.</param>
    /// <param name="languageFile">The language file of the user.</param>
    /// <returns>The notification.</returns>
    SpinYaff.Types.Objects.PushNotification GetTopicNotification(
        Message message,
        bool newTopic,
        string subject,
        string topicLink,
        string languageFile);
}