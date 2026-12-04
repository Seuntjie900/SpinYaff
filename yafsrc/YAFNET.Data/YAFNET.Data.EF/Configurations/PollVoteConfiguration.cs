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
/// The mapping of <see cref="PollVote"/> (table <c>PollVote</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class PollVoteConfiguration(YafDbNames names) : IEntityTypeConfiguration<PollVote>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PollVote> builder)
    {
        builder.ToTable(names.Table("PollVote"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("PollVote"));

        builder.Property(x => x.ID).HasColumnName("PollVoteID").ValueGeneratedOnAdd();
        builder.Property(x => x.PollID);
        builder.Property(x => x.UserID);
        builder.Property(x => x.ChoiceID);

        builder.HasOne<Poll>().WithMany().HasForeignKey(x => x.PollID)
            .HasConstraintName(names.ForeignKey("PollVote", "Poll", "PollID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.PollID).HasDatabaseName(names.Index("PollVote", "PollID", false));

        builder.HasIndex(x => x.UserID).HasDatabaseName(names.Index("PollVote", "UserID", false));
    }
}
