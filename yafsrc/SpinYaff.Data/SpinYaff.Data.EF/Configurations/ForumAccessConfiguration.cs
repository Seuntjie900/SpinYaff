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
/// The mapping of <see cref="ForumAccess"/> (table <c>ForumAccess</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class ForumAccessConfiguration(YafDbNames names) : IEntityTypeConfiguration<ForumAccess>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ForumAccess> builder)
    {
        builder.ToTable(names.Table("ForumAccess"), names.Schema);
        builder.HasKey(x => new { x.GroupID, x.ForumID }).HasName(names.CompositePrimaryKey("ForumAccess"));

        builder.Property(x => x.GroupID).ValueGeneratedNever();
        builder.Property(x => x.ForumID).ValueGeneratedNever();
        builder.Property(x => x.AccessMaskID);

        builder.HasOne<Group>().WithMany().HasForeignKey(x => x.GroupID)
            .HasConstraintName(names.ForeignKey("ForumAccess", "Group", "GroupID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Forum>().WithMany().HasForeignKey(x => x.ForumID)
            .HasConstraintName(names.ForeignKey("ForumAccess", "Forum", "ForumID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<AccessMask>().WithMany().HasForeignKey(x => x.AccessMaskID)
            .HasConstraintName(names.ForeignKey("ForumAccess", "AccessMask", "AccessMaskID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.ForumID, names.Index("ForumAccess", "ForumID", false));
    }
}
