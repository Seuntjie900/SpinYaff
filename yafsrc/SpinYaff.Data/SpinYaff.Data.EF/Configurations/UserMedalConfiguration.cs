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
/// The mapping of <see cref="UserMedal"/> (table <c>UserMedal</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class UserMedalConfiguration(YafDbNames names) : IEntityTypeConfiguration<UserMedal>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<UserMedal> builder)
    {
        builder.ToTable(names.Table("UserMedal"), names.Schema);
        builder.HasKey(x => new { x.MedalID, x.UserID }).HasName(names.CompositePrimaryKey("UserMedal"));

        builder.Property(x => x.UserID).ValueGeneratedNever();
        builder.Property(x => x.MedalID).ValueGeneratedNever();
        builder.Property(x => x.Message).HasMaxLength(100);
        builder.Property(x => x.Hide).HasDefaultValue(false);
        builder.Property(x => x.SortOrder).HasDefaultValue(255);
        builder.Property(x => x.DateAwarded);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("UserMedal", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Medal>().WithMany().HasForeignKey(x => x.MedalID)
            .HasConstraintName(names.ForeignKey("UserMedal", "Medal", "MedalID"))
            .OnDelete(DeleteBehavior.NoAction);
    }
}
