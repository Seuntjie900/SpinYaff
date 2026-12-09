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
/// The mapping of <see cref="ExternalLink"/> (table <c>ExternalLink</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
internal sealed class ExternalLinkConfiguration(YafDbNames names) : IEntityTypeConfiguration<ExternalLink>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExternalLink> builder)
    {
        builder.ToTable(names.Table("ExternalLink"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("ExternalLink"));

        builder.Property(x => x.ID).HasColumnName("ExternalLinkID").ValueGeneratedOnAdd();
        builder.Property(x => x.BoardID);
        builder.Property(x => x.ExtensionName).IsRequired().HasMaxLength(64);
        builder.Property(x => x.EntityType).IsRequired().HasMaxLength(64);
        builder.Property(x => x.EntityKey).IsRequired().HasMaxLength(128);
        builder.Property(x => x.TopicID);
        builder.Property(x => x.AttachmentID);
        builder.Property(x => x.Created);
        builder.Ignore(x => x.Entity);

        builder.HasOne<Board>().WithMany().HasForeignKey(x => x.BoardID)
            .HasConstraintName(names.ForeignKey("ExternalLink", "Board", "BoardID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Topic>().WithMany().HasForeignKey(x => x.TopicID)
            .HasConstraintName(names.ForeignKey("ExternalLink", "Topic", "TopicID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Attachment>().WithMany().HasForeignKey(x => x.AttachmentID)
            .HasConstraintName(names.ForeignKey("ExternalLink", "Attachment", "AttachmentID"))
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.TopicID, names.Index("ExternalLink", "TopicID", false));

        builder.HasIndex(x => new { x.ExtensionName, x.EntityType, x.EntityKey, x.TopicID, x.AttachmentID }, names.NamedConstraint("UC_ExternalLink_Entity")).IsUnique();
    }
}
