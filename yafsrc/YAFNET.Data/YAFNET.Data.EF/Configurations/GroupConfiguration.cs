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

namespace YAF.Data.EF.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using YAF.Types.Models;

/// <summary>
/// The mapping of <see cref="Group"/> (table <c>Group</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class GroupConfiguration(YafDbNames names) : IEntityTypeConfiguration<Group>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Group> builder)
    {
        builder.ToTable(names.Table("Group"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Group"));

        builder.Property(x => x.ID).HasColumnName("GroupID").ValueGeneratedOnAdd();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(255);
        builder.Property(x => x.Flags).HasDefaultValue(0);
        builder.Property(x => x.Style).HasMaxLength(255);
        builder.Property(x => x.SortOrder).HasDefaultValue((short)0);
        builder.Property(x => x.Description).HasMaxLength(128);
        builder.Property(x => x.UsrSigChars).HasDefaultValue(0);
        builder.Property(x => x.UsrSigBBCodes).HasMaxLength(255);
        builder.Property(x => x.UsrAlbums).HasDefaultValue(0);
        builder.Property(x => x.UsrAlbumImages).HasDefaultValue(0);
        builder.Ignore(x => x.GroupFlags);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("Group", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.Style).HasDatabaseName(names.Index("Group", "Style", false));

        builder.HasIndex(x => x.SortOrder).HasDatabaseName(names.Index("Group", "SortOrder", false));

        builder.HasIndex(x => new { x.BoardID, x.Name }).HasDatabaseName(names.UniqueConstraint("Group", "BoardID", "Name")).IsUnique();
    }
}
