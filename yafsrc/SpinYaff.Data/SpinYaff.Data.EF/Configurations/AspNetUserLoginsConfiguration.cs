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

using SpinYaff.Types.Models.Identity;

/// <summary>
/// The mapping of <see cref="AspNetUserLogins"/> (table <c>AspNetUserLogins</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class AspNetUserLoginsConfiguration(YafDbNames names) : IEntityTypeConfiguration<AspNetUserLogins>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AspNetUserLogins> builder)
    {
        builder.ToTable(names.Table("AspNetUserLogins"), names.Schema);
        builder.HasKey(x => new { x.UserId, x.LoginProvider, x.ProviderKey }).HasName(names.CompositePrimaryKey("AspNetUserLogins"));

        builder.Property(x => x.UserId).IsRequired().HasMaxLength(56);
        builder.Property(x => x.LoginProvider).IsRequired().HasMaxLength(128);
        builder.Property(x => x.ProviderKey).IsRequired().HasMaxLength(128);

        builder.HasOne<AspNetUsers>().WithMany().HasForeignKey(x => x.UserId)
            .HasConstraintName(names.ForeignKey("AspNetUserLogins", "AspNetUsers", "UserId"))
            .OnDelete(DeleteBehavior.Cascade);
    }
}
