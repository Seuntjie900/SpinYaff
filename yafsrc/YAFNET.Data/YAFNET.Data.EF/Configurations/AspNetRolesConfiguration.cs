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

using YAF.Types.Models.Identity;

/// <summary>
/// The mapping of <see cref="AspNetRoles"/> (table <c>AspNetRoles</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class AspNetRolesConfiguration(YafDbNames names) : IEntityTypeConfiguration<AspNetRoles>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AspNetRoles> builder)
    {
        builder.ToTable(names.Table("AspNetRoles"), names.Schema);
        builder.HasKey(x => x.Id).HasName(names.PrimaryKey("AspNetRoles"));

        builder.Property(x => x.Id).HasMaxLength(56);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(50);
        builder.Ignore(x => x.NormalizedName);

        builder.HasIndex(x => x.Name).HasDatabaseName(names.Index("AspNetRoles", "Name", true)).IsUnique();
    }
}
