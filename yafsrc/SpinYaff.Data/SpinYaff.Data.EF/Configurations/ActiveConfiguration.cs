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
/// The mapping of <see cref="Active"/> (table <c>Active</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class ActiveConfiguration(YafDbNames names) : IEntityTypeConfiguration<Active>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Active> builder)
    {
        builder.ToTable(names.Table("Active"), names.Schema);
        builder.HasKey(x => new { x.SessionID, x.BoardID }).HasName(names.CompositePrimaryKey("Active"));

        builder.Property(x => x.BoardID).ValueGeneratedNever();
        builder.Property(x => x.Browser).HasMaxLength(50);
        builder.Property(x => x.Flags);
        builder.Property(x => x.ForumID);
        builder.Property(x => x.ForumPage).HasMaxLength(1024);
        builder.Property(x => x.IP).IsRequired().HasMaxLength(39);
        builder.Property(x => x.LastActive);
        builder.Property(x => x.Referer).HasMaxLength(500);
        builder.Property(x => x.Path).HasMaxLength(500);
        builder.Property(x => x.Country).HasMaxLength(100);
        builder.Property(x => x.Login);
        builder.Property(x => x.Platform).HasMaxLength(50);
        builder.Property(x => x.UserAgent).HasMaxLength(300);
        builder.Property(x => x.SessionID).IsRequired().HasMaxLength(50);
        builder.Property(x => x.TopicID);
        builder.Property(x => x.UserID);
        builder.Ignore(x => x.ActiveFlags);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("Active", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Forum>().WithMany().HasForeignKey(x => x.ForumID)
            .HasConstraintName(names.ForeignKey("Active", "Forum", "ForumID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Topic>().WithMany().HasForeignKey(x => x.TopicID)
            .HasConstraintName(names.ForeignKey("Active", "Topic", "TopicID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("Active", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);
    }
}
