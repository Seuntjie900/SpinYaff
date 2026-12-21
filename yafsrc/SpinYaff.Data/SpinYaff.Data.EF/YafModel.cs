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

namespace SpinYaff.Data.EF;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Data.EF.Configurations;

/// <summary>
/// The model of the forum tables and views: the generated configurations (50-02).
/// </summary>
internal static class YafModel
{
    /// <summary>
    /// Applies the configurations of the forum tables and views.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <param name="names">The names of the database objects.</param>
    public static void Configure(ModelBuilder modelBuilder, YafDbNames names)
    {
        modelBuilder.ApplyConfiguration(new BoardConfiguration(names));
        modelBuilder.ApplyConfiguration(new RankConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserConfiguration(names));
        modelBuilder.ApplyConfiguration(new CategoryConfiguration(names));
        modelBuilder.ApplyConfiguration(new ForumConfiguration(names));
        modelBuilder.ApplyConfiguration(new TopicConfiguration(names));
        modelBuilder.ApplyConfiguration(new MessageConfiguration(names));
        modelBuilder.ApplyConfiguration(new ThanksConfiguration(names));
        modelBuilder.ApplyConfiguration(new BuddyConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserAlbumConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserAlbumImageConfiguration(names));
        modelBuilder.ApplyConfiguration(new ActiveConfiguration(names));
        modelBuilder.ApplyConfiguration(new ActiveAccessConfiguration(names));
        modelBuilder.ApplyConfiguration(new ActivityConfiguration(names));
        modelBuilder.ApplyConfiguration(new AdminPageUserAccessConfiguration(names));
        modelBuilder.ApplyConfiguration(new GroupConfiguration(names));
        modelBuilder.ApplyConfiguration(new BannedIPConfiguration(names));
        modelBuilder.ApplyConfiguration(new BannedNameConfiguration(names));
        modelBuilder.ApplyConfiguration(new BannedEmailConfiguration(names));
        modelBuilder.ApplyConfiguration(new BannedUserAgentConfiguration(names));
        modelBuilder.ApplyConfiguration(new BannedCountryConfiguration(names));
        modelBuilder.ApplyConfiguration(new CheckEmailConfiguration(names));
        modelBuilder.ApplyConfiguration(new PollConfiguration(names));
        modelBuilder.ApplyConfiguration(new ChoiceConfiguration(names));
        modelBuilder.ApplyConfiguration(new PollVoteConfiguration(names));
        modelBuilder.ApplyConfiguration(new AccessMaskConfiguration(names));
        modelBuilder.ApplyConfiguration(new ForumAccessConfiguration(names));
        modelBuilder.ApplyConfiguration(new MessageHistoryConfiguration(names));
        modelBuilder.ApplyConfiguration(new MessageReportedConfiguration(names));
        modelBuilder.ApplyConfiguration(new MessageReportedAuditConfiguration(names));
        modelBuilder.ApplyConfiguration(new WatchForumConfiguration(names));
        modelBuilder.ApplyConfiguration(new WatchTopicConfiguration(names));
        modelBuilder.ApplyConfiguration(new AttachmentConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserGroupConfiguration(names));
        modelBuilder.ApplyConfiguration(new GroupPageAccessConfiguration(names));
        modelBuilder.ApplyConfiguration(new ExternalLinkConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserNotificationPreferenceConfiguration(names));
        modelBuilder.ApplyConfiguration(new MailQueueConfiguration(names));
        modelBuilder.ApplyConfiguration(new TopicEventConfiguration(names));
        modelBuilder.ApplyConfiguration(new EventAttendeeConfiguration(names));
        modelBuilder.ApplyConfiguration(new ScheduledTopicConfiguration(names));
        modelBuilder.ApplyConfiguration(new CannedReplyConfiguration(names));
        modelBuilder.ApplyConfiguration(new DraftConfiguration(names));
        modelBuilder.ApplyConfiguration(new BookmarkConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserWarningConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserNoteConfiguration(names));
        modelBuilder.ApplyConfiguration(new ModerationActionConfiguration(names));
        modelBuilder.ApplyConfiguration(new SettingsVersionConfiguration(names));
        modelBuilder.ApplyConfiguration(new SettingsChangeConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserForumConfiguration(names));
        modelBuilder.ApplyConfiguration(new PrivateMessageConfiguration(names));
        modelBuilder.ApplyConfiguration(new ReplaceWordsConfiguration(names));
        modelBuilder.ApplyConfiguration(new SpamWordsConfiguration(names));
        modelBuilder.ApplyConfiguration(new RegistryConfiguration(names));
        modelBuilder.ApplyConfiguration(new EventLogConfiguration(names));
        modelBuilder.ApplyConfiguration(new BBCodeConfiguration(names));
        modelBuilder.ApplyConfiguration(new MedalConfiguration(names));
        modelBuilder.ApplyConfiguration(new GroupMedalConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserMedalConfiguration(names));
        modelBuilder.ApplyConfiguration(new AchievementConfiguration(names));
        modelBuilder.ApplyConfiguration(new UserAchievementConfiguration(names));
        modelBuilder.ApplyConfiguration(new IgnoreUserConfiguration(names));
        modelBuilder.ApplyConfiguration(new TopicReadTrackingConfiguration(names));
        modelBuilder.ApplyConfiguration(new ForumReadTrackingConfiguration(names));
        modelBuilder.ApplyConfiguration(new ReputationVoteConfiguration(names));
        modelBuilder.ApplyConfiguration(new TagConfiguration(names));
        modelBuilder.ApplyConfiguration(new TopicTagConfiguration(names));
        modelBuilder.ApplyConfiguration(new ProfileDefinitionConfiguration(names));
        modelBuilder.ApplyConfiguration(new ProfileCustomConfiguration(names));
        modelBuilder.ApplyConfiguration(new DeviceSubscriptionConfiguration(names));
        modelBuilder.ApplyConfiguration(new AspNetUsersConfiguration(names));
        modelBuilder.ApplyConfiguration(new AspNetRolesConfiguration(names));
        modelBuilder.ApplyConfiguration(new AspNetUserClaimsConfiguration(names));
        modelBuilder.ApplyConfiguration(new AspNetUserLoginsConfiguration(names));
        modelBuilder.ApplyConfiguration(new AspNetUserPasskeysConfiguration(names));
        modelBuilder.ApplyConfiguration(new AspNetUserRolesConfiguration(names));
        modelBuilder.ApplyConfiguration(new VAccessConfiguration(names));
        modelBuilder.ApplyConfiguration(new VaccessGroupConfiguration(names));
        modelBuilder.ApplyConfiguration(new VaccessNullConfiguration(names));
        modelBuilder.ApplyConfiguration(new VaccessUserConfiguration(names));
        modelBuilder.ApplyConfiguration(new VAccessFullConfiguration(names));

    }
}
