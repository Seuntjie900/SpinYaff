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
/// The mapping of <see cref="DeviceSubscription"/> (table <c>DeviceSubscription</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class DeviceSubscriptionConfiguration(YafDbNames names) : IEntityTypeConfiguration<DeviceSubscription>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DeviceSubscription> builder)
    {
        builder.ToTable(names.Table("DeviceSubscription"), names.Schema);
        builder.HasKey(x => new { x.UserID, x.Device }).HasName(names.PrimaryKey("DeviceSubscription"));

        builder.Property(x => x.Device).IsRequired().IsDefaultLengthText();
        builder.Property(x => x.UserAgent).IsRequired().IsDefaultLengthText();
        builder.Property(x => x.UserID).ValueGeneratedNever();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.EndPoint).IsRequired().IsMaxText();
        builder.Property(x => x.P256dh).IsRequired().IsDefaultLengthText();
        builder.Property(x => x.Auth).IsRequired().IsDefaultLengthText();

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("DeviceSubscription", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("DeviceSubscription", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.UserID).HasDatabaseName(names.Index("DeviceSubscription", "UserID", false));

        builder.HasIndex(x => x.BoardID).HasDatabaseName(names.Index("DeviceSubscription", "BoardID", false));
    }
}
