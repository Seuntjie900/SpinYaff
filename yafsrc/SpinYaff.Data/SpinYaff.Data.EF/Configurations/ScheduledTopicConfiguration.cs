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
/// The mapping of <see cref="ScheduledTopic"/> (table <c>ScheduledTopic</c>): the new topics that are published later
/// (upstream YAF.NET 5f1fe5b0c6).
/// </summary>
/// <param name="names">The names of the tables, keys and indexes.</param>
internal sealed class ScheduledTopicConfiguration(YafDbNames names) : IEntityTypeConfiguration<ScheduledTopic>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ScheduledTopic> builder)
    {
        builder.ToTable(names.Table("ScheduledTopic"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("ScheduledTopic"));

        builder.Property(x => x.ID).HasColumnName("ScheduledTopicID").ValueGeneratedOnAdd();
        builder.Property(x => x.UserID);
        builder.Property(x => x.ForumID);
        builder.Property(x => x.Subject).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(255);
        builder.Property(x => x.Styles).HasMaxLength(255);
        builder.Property(x => x.MessageText).HasColumnName("Message").IsMaxText();
        builder.Property(x => x.Priority).HasDefaultValue((short)0);
        builder.Property(x => x.PriorityEnd);
        builder.Property(x => x.Tags).HasMaxLength(255);
        builder.Property(x => x.Persistent).HasDefaultValue(false);
        builder.Property(x => x.Watch).HasDefaultValue(false);
        builder.Property(x => x.IP).HasMaxLength(39);
        builder.Property(x => x.PublishAt);
        builder.Property(x => x.Created);
        builder.Property(x => x.Version).HasMaxLength(50);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("ScheduledTopic", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Forum>().WithMany().HasForeignKey(x => x.ForumID)
            .HasConstraintName(names.ForeignKey("ScheduledTopic", "Forum", "ForumID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.UserID, names.Index("ScheduledTopic", "UserID", false));
        builder.HasIndex(x => x.PublishAt, names.Index("ScheduledTopic", "PublishAt", false));
    }
}
