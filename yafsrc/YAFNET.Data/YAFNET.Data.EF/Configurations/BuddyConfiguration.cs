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
/// The mapping of <see cref="Buddy"/> (table <c>Buddy</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class BuddyConfiguration(YafDbNames names) : IEntityTypeConfiguration<Buddy>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Buddy> builder)
    {
        builder.ToTable(names.Table("Buddy"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Buddy"));

        builder.Property(x => x.ID).ValueGeneratedOnAdd();
        builder.Property(x => x.FromUserID);
        builder.Property(x => x.ToUserID);
        builder.Property(x => x.Approved);
        builder.Property(x => x.Requested);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.FromUserID)
            .HasConstraintName(names.ForeignKey("Buddy", "User", "FromUserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.FromUserID).HasDatabaseName(names.Index("Buddy", "FromUserID", false));

        builder.HasIndex(x => x.ToUserID).HasDatabaseName(names.Index("Buddy", "ToUserID", false));

        builder.HasIndex(x => new { x.FromUserID, x.ToUserID }).HasDatabaseName(names.UniqueConstraint("Buddy", "FromUserID", "ToUserID")).IsUnique();
    }
}
