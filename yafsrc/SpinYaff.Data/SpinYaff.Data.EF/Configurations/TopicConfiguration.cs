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
/// The mapping of <see cref="Topic"/> (table <c>Topic</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class TopicConfiguration(YafDbNames names) : IEntityTypeConfiguration<Topic>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.ToTable(names.Table("Topic"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Topic"));

        builder.Property(x => x.ID).HasColumnName("TopicID").ValueGeneratedOnAdd();
        builder.Property(x => x.ForumID);
        builder.Property(x => x.UserID);
        builder.Property(x => x.UserName).HasMaxLength(255);
        builder.Property(x => x.Posted);
        builder.Property(x => x.TopicName).HasColumnName("Topic").IsRequired().HasMaxLength(100);
        builder.Property(x => x.Views);
        builder.Property(x => x.Priority);
        builder.Property(x => x.PollID);
        builder.Property(x => x.TopicMovedID);
        builder.Property(x => x.LastPosted);
        builder.Property(x => x.LastMessageID);
        builder.Property(x => x.LastUserID);
        builder.Property(x => x.LastUserName).HasMaxLength(255);
        builder.Property(x => x.NumPosts);
        builder.Property(x => x.Flags);
        builder.Property(x => x.AnswerMessageId);
        builder.Property(x => x.LastMessageFlags);
        builder.Property(x => x.TopicImage).HasMaxLength(255);
        builder.Property(x => x.Description).HasMaxLength(255);
        builder.Property(x => x.Status).HasMaxLength(255);
        builder.Property(x => x.Styles).HasMaxLength(255);
        builder.Property(x => x.LinkDate);
        builder.Property(x => x.UserDisplayName).HasMaxLength(255);
        builder.Property(x => x.LastUserDisplayName).HasMaxLength(255);
        builder.Property(x => x.PriorityEnd);
        builder.Property(x => x.Version).HasMaxLength(50);
        builder.Ignore(x => x.TopicFlags);

        builder.HasOne(x => x.Forum).WithMany().HasForeignKey(x => x.ForumID)
            .HasConstraintName(names.ForeignKey("Topic", "Forum", "ForumID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("Topic", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Topic>().WithMany().HasForeignKey(x => x.TopicMovedID)
            .HasConstraintName(names.ForeignKey("Topic", "Topic", "TopicMovedID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.LastUserID)
            .HasConstraintName(names.ForeignKey("Topic", "User", "LastUserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.UserID, names.Index("Topic", "UserID", false));

        builder.HasIndex(x => x.LastPosted, names.Index("Topic", "LastPosted", false));

        builder.HasIndex(x => x.Flags, names.Index("Topic", "Flags", false));
    }
}
