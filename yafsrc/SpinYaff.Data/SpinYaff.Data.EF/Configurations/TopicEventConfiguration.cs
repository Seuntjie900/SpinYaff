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
/// The mapping of <see cref="TopicEvent"/> (table <c>TopicEvent</c>): the event of a topic, one per topic (upstream
/// YAF.NET 84ebda62ac).
/// </summary>
/// <param name="names">The names of the tables, keys and indexes.</param>
internal sealed class TopicEventConfiguration(YafDbNames names) : IEntityTypeConfiguration<TopicEvent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TopicEvent> builder)
    {
        builder.ToTable(names.Table("TopicEvent"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("TopicEvent"));

        builder.Property(x => x.ID).HasColumnName("TopicEventID").ValueGeneratedOnAdd();
        builder.Property(x => x.TopicID);
        builder.Property(x => x.StartDate);
        builder.Property(x => x.EndDate);
        builder.Property(x => x.AllDay).HasDefaultValue(false);
        builder.Property(x => x.Location).HasMaxLength(255);

        builder.HasOne<Topic>().WithMany().HasForeignKey(x => x.TopicID)
            .HasConstraintName(names.ForeignKey("TopicEvent", "Topic", "TopicID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.TopicID, names.Index("TopicEvent", "TopicID", true)).IsUnique();
        builder.HasIndex(x => x.StartDate, names.Index("TopicEvent", "StartDate", false));
    }
}
