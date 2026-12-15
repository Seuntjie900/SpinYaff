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
/// The mapping of <see cref="ProfileDefinition"/> (table <c>ProfileDefinition</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class ProfileDefinitionConfiguration(YafDbNames names) : IEntityTypeConfiguration<ProfileDefinition>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ProfileDefinition> builder)
    {
        builder.ToTable(names.Table("ProfileDefinition"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("ProfileDefinition"));

        builder.Property(x => x.ID).HasColumnName("ProfileDefinitionID").ValueGeneratedOnAdd();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.Name).IsRequired().IsDefaultLengthText();
        builder.Property(x => x.DataType).IsRequired().IsDefaultLengthText();
        builder.Property(x => x.DefaultValue).IsRequired().IsDefaultLengthText();
        builder.Property(x => x.Required);
        builder.Property(x => x.Length);
        builder.Property(x => x.ShowInUserInfo).HasDefaultValue(false);
        builder.Property(x => x.ShowOnRegisterPage).HasDefaultValue(false);
        builder.Property(x => x.ViewPermission).HasDefaultValue(2);
        builder.Ignore(x => x.Value);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("ProfileDefinition", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.ID }, names.UniqueConstraint("ProfileDefinition", "ID")).IsUnique();
    }
}
