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
/// The mapping of <see cref="SettingsChange"/> (table <c>SettingsChange</c>): a setting a save changed, with the value
/// before and after (upstream YAF.NET b865506df9).
/// </summary>
/// <param name="names">The names of the tables, keys and indexes.</param>
internal sealed class SettingsChangeConfiguration(YafDbNames names) : IEntityTypeConfiguration<SettingsChange>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SettingsChange> builder)
    {
        builder.ToTable(names.Table("SettingsChange"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("SettingsChange"));

        builder.Property(x => x.ID).HasColumnName("SettingsChangeID").ValueGeneratedOnAdd();
        builder.Property(x => x.SettingsVersionID);
        builder.Property(x => x.Name).HasMaxLength(255).IsRequired();
        builder.Property(x => x.IsBoard);
        builder.Property(x => x.OldValue).IsMaxText();
        builder.Property(x => x.NewValue).IsMaxText();

        builder.HasOne<SettingsVersion>().WithMany().HasForeignKey(x => x.SettingsVersionID)
            .HasConstraintName(names.ForeignKey("SettingsChange", "SettingsVersion", "SettingsVersionID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.SettingsVersionID, names.Index("SettingsChange", "SettingsVersionID", false));
    }
}
