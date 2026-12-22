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
/// The mapping of <see cref="PrivateMessage"/> (table <c>PrivateMessage</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class PrivateMessageConfiguration(YafDbNames names) : IEntityTypeConfiguration<PrivateMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PrivateMessage> builder)
    {
        builder.ToTable(names.Table("PrivateMessage"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("PrivateMessage"));

        builder.Property(x => x.ID).HasColumnName("PMessageID").ValueGeneratedOnAdd();
        builder.Property(x => x.FromUserId);
        builder.Property(x => x.ToUserId);
        builder.Property(x => x.Created);
        builder.Property(x => x.Body).IsMaxText();
        builder.Property(x => x.Flags).HasDefaultValue(23);
        builder.Ignore(x => x.PrivateMessageFlags);
        builder.Ignore(x => x.DateTime);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.FromUserId)
            .HasConstraintName(names.ForeignKey("PrivateMessage", "User", "FromUserId"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ToUserId)
            .HasConstraintName(names.ForeignKey("PrivateMessage", "User", "ToUserId"))
            .OnDelete(DeleteBehavior.NoAction);

        // the private messages of a user (upstream b2507db91c)
        builder.HasIndex(x => x.FromUserId, names.Index("PrivateMessage", "FromUserId", false));

        builder.HasIndex(x => x.ToUserId, names.Index("PrivateMessage", "ToUserId", false));
    }
}
