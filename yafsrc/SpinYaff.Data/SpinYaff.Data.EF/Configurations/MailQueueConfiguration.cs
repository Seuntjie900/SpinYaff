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
/// The mapping of <see cref="MailQueue"/> (table <c>MailQueue</c>): every mail of the forum waits here until the
/// background task sends it (upstream YAF.NET ae02dfc2ee).
/// </summary>
/// <param name="names">The names of the tables, keys and indexes.</param>
internal sealed class MailQueueConfiguration(YafDbNames names) : IEntityTypeConfiguration<MailQueue>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MailQueue> builder)
    {
        builder.ToTable(names.Table("MailQueue"), names.Schema);
        builder.HasKey(x => x.ID).HasName(names.PrimaryKey("MailQueue"));

        builder.Property(x => x.ID).HasColumnName("MailQueueID").ValueGeneratedOnAdd();
        builder.Property(x => x.Created);
        builder.Property(x => x.Status).HasDefaultValue(0);
        builder.Property(x => x.NextAttempt);
        builder.Property(x => x.LockedUntil);
        builder.Property(x => x.Tries).HasDefaultValue(0);
        builder.Property(x => x.ToEmail).IsRequired().HasMaxLength(255);
        builder.Property(x => x.Subject).HasMaxLength(255);
        builder.Property(x => x.Message).IsMaxText();
        builder.Property(x => x.LastError).HasMaxLength(1000);
        builder.Property(x => x.SentOn);
        builder.Ignore(x => x.QueueStatus);

        builder.HasIndex(x => x.Status, names.Index("MailQueue", "Status", false));
        builder.HasIndex(x => x.NextAttempt, names.Index("MailQueue", "NextAttempt", false));
    }
}
