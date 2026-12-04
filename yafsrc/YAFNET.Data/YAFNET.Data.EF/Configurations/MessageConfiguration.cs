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
/// The mapping of <see cref="Message"/> (table <c>Message</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class MessageConfiguration(YafDbNames names) : IEntityTypeConfiguration<Message>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable(names.Table("Message"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Message"));

        builder.Property(x => x.ID).HasColumnName("MessageID").ValueGeneratedOnAdd();
        builder.Property(x => x.TopicID);
        builder.Property(x => x.ReplyTo);
        builder.Property(x => x.Position);
        builder.Property(x => x.Indent);
        builder.Property(x => x.UserID);
        builder.Property(x => x.UserName).HasMaxLength(255);
        builder.Property(x => x.Posted);
        builder.Property(x => x.MessageText).HasColumnName("Message").IsMaxText();
        builder.Property(x => x.IP).IsRequired().HasMaxLength(39);
        builder.Property(x => x.Edited);
        builder.Property(x => x.Flags).HasDefaultValue(23);
        builder.Property(x => x.EditReason).HasMaxLength(100);
        builder.Property(x => x.IsModeratorChanged).HasDefaultValue(false);
        builder.Property(x => x.DeleteReason).HasMaxLength(100);
        builder.Property(x => x.EditedBy);
        builder.Property(x => x.ExternalMessageId).HasMaxLength(255);
        builder.Property(x => x.UserDisplayName).HasMaxLength(255);
        builder.Ignore(x => x.TopicName);
        builder.Ignore(x => x.MessageFlags);
        builder.Ignore(x => x.Signature);
        builder.Ignore(x => x.AnswerMessageId);

        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicID)
            .HasConstraintName(names.ForeignKey("Message", "Topic", "TopicID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("Message", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.TopicID).HasDatabaseName(names.Index("Message", "TopicID", false));

        builder.HasIndex(x => x.UserID).HasDatabaseName(names.Index("Message", "UserID", false));

        builder.HasIndex(x => x.Flags).HasDatabaseName(names.Index("Message", "Flags", false));
    }
}
