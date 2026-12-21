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
/// The keys of the notification types of the forum, and of the entries of the activity stream that are no
/// notifications (<see cref="TopicCreated"/>, <see cref="ReplyCreated"/>, <see cref="ThanksGiven"/>).
/// </summary>
public static class NotificationTypeKeys
{
    /// <summary>
    /// The user created a topic (activity stream, no notification).
    /// </summary>
    public const string TopicCreated = "Forum.TopicCreated";

    /// <summary>
    /// The user created a reply (activity stream, no notification).
    /// </summary>
    public const string ReplyCreated = "Forum.ReplyCreated";

    /// <summary>
    /// The user was mentioned in a post.
    /// </summary>
    public const string Mention = "Forum.Mention";

    /// <summary>
    /// A post of the user was quoted.
    /// </summary>
    public const string Quote = "Forum.Quote";

    /// <summary>
    /// The user received thanks (a reaction) for a post.
    /// </summary>
    public const string ThanksReceived = "Forum.ThanksReceived";

    /// <summary>
    /// The user gave thanks (activity stream, no notification).
    /// </summary>
    public const string ThanksGiven = "Forum.ThanksGiven";

    /// <summary>
    /// A new topic in a forum the user watches.
    /// </summary>
    public const string WatchForumReply = "Forum.WatchForumReply";

    /// <summary>
    /// A reply in a topic the user watches (or posted to).
    /// </summary>
    public const string WatchTopicReply = "Forum.WatchTopicReply";

    /// <summary>
    /// The user and another user became friends.
    /// </summary>
    public const string BecameFriends = "Social.BecameFriends";

    /// <summary>
    /// The user unlocked an achievement.
    /// </summary>
    public const string AchievementUnlocked = "Achievement.Unlocked";

    /// <summary>
    /// A post in a forum the user moderates waits for the approval.
    /// </summary>
    public const string MessageNeedsApproval = "Moderation.MessageNeedsApproval";

    /// <summary>
    /// A post in a forum the user moderates was reported.
    /// </summary>
    public const string MessageReported = "Moderation.MessageReported";

    /// <summary>
    /// A moderator decided about a post, a topic or the account of the user (the entity is the entry of the
    /// moderation log).
    /// </summary>
    public const string ModerationAction = "Moderation.Action";

    /// <summary>
    /// The appeal of the user against a moderation action was decided (the entity is the entry of the moderation log).
    /// </summary>
    public const string AppealDecided = "Moderation.AppealDecided";

    /// <summary>
    /// The user was awarded a medal.
    /// </summary>
    public const string MedalAwarded = "Medal.Awarded";

    /// <summary>
    /// A new user registered (to the addresses of the board setting).
    /// </summary>
    public const string RegisteredAdmin = "Account.Registered.Admin";

    /// <summary>
    /// A spam bot registered (to the administrators).
    /// </summary>
    public const string SpamBotAdmin = "Account.SpamBot.Admin";

    /// <summary>
    /// The welcome message after the registration.
    /// </summary>
    public const string Welcome = "Account.Welcome";

    /// <summary>
    /// The verification of the e-mail address.
    /// </summary>
    public const string Verify = "Account.Verify";

    /// <summary>
    /// The account data of a created (imported) user.
    /// </summary>
    public const string Created = "Account.Created";

    /// <summary>
    /// The link to reset the password.
    /// </summary>
    public const string PasswordReset = "Account.PasswordReset";

    /// <summary>
    /// The user was suspended.
    /// </summary>
    public const string Suspended = "Account.Suspended";

    /// <summary>
    /// The suspension of the user ended.
    /// </summary>
    public const string SuspensionEnded = "Account.SuspensionEnded";

    /// <summary>
    /// The user was added to roles.
    /// </summary>
    public const string RoleAssigned = "Account.RoleAssigned";

    /// <summary>
    /// The user was removed from roles.
    /// </summary>
    public const string RoleUnassigned = "Account.RoleUnassigned";
}
