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

namespace SpinYaff.Data.EF.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using SpinYaff.Types.Models;

/// <summary>
/// The mapping of <see cref="Activity"/> (table <c>Activity</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class ActivityConfiguration(YafDbNames names) : IEntityTypeConfiguration<Activity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Activity> builder)
    {
        builder.ToTable(names.Table("Activity"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Activity"));

        builder.Property(x => x.ID).ValueGeneratedOnAdd();
        builder.Property(x => x.UserID);
        builder.Property(x => x.Created);
        builder.Property(x => x.Flags);
        builder.Property(x => x.TopicID);
        builder.Property(x => x.MessageID);
        builder.Property(x => x.FromUserID);
        builder.Property(x => x.AchievementID);
        builder.Property(x => x.Notification).HasDefaultValue(false);
        builder.Property(x => x.TypeKey).HasMaxLength(128);
        builder.Property(x => x.EntityType).HasMaxLength(64);
        builder.Property(x => x.EntityKey).HasMaxLength(128);
        builder.Property(x => x.Url).HasMaxLength(1024);
        builder.Property(x => x.Data).IsMaxText();
        builder.Ignore(x => x.ActivityFlags);

        builder.HasIndex(x => new { x.UserID, x.Notification, x.Created }, names.Index("Activity", "UserID_Notification_Created", false));

        // the notifications of a topic and of a post (deleting topics and posts read the whole table, upstream b2507db91c)
        builder.HasIndex(x => x.TopicID, names.Index("Activity", "TopicID", false));

        builder.HasIndex(x => x.MessageID, names.Index("Activity", "MessageID", false));
    }
}
