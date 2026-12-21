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
/// The mapping of <see cref="User"/> (table <c>User</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class UserConfiguration(YafDbNames names) : IEntityTypeConfiguration<User>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable(names.Table("User"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("User"));

        builder.Property(x => x.ID).HasColumnName("UserID").ValueGeneratedOnAdd();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.ProviderUserKey).HasMaxLength(255);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(255);
        builder.Property(x => x.DisplayName).IsRequired().HasMaxLength(255);
        builder.Property(x => x.Email).HasMaxLength(255);
        builder.Property(x => x.Joined);
        builder.Property(x => x.LastVisit);
        builder.Property(x => x.IP).HasMaxLength(39);
        builder.Property(x => x.NumPosts);
        builder.Property(x => x.TimeZone).IsDefaultLengthText();
        builder.Property(x => x.Avatar).HasMaxLength(255);
        builder.Property(x => x.Signature).IsMaxText();
        builder.Property(x => x.AvatarImage);
        builder.Property(x => x.AvatarImageType).HasMaxLength(50);
        builder.Property(x => x.RankID);
        builder.Property(x => x.Suspended);
        builder.Property(x => x.LanguageFile).HasMaxLength(50);
        builder.Property(x => x.ThemeFile).HasMaxLength(50);
        builder.Property(x => x.AutoWatchTopics).HasDefaultValue(true);
        builder.Property(x => x.DailyDigest).HasDefaultValue(false);
        builder.Property(x => x.Activity).HasDefaultValue(true);
        builder.Property(x => x.NotificationType).HasDefaultValue(10);
        builder.Property(x => x.Flags).HasDefaultValue(0);
        builder.Property(x => x.BlockFlags).HasDefaultValue(0);
        builder.Property(x => x.Points).HasDefaultValue(1);
        builder.Property(x => x.Culture).HasMaxLength(10);
        builder.Property(x => x.UserStyle).HasMaxLength(510);
        builder.Property(x => x.SuspendedReason).IsMaxText();
        builder.Property(x => x.SuspendedBy).HasDefaultValue(0);
        builder.Property(x => x.PageSize).HasDefaultValue(5);
        builder.Ignore(x => x.TimeZoneInfo);
        builder.Ignore(x => x.NotificationSetting);
        builder.Ignore(x => x.UserFlags);
        builder.Ignore(x => x.Block);
        builder.Ignore(x => x.DarkMode);
        builder.Ignore(x => x.Selected);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("User", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Rank>().WithMany().HasForeignKey(x => x.RankID)
            .HasConstraintName(names.ForeignKey("User", "Rank", "RankID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.BoardID, names.Index("User", "BoardID", false));

        builder.HasIndex(x => x.Name, names.Index("User", "Name", false));

        builder.HasIndex(x => x.DisplayName, names.Index("User", "DisplayName", false));

        builder.HasIndex(x => x.Joined, names.Index("User", "Joined", false));

        builder.HasIndex(x => x.UserStyle, names.Index("User", "UserStyle", false));

        builder.HasIndex(x => new { x.BoardID, x.Name }, names.UniqueConstraint("User", "BoardID", "Name")).IsUnique();

        // the user of a sign-in (upstream b2507db91c)
        builder.HasIndex(x => x.ProviderUserKey, names.Index("User", "ProviderUserKey", false));
    }
}
