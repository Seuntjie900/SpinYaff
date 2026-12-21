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
/// The mapping of <see cref="Forum"/> (table <c>Forum</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class ForumConfiguration(YafDbNames names) : IEntityTypeConfiguration<Forum>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Forum> builder)
    {
        builder.ToTable(names.Table("Forum"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Forum"));

        builder.Property(x => x.ID).HasColumnName("ForumID").ValueGeneratedOnAdd();
        builder.Property(x => x.CategoryID);
        builder.Property(x => x.ParentID);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Description).HasMaxLength(255);
        builder.Property(x => x.SortOrder);
        builder.Property(x => x.LastPosted);
        builder.Property(x => x.LastTopicID);
        builder.Property(x => x.LastMessageID);
        builder.Property(x => x.LastUserID);
        builder.Property(x => x.LastUserName).HasMaxLength(255);
        builder.Property(x => x.LastUserDisplayName).HasMaxLength(255);
        builder.Property(x => x.NumTopics);
        builder.Property(x => x.NumPosts);
        builder.Property(x => x.RemoteURL).HasMaxLength(100);
        builder.Property(x => x.Flags).HasDefaultValue(0);
        builder.Property(x => x.ThemeURL).HasMaxLength(50);
        builder.Property(x => x.ImageURL).HasMaxLength(128);
        builder.Property(x => x.Styles).HasMaxLength(255);
        builder.Property(x => x.UserID);
        builder.Property(x => x.ModeratedPostCount);
        builder.Property(x => x.IsModeratedNewTopicOnly).HasDefaultValue(false);
        builder.Property(x => x.AutoLockDays);
        builder.Property(x => x.AutoLockSolvedDays);
        builder.Property(x => x.Versions).HasMaxLength(255);
        builder.Ignore(x => x.ForumFlags);

        builder.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryID)
            .HasConstraintName(names.ForeignKey("Forum", "Category", "CategoryID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Forum>().WithMany().HasForeignKey(x => x.ParentID)
            .HasConstraintName(names.ForeignKey("Forum", "Forum", "ParentID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.LastUserID)
            .HasConstraintName(names.ForeignKey("Forum", "User", "LastUserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.CategoryID, names.Index("Forum", "CategoryID", false));

        builder.HasIndex(x => x.ParentID, names.Index("Forum", "ParentID", false));

        builder.HasIndex(x => x.Flags, names.Index("Forum", "Flags", false));

        builder.HasIndex(x => new { x.CategoryID, x.Name }, names.UniqueConstraint("Forum", "CategoryID", "Name")).IsUnique();
    }
}
