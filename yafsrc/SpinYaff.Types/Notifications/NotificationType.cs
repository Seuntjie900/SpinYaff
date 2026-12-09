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
/// A kind of notification (e.g. <c>Forum.Mention</c> or the <c>Content.SubmissionApproved</c> of an extension): its
/// channels, texts and how the notification list shows it. The types are registered in the
/// <see cref="INotificationTypeRegistry"/>.
/// </summary>
public sealed class NotificationType
{
    /// <summary>
    /// Gets the unique key (<c>&lt;Category or extension&gt;.&lt;Name&gt;</c>, e.g. <c>Content.SubmissionApproved</c>).
    /// </summary>
    public string Key { get; init; }

    /// <summary>
    /// Gets the group in the settings and the filters of the notification list (<c>Forum</c>, <c>Social</c>,
    /// <c>Content</c>, ...).
    /// </summary>
    public string Category { get; init; }

    /// <summary>
    /// Gets the channels the type can be delivered through.
    /// </summary>
    public NotificationChannels Supported { get; init; }

    /// <summary>
    /// Gets the channels that are on when the user did not change the setting.
    /// </summary>
    public NotificationChannels DefaultEnabled { get; init; }

    /// <summary>
    /// Gets the channels the user can't switch off (e.g. the e-mail of a password reset).
    /// </summary>
    public NotificationChannels Mandatory { get; init; }

    /// <summary>
    /// Gets the localization page of the texts of the type.
    /// </summary>
    public string TextPage { get; init; }

    /// <summary>
    /// Gets the tag of the name of the type in the settings and the filters.
    /// </summary>
    public string TitleTag { get; init; }

    /// <summary>
    /// Gets the tag of the text in the notification list (e.g. <c>{0} approved your submission {1}</c>); the arguments are
    /// the user who sent the notification and a link to its target (see <c>INotificationRenderer</c>).
    /// </summary>
    public string InboxTextTag { get; init; }

    /// <summary>
    /// Gets the name of the e-mail template (page <c>TEMPLATES</c>, the text is <c>&lt;name&gt;_TEXT</c>).
    /// </summary>
    public string EmailTemplate { get; init; }

    /// <summary>
    /// Gets the localization page of the e-mail subject; null for the <see cref="TextPage"/>.
    /// </summary>
    public string EmailSubjectPage { get; init; }

    /// <summary>
    /// Gets the tag of the e-mail subject, formatted with the name of the forum (<c>{0}</c>).
    /// </summary>
    public string EmailSubjectTag { get; init; }

    /// <summary>
    /// Gets a value indicating whether the notification service leaves out the recipients who should not get it: users
    /// who are not approved, deleted or suspended, guests, and users who ignore the user who caused it. The types
    /// of the forum choose their recipients themselves (as before) and turn it off.
    /// </summary>
    public bool FilterRecipients { get; init; } = true;

    /// <summary>
    /// Gets the Font Awesome icon in the notification list (e.g. <c>at</c>).
    /// </summary>
    public string Icon { get; init; }

    /// <summary>
    /// Gets a value indicating whether an unread notification counts for the badge of the user. A notification of a
    /// type that does not count is stored as read (like the new friends today).
    /// </summary>
    public bool CountsAsAlert { get; init; } = true;

    /// <summary>
    /// Gets the type of the payload, stored as JSON with the notification (<c>Activity.Data</c>); null for none.
    /// </summary>
    public Type PayloadType { get; init; }

    /// <summary>
    /// Gets the <c>INotificationRenderer</c> that shows the notification in the list; null for the default (the
    /// <see cref="InboxTextTag"/> with the user and the link of the notification).
    /// </summary>
    public Type RendererType { get; init; }

    /// <inheritdoc />
    public override string ToString()
    {
        return this.Key;
    }
}
