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

using SpinYaff.Types.Notifications;

/// <summary>
/// The notification types of the forum. The channels are the channels each notification uses today; the entries of
/// the activity stream that are no notifications (<see cref="NotificationTypeKeys.TopicCreated"/>,
/// <see cref="NotificationTypeKeys.ReplyCreated"/>, <see cref="NotificationTypeKeys.ThanksGiven"/>) are no types.
/// </summary>
public sealed class CoreNotificationTypes : INotificationTypeProvider
{
    /// <summary>
    /// The category of the posts and topics.
    /// </summary>
    public const string ForumCategory = "Forum";

    /// <summary>
    /// The category of the friends, achievements and medals.
    /// </summary>
    public const string SocialCategory = "Social";

    /// <summary>
    /// The category of the moderators.
    /// </summary>
    public const string ModerationCategory = "Moderation";

    /// <summary>
    /// The category of the account.
    /// </summary>
    public const string AccountCategory = "Account";

    /// <inheritdoc />
    public IEnumerable<NotificationType> GetTypes()
    {
        const NotificationChannels inApp = NotificationChannels.InApp;
        const NotificationChannels email = NotificationChannels.Email;
        const NotificationChannels watch = NotificationChannels.InApp | NotificationChannels.Email | NotificationChannels.Push;

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.Mention,
                             Category = ForumCategory,
                             Supported = inApp,
                             DefaultEnabled = inApp,
                             TextPage = "ACCOUNT",
                             TitleTag = "WAS_MENTIONED",
                             InboxTextTag = "WAS_MENTIONED_MSG",
                             Icon = "at"
                         };

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.Quote,
                             Category = ForumCategory,
                             Supported = inApp,
                             DefaultEnabled = inApp,
                             TextPage = "ACCOUNT",
                             TitleTag = "WAS_QUOTED",
                             InboxTextTag = "WAS_QUOTED_MSG",
                             Icon = "quote-left"
                         };

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.ThanksReceived,
                             Category = ForumCategory,
                             Supported = inApp,
                             DefaultEnabled = inApp,
                             TextPage = "ACCOUNT",
                             TitleTag = "RECEIVED_THANKS",
                             InboxTextTag = "RECEIVED_THANKS_MSG",
                             Icon = "heart"
                         };

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.WatchForumReply,
                             Category = ForumCategory,
                             Supported = watch,
                             DefaultEnabled = watch,
                             TextPage = "ACCOUNT",
                             TitleTag = "WATCH_FORUM_REPLY",
                             InboxTextTag = "WATCH_FORUM_MSG",
                             EmailTemplate = "TOPICPOST",
                             EmailSubjectPage = "COMMON",
                             EmailSubjectTag = "TOPIC_NOTIFICATION_SUBJECT",
                             Icon = "layer-group"
                         };

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.WatchTopicReply,
                             Category = ForumCategory,
                             Supported = watch,
                             DefaultEnabled = watch,
                             TextPage = "ACCOUNT",
                             TitleTag = "WATCH_TOPIC_REPLY",
                             InboxTextTag = "WATCH_TOPIC_MSG",
                             EmailTemplate = "TOPICPOST",
                             EmailSubjectPage = "COMMON",
                             EmailSubjectTag = "TOPIC_NOTIFICATION_SUBJECT",
                             Icon = "comment"
                         };

        // stored as read: the new friends are no alert today
        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.BecameFriends,
                             Category = SocialCategory,
                             Supported = inApp,
                             DefaultEnabled = inApp,
                             TextPage = "ACCOUNT",
                             TitleTag = "BECOME_FRIENDS",
                             InboxTextTag = "NOTIFICATION_BUDDYAPPROVED_MUTUAL",
                             Icon = "user-group",
                             CountsAsAlert = false
                         };

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.AchievementUnlocked,
                             Category = SocialCategory,
                             Supported = inApp,
                             DefaultEnabled = inApp,
                             TextPage = "ACHIEVEMENTS",
                             TitleTag = "ACHIEVEMENTS",
                             InboxTextTag = "UNLOCKED_ACHIEVEMENT_MSG",
                             Icon = "trophy"
                         };

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.MedalAwarded,
                             Category = SocialCategory,
                             Supported = email,
                             DefaultEnabled = email,
                             TextPage = "NOTIFICATION",
                             TitleTag = "TYPE_MEDAL_AWARDED",
                             EmailTemplate = "NOTIFICATION_ON_MEDAL_AWARDED",
                             EmailSubjectPage = "COMMON",
                             EmailSubjectTag = "NOTIFICATION_ON_MEDAL_AWARDED_SUBJECT",
                             Icon = "medal"
                         };

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.MessageNeedsApproval,
                             Category = ModerationCategory,

                             // the notification list is new for the moderators: they can switch it on
                             Supported = email | inApp,
                             DefaultEnabled = email,
                             TextPage = "NOTIFICATION",
                             TitleTag = "TYPE_MESSAGE_NEEDS_APPROVAL",
                             InboxTextTag = "MESSAGE_NEEDS_APPROVAL_MSG",
                             EmailTemplate = "NOTIFICATION_ON_MODERATOR_MESSAGE_APPROVAL",
                             EmailSubjectPage = "COMMON",
                             EmailSubjectTag = "NOTIFICATION_ON_MODERATOR_MESSAGE_APPROVAL",
                             Icon = "user-check"
                         };

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.MessageReported,
                             Category = ModerationCategory,

                             // the notification list is new for the moderators: they can switch it on
                             Supported = email | inApp,
                             DefaultEnabled = email,
                             TextPage = "NOTIFICATION",
                             TitleTag = "TYPE_MESSAGE_REPORTED",
                             InboxTextTag = "MESSAGE_REPORTED_MSG",
                             EmailTemplate = "NOTIFICATION_ON_MODERATOR_REPORTED_MESSAGE",
                             EmailSubjectPage = "COMMON",
                             EmailSubjectTag = "NOTIFICATION_ON_MODERATOR_REPORTED_MESSAGE",
                             Icon = "flag"
                         };

        // the moderation log: the member sees what a moderator did and how the appeal was decided
        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.ModerationAction,
                             Category = ModerationCategory,
                             Supported = inApp,
                             DefaultEnabled = inApp,
                             Mandatory = inApp,
                             TextPage = "NOTIFICATION",
                             TitleTag = "MODERATION",
                             InboxTextTag = "MODERATION_MSG",
                             Icon = "gavel",
                             RendererType = typeof(ModerationNotificationRenderer)
                         };

        yield return new NotificationType
                         {
                             FilterRecipients = false,
                             Key = NotificationTypeKeys.AppealDecided,
                             Category = ModerationCategory,
                             Supported = inApp,
                             DefaultEnabled = inApp,
                             Mandatory = inApp,
                             TextPage = "NOTIFICATION",
                             TitleTag = "MODERATION",
                             InboxTextTag = "APPEAL_ACCEPTED_MSG",
                             Icon = "scale-balanced",
                             RendererType = typeof(ModerationNotificationRenderer)
                         };

        yield return Account(NotificationTypeKeys.RoleAssigned, "TYPE_ROLE_ASSIGNED", "NOTIFICATION_ROLE_ASSIGNMENT", "COMMON", "NOTIFICATION_ROLE_ASSIGNMENT_SUBJECT", false);
        yield return Account(NotificationTypeKeys.RoleUnassigned, "TYPE_ROLE_UNASSIGNED", "NOTIFICATION_ROLE_UNASSIGNMENT", "COMMON", "NOTIFICATION_ROLE_ASSIGNMENT_SUBJECT", false);
        yield return Account(NotificationTypeKeys.Suspended, "TYPE_SUSPENDED", "NOTIFICATION_ON_SUSPENDING_USER", "COMMON", "NOTIFICATION_ON_SUSPENDING_USER_SUBJECT", true);
        yield return Account(NotificationTypeKeys.SuspensionEnded, "TYPE_SUSPENSION_ENDED", "NOTIFICATION_ON_SUSPENDING_ENDED_USER", "COMMON", "NOTIFICATION_ON_SUSPENDING_USER_SUBJECT", true);
        yield return Account(NotificationTypeKeys.Welcome, "TYPE_WELCOME", "NOTIFICATION_ON_WELCOME_USER", "COMMON", "NOTIFICATION_ON_WELCOME_USER_SUBJECT", true);
        yield return Account(NotificationTypeKeys.Verify, "TYPE_VERIFY", "VERIFYEMAIL", "REGISTER", "VERIFICATION_EMAIL_SUBJECT", true);
        yield return Account(NotificationTypeKeys.PasswordReset, "TYPE_PASSWORD_RESET", "RESET_PASS", "REGISTER", "RESET_PASS_EMAIL_SUBJECT", true);
        yield return Account(NotificationTypeKeys.Created, "TYPE_ACCOUNT_CREATED", null, "COMMON", "NOTIFICATION_ON_NEW_FACEBOOK_USER_SUBJECT", true);
        yield return Account(NotificationTypeKeys.RegisteredAdmin, "TYPE_REGISTERED_ADMIN", "NOTIFICATION_ON_USER_REGISTER", "COMMON", "NOTIFICATION_ON_USER_REGISTER_EMAIL_SUBJECT", true);
        yield return Account(NotificationTypeKeys.SpamBotAdmin, "TYPE_SPAMBOT_ADMIN", "NOTIFICATION_ON_BOT_USER_REGISTER", "COMMON", "NOTIFICATION_ON_BOT_USER_REGISTER_EMAIL_SUBJECT", true);
    }

    /// <summary>
    /// An e-mail of the account.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="titleTag">The title tag (page <c>NOTIFICATION</c>).</param>
    /// <param name="template">The template.</param>
    /// <param name="subjectPage">The page of the subject.</param>
    /// <param name="subjectTag">The tag of the subject.</param>
    /// <param name="mandatory">If the user can't switch the e-mail off.</param>
    /// <returns>The type.</returns>
    private static NotificationType Account(
        string key,
        string titleTag,
        string template,
        string subjectPage,
        string subjectTag,
        bool mandatory)
    {
        return new NotificationType
                   {
                       FilterRecipients = false,
                       Key = key,
                       Category = AccountCategory,
                       Supported = NotificationChannels.Email,
                       DefaultEnabled = NotificationChannels.Email,
                       Mandatory = mandatory ? NotificationChannels.Email : NotificationChannels.None,
                       TextPage = "NOTIFICATION",
                       TitleTag = titleTag,
                       EmailTemplate = template,
                       EmailSubjectPage = subjectPage,
                       EmailSubjectTag = subjectTag,
                       Icon = "user",
                       CountsAsAlert = false
                   };
    }
}
