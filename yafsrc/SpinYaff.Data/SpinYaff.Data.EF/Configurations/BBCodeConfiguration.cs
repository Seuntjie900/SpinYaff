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
/// The mapping of <see cref="BBCode"/> (table <c>BBCode</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class BBCodeConfiguration(YafDbNames names) : IEntityTypeConfiguration<BBCode>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<BBCode> builder)
    {
        builder.ToTable(names.Table("BBCode"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("BBCode"));

        builder.Property(x => x.ID).HasColumnName("BBCodeID").ValueGeneratedOnAdd();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(255);
        builder.Property(x => x.Description).HasMaxLength(4000);
        builder.Property(x => x.OnClickJS).HasMaxLength(1000);
        builder.Property(x => x.DisplayJS).IsMaxText();
        builder.Property(x => x.EditJS).IsMaxText();
        builder.Property(x => x.DisplayCSS).IsMaxText();
        builder.Property(x => x.SearchRegex).IsMaxText();
        builder.Property(x => x.ReplaceRegex).IsMaxText();
        builder.Property(x => x.Variables).HasMaxLength(1000);
        builder.Property(x => x.UseModule);
        builder.Property(x => x.UseToolbar);
        builder.Property(x => x.ModuleClass).HasMaxLength(255);
        builder.Property(x => x.ExecOrder);
        builder.Ignore(x => x.Selected);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("BBCode", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);
    }
}
