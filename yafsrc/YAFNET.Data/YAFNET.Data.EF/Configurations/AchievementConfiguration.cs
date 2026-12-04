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
/// The mapping of <see cref="Achievement"/> (table <c>Achievement</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class AchievementConfiguration(YafDbNames names) : IEntityTypeConfiguration<Achievement>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Achievement> builder)
    {
        builder.ToTable(names.Table("Achievement"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Achievement"));

        builder.Property(x => x.BoardID);
        builder.Property(x => x.ID).HasColumnName("AchievementID").ValueGeneratedOnAdd();
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(255);
        builder.Property(x => x.TextKey).HasMaxLength(50);
        builder.Property(x => x.Icon).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Type);
        builder.Property(x => x.Threshold);
        builder.Property(x => x.ExtraType);
        builder.Property(x => x.ExtraThreshold);
        builder.Property(x => x.Points).HasDefaultValue(0);
        builder.Property(x => x.Rarity).HasDefaultValue(0);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Ignore(x => x.AchievementType);
        builder.Ignore(x => x.AchievementRarity);
        builder.Ignore(x => x.AchievementExtraType);
        builder.Ignore(x => x.HasExtraGoal);

        builder.HasIndex(x => x.BoardID).HasDatabaseName(names.Index("Achievement", "BoardID", false));
    }
}
