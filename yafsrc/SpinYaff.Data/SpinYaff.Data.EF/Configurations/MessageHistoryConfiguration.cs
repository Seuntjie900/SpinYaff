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
/// The mapping of <see cref="MessageHistory"/> (table <c>MessageHistory</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class MessageHistoryConfiguration(YafDbNames names) : IEntityTypeConfiguration<MessageHistory>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MessageHistory> builder)
    {
        builder.ToTable(names.Table("MessageHistory"), names.Schema);
        builder.HasKey(x => new { x.MessageID, x.Edited }).HasName(names.CompositePrimaryKey("MessageHistory"));

        builder.Property(x => x.MessageID).ValueGeneratedNever();
        builder.Property(x => x.Message).IsMaxText();
        builder.Property(x => x.IP).IsRequired().HasMaxLength(39);
        builder.Property(x => x.Edited);
        builder.Property(x => x.EditedBy);
        builder.Property(x => x.EditReason).HasMaxLength(100);
        builder.Property(x => x.IsModeratorChanged).HasDefaultValue(false);
        builder.Property(x => x.Flags).HasDefaultValue(23);

        builder.HasOne<Message>().WithMany().HasForeignKey(x => x.MessageID)
            .HasConstraintName(names.ForeignKey("MessageHistory", "Message", "MessageID"))
            .OnDelete(DeleteBehavior.NoAction);
    }
}
