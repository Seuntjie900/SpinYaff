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
/// The mapping of <see cref="Attachment"/> (table <c>Attachment</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class AttachmentConfiguration(YafDbNames names) : IEntityTypeConfiguration<Attachment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable(names.Table("Attachment"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("Attachment"));

        builder.Property(x => x.ID).HasColumnName("AttachmentID").ValueGeneratedOnAdd();
        builder.Property(x => x.MessageID);
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(255);
        builder.Property(x => x.Bytes);
        builder.Property(x => x.UserID).HasDefaultValue(0);
        builder.Property(x => x.ContentType).IsMaxText();
        builder.Property(x => x.Downloads);
        builder.Property(x => x.FileData);
        builder.Ignore(x => x.Selected);

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserID)
            .HasConstraintName(names.ForeignKey("Attachment", "User", "UserID"))
            .OnDelete(DeleteBehavior.NoAction);

        // the attachments of a user and of a post (upstream b2507db91c)
        builder.HasIndex(x => x.UserID, names.Index("Attachment", "UserID", false));

        builder.HasIndex(x => x.MessageID, names.Index("Attachment", "MessageID", false));
    }
}
