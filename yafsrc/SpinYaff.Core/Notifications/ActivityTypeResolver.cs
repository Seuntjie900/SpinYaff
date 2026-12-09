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

using System;

using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The notification type of an activity: its <see cref="Activity.TypeKey"/>, or for the rows written before the
/// notification types, the type of its <see cref="Activity.Flags"/>.
/// </summary>
public static class ActivityTypeResolver
{
    /// <summary>
    /// Gets the type key of an activity.
    /// </summary>
    /// <param name="activity">The activity.</param>
    /// <returns>The key, null if the flags have no type.</returns>
    public static string GetTypeKey(Activity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        return activity.TypeKey ?? MapFromFlags(activity.Flags);
    }

    /// <summary>
    /// Gets the type key of the activity flags.
    /// </summary>
    /// <param name="flags">The flags (<see cref="ActivityFlags"/>).</param>
    /// <returns>The key, null if the flags have no type.</returns>
    public static string MapFromFlags(int flags)
    {
        var activityFlags = new ActivityFlags(flags);

        // the order of the views (a row has one flag)
        if (activityFlags.UnlockedAchievement)
        {
            return NotificationTypeKeys.AchievementUnlocked;
        }

        if (activityFlags.ReceivedThanks)
        {
            return NotificationTypeKeys.ThanksReceived;
        }

        if (activityFlags.WasMentioned)
        {
            return NotificationTypeKeys.Mention;
        }

        if (activityFlags.WasQuoted)
        {
            return NotificationTypeKeys.Quote;
        }

        if (activityFlags.WatchForumReply)
        {
            return NotificationTypeKeys.WatchForumReply;
        }

        if (activityFlags.WatchTopicReply)
        {
            return NotificationTypeKeys.WatchTopicReply;
        }

        if (activityFlags.BecomeFriends)
        {
            return NotificationTypeKeys.BecameFriends;
        }

        if (activityFlags.GivenThanks)
        {
            return NotificationTypeKeys.ThanksGiven;
        }

        if (activityFlags.CreatedTopic)
        {
            return NotificationTypeKeys.TopicCreated;
        }

        return activityFlags.CreatedReply ? NotificationTypeKeys.ReplyCreated : null;
    }

    /// <summary>
    /// Gets the activity flags of a type of the forum, so the rows of the pipeline are found by the queries on the
    /// flags (the unread counts, the timeline).
    /// </summary>
    /// <param name="typeKey">The type key.</param>
    /// <returns>The flags, 0 for the types without flags (e.g. the types of extensions).</returns>
    public static int GetFlags(string typeKey)
    {
        var flags = typeKey switch
            {
                NotificationTypeKeys.TopicCreated => ActivityFlags.Flags.CreatedTopic,
                NotificationTypeKeys.ReplyCreated => ActivityFlags.Flags.CreatedReply,
                NotificationTypeKeys.Mention => ActivityFlags.Flags.WasMentioned,
                NotificationTypeKeys.Quote => ActivityFlags.Flags.WasQuoted,
                NotificationTypeKeys.ThanksReceived => ActivityFlags.Flags.ReceivedThanks,
                NotificationTypeKeys.ThanksGiven => ActivityFlags.Flags.GivenThanks,
                NotificationTypeKeys.WatchForumReply => ActivityFlags.Flags.WatchForumReply,
                NotificationTypeKeys.WatchTopicReply => ActivityFlags.Flags.WatchTopicReply,
                NotificationTypeKeys.BecameFriends => ActivityFlags.Flags.BecomeFriends,
                NotificationTypeKeys.AchievementUnlocked => ActivityFlags.Flags.UnlockedAchievement,
                _ => ActivityFlags.Flags.None
            };

        return (int)flags;
    }
}
