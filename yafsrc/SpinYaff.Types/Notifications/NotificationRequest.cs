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

/// <summary>
/// A notification to send (<see cref="INotificationService.SendAsync"/>).
/// </summary>
public sealed class NotificationRequest
{
    /// <summary>
    /// Gets the key of the notification type.
    /// </summary>
    public string TypeKey { get; init; }

    /// <summary>
    /// Gets the recipients.
    /// </summary>
    public RecipientSpec Recipients { get; init; }

    /// <summary>
    /// Gets the user who caused the notification (shown in the notification list).
    /// </summary>
    public int? FromUserId { get; init; }

    /// <summary>
    /// Gets the entity the notification is about.
    /// </summary>
    public EntityRef Entity { get; init; }

    /// <summary>
    /// Gets the topic (the notifications of the forum).
    /// </summary>
    public int? TopicId { get; init; }

    /// <summary>
    /// Gets the message (the notifications of the forum).
    /// </summary>
    public int? MessageId { get; init; }

    /// <summary>
    /// Gets the achievement (<see cref="NotificationTypeKeys.AchievementUnlocked"/>).
    /// </summary>
    public int? AchievementId { get; init; }

    /// <summary>
    /// Gets the link of the notification (absolute for the e-mails and push notifications).
    /// </summary>
    public string Url { get; init; }

    /// <summary>
    /// Gets the payload, of the type's <see cref="NotificationType.PayloadType"/> (stored as JSON with the
    /// notification). A <c>Title</c> property is the text of the link in the default notification text.
    /// </summary>
    public object Payload { get; init; }

    /// <summary>
    /// Gets the values of the placeholders of the e-mail template (e.g. <c>{link}</c>). The name of the forum, its link
    /// and the name of the recipient (<c>{user}</c>) are added unless they are set.
    /// </summary>
    public IDictionary<string, string> TemplateParams { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets the e-mail template instead of the type's <see cref="NotificationType.EmailTemplate"/>.
    /// </summary>
    public string EmailTemplate { get; init; }

    /// <summary>
    /// Gets the tag of the e-mail subject instead of the type's <see cref="NotificationType.EmailSubjectTag"/>.
    /// </summary>
    public string EmailSubjectTag { get; init; }

    /// <summary>
    /// Gets a value indicating whether the <c>{user}</c> placeholder of the e-mail is the user name of the recipient
    /// instead of the name shown (some e-mails of the forum).
    /// </summary>
    public bool EmailUserName { get; init; }

    /// <summary>
    /// Gets the push notification of a recipient instead of the default (the e-mail subject as the title, the text of
    /// the notification list as the body, <see cref="Url"/> as the link).
    /// </summary>
    public Func<NotificationRecipient, Objects.PushNotification> PushContent { get; init; }

    /// <summary>
    /// Gets the user who does not get the notification (usually the user who caused it).
    /// </summary>
    public int? ExcludeUserId { get; init; }

    /// <summary>
    /// Gets a value indicating whether an error of a channel (e.g. the mail server is down or throttles) is thrown
    /// to the caller instead of being logged: for the mails the action can't do without (e.g. the verification
    /// mail of a registration).
    /// </summary>
    public bool ThrowOnFailure { get; init; }
}
