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
/// The mapping of <see cref="Draft"/> (table <c>Draft</c>): the drafts of new topics and replies (upstream YAF.NET
/// 368e55a89b).
/// </summary>
/// <param name="names">The names of the tables, keys and indexes.</param>
internal sealed class DraftConfiguration(YafDbNames names) : IEntityTypeConfiguration<Draft>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Draft> builder)
    {
        builder.ToTable(names.Table("Draft"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Draft"));

        builder.Property(x => x.ID).HasColumnName("DraftID").ValueGeneratedOnAdd();
        builder.Property(x => x.UserID);
        builder.Property(x => x.ForumID);
        builder.Property(x => x.TopicID);
        builder.Property(x => x.Subject).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(255);
        builder.Property(x => x.MessageText).HasColumnName("Message").IsMaxText();
        builder.Property(x => x.Updated);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("Draft", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Forum>().WithMany().HasForeignKey(x => x.ForumID)
            .HasConstraintName(names.ForeignKey("Draft", "Forum", "ForumID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Topic>().WithMany().HasForeignKey(x => x.TopicID)
            .HasConstraintName(names.ForeignKey("Draft", "Topic", "TopicID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.UserID, names.Index("Draft", "UserID", false));
    }
}
