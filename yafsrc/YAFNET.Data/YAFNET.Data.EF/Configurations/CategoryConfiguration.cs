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
/// The mapping of <see cref="Category"/> (table <c>Category</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class CategoryConfiguration(YafDbNames names) : IEntityTypeConfiguration<Category>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable(names.Table("Category"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Category"));

        builder.Property(x => x.ID).HasColumnName("CategoryID").ValueGeneratedOnAdd();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(128);
        builder.Property(x => x.SortOrder);
        builder.Property(x => x.CategoryImage).HasMaxLength(255);
        builder.Property(x => x.Flags).HasDefaultValue(1);
        builder.Ignore(x => x.CategoryFlags);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("Category", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.BoardID).HasDatabaseName(names.Index("Category", "BoardID", false));

        builder.HasIndex(x => x.Name).HasDatabaseName(names.Index("Category", "Name", false));

        builder.HasIndex(x => new { x.BoardID, x.Name }).HasDatabaseName(names.UniqueConstraint("Category", "BoardID", "Name")).IsUnique();
    }
}
