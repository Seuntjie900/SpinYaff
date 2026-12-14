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
/// The mapping of <see cref="CannedReply"/> (table <c>CannedReply</c>): the canned replies the moderators of a board
/// share (upstream YAF.NET 067b7de12a).
/// </summary>
/// <param name="names">The names of the tables, keys and indexes.</param>
internal sealed class CannedReplyConfiguration(YafDbNames names) : IEntityTypeConfiguration<CannedReply>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CannedReply> builder)
    {
        builder.ToTable(names.Table("CannedReply"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("CannedReply"));

        builder.Property(x => x.ID).HasColumnName("CannedReplyID").ValueGeneratedOnAdd();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.Title).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Text).HasMaxLength(4000).IsRequired();

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("CannedReply", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.BoardID, names.Index("CannedReply", "BoardID", false));
    }
}
