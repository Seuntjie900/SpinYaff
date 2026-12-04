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
/// The mapping of <see cref="BannedIP"/> (table <c>BannedIP</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class BannedIPConfiguration(YafDbNames names) : IEntityTypeConfiguration<BannedIP>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<BannedIP> builder)
    {
        builder.ToTable(names.Table("BannedIP"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("BannedIP"));

        builder.Property(x => x.ID).ValueGeneratedOnAdd();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.Mask).IsRequired().HasMaxLength(56);
        builder.Property(x => x.Since);
        builder.Property(x => x.Reason).HasMaxLength(128);
        builder.Property(x => x.UserID);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("BannedIP", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.BoardID, x.Mask }).HasDatabaseName(names.UniqueConstraint("BannedIP", "BoardID", "Mask")).IsUnique();
    }
}
