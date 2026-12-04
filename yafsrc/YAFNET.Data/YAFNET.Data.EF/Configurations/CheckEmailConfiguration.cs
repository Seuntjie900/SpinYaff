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
/// The mapping of <see cref="CheckEmail"/> (table <c>CheckEmail</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class CheckEmailConfiguration(YafDbNames names) : IEntityTypeConfiguration<CheckEmail>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CheckEmail> builder)
    {
        builder.ToTable(names.Table("CheckEmail"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("CheckEmail"));

        builder.Property(x => x.ID).HasColumnName("CheckEmailID").ValueGeneratedOnAdd();
        builder.Property(x => x.UserID);
        builder.Property(x => x.Email).HasMaxLength(255);
        builder.Property(x => x.Created);
        builder.Property(x => x.Hash).IsRequired().HasMaxLength(255);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("CheckEmail", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.Hash).HasDatabaseName(names.Index("CheckEmail", "Hash", false));

        builder.HasIndex(x => new { x.Hash }).HasDatabaseName(names.UniqueConstraint("CheckEmail", "Hash")).IsUnique();
    }
}
