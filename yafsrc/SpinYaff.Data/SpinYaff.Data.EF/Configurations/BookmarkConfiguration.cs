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
/// The mapping of <see cref="Bookmark"/> (table <c>Bookmark</c>): the bookmarked posts of the members (upstream
/// YAF.NET 25432c704c). A member bookmarks a post once.
/// </summary>
/// <param name="names">The names of the tables, keys and indexes.</param>
internal sealed class BookmarkConfiguration(YafDbNames names) : IEntityTypeConfiguration<Bookmark>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Bookmark> builder)
    {
        builder.ToTable(names.Table("Bookmark"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Bookmark"));

        builder.Property(x => x.ID).HasColumnName("BookmarkID").ValueGeneratedOnAdd();
        builder.Property(x => x.UserID);
        builder.Property(x => x.MessageID);
        builder.Property(x => x.Note).HasMaxLength(255);
        builder.Property(x => x.Created);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("Bookmark", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Message>().WithMany().HasForeignKey(x => x.MessageID)
            .HasConstraintName(names.ForeignKey("Bookmark", "Message", "MessageID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.MessageID, names.Index("Bookmark", "MessageID", false));

        builder.HasIndex(x => new { x.UserID, x.MessageID }, names.UniqueConstraint("Bookmark", "UserID", "MessageID")).IsUnique();
    }
}
