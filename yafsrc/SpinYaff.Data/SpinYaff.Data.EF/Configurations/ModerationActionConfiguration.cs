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
/// The mapping of <see cref="ModerationAction"/> (table <c>ModerationAction</c>): the moderation log with the appeals
/// of the members (upstream YAF.NET d143930f7e). The moderator and the member may be gone (no foreign keys to the users).
/// </summary>
/// <param name="names">The names of the tables, keys and indexes.</param>
internal sealed class ModerationActionConfiguration(YafDbNames names) : IEntityTypeConfiguration<ModerationAction>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ModerationAction> builder)
    {
        builder.ToTable(names.Table("ModerationAction"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("ModerationAction"));

        builder.Property(x => x.ID).HasColumnName("ModerationActionID").ValueGeneratedOnAdd();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.Action);
        builder.Property(x => x.ModeratorID);
        builder.Property(x => x.UserID);
        builder.Property(x => x.ForumID);
        builder.Property(x => x.TopicID);
        builder.Property(x => x.MessageID);
        builder.Property(x => x.ItemID);
        builder.Property(x => x.Subject).HasMaxLength(255);
        builder.Property(x => x.Reason).HasMaxLength(255);
        builder.Property(x => x.Details).HasMaxLength(255);
        builder.Property(x => x.Created);
        builder.Property(x => x.AppealStatus).HasDefaultValue(0);
        builder.Property(x => x.AppealText).HasMaxLength(1000);
        builder.Property(x => x.Appealed);
        builder.Property(x => x.DecidedBy);
        builder.Property(x => x.Decided);
        builder.Property(x => x.Answer).HasMaxLength(1000);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("ModerationAction", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.BoardID, names.Index("ModerationAction", "BoardID", false));

        builder.HasIndex(x => x.UserID, names.Index("ModerationAction", "UserID", false));
    }
}
