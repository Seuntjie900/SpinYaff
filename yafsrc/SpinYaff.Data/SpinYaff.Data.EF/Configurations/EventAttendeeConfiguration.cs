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
/// The mapping of <see cref="EventAttendee"/> (table <c>EventAttendee</c>): the members who go to an event ("I'm
/// going"), once per member (upstream YAF.NET 84ebda62ac).
/// </summary>
/// <param name="names">The names of the tables, keys and indexes.</param>
internal sealed class EventAttendeeConfiguration(YafDbNames names) : IEntityTypeConfiguration<EventAttendee>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EventAttendee> builder)
    {
        builder.ToTable(names.Table("EventAttendee"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("EventAttendee"));

        builder.Property(x => x.ID).HasColumnName("EventAttendeeID").ValueGeneratedOnAdd();
        builder.Property(x => x.TopicEventID);
        builder.Property(x => x.UserID);
        builder.Property(x => x.Created);

        builder.HasOne<TopicEvent>().WithMany().HasForeignKey(x => x.TopicEventID)
            .HasConstraintName(names.ForeignKey("EventAttendee", "TopicEvent", "TopicEventID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("EventAttendee", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.UserID, names.Index("EventAttendee", "UserID", false));
        builder.HasIndex(x => new { x.TopicEventID, x.UserID }, names.UniqueConstraint("EventAttendee", "TopicEventID", "UserID")).IsUnique();
    }
}
