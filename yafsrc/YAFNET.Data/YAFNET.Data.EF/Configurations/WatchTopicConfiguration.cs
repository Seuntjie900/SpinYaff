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
/// The mapping of <see cref="WatchTopic"/> (table <c>WatchTopic</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class WatchTopicConfiguration(YafDbNames names) : IEntityTypeConfiguration<WatchTopic>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<WatchTopic> builder)
    {
        builder.ToTable(names.Table("WatchTopic"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("WatchTopic"));

        builder.Property(x => x.ID).HasColumnName("WatchTopicID").ValueGeneratedOnAdd();
        builder.Property(x => x.TopicID);
        builder.Property(x => x.UserID);
        builder.Property(x => x.Created);
        builder.Ignore(x => x.Selected);

        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicID)
            .HasConstraintName(names.ForeignKey("WatchTopic", "Topic", "TopicID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("WatchTopic", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.TopicID, x.UserID }).HasDatabaseName(names.UniqueConstraint("WatchTopic", "TopicID", "UserID")).IsUnique();
    }
}
