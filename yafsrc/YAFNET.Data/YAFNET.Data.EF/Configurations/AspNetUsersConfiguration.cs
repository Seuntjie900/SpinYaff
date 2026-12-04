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

using YAF.Types.Models.Identity;

/// <summary>
/// The mapping of <see cref="AspNetUsers"/> (table <c>AspNetUsers</c>), generated from the OrmLite model definition (50-02).
/// </summary>
/// <param name="names">The names of the database objects.</param>
public sealed class AspNetUsersConfiguration(YafDbNames names) : IEntityTypeConfiguration<AspNetUsers>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AspNetUsers> builder)
    {
        builder.ToTable(names.Table("AspNetUsers"), names.Schema);
        builder.HasKey(x => x.Id).HasName(names.PrimaryKey("AspNetUsers"));

        builder.Property(x => x.Id).IsRequired().HasMaxLength(56);
        builder.Property(x => x.UserName).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(100);
        builder.Property(x => x.EmailConfirmed);
        builder.Property(x => x.PasswordHash).HasMaxLength(100);
        builder.Property(x => x.SecurityStamp).HasMaxLength(100);
        builder.Property(x => x.PhoneNumber).HasMaxLength(40);
        builder.Property(x => x.PhoneNumberConfirmed);
        builder.Property(x => x.TwoFactorEnabled);
        builder.Property(x => x.LockoutEndDateUtc);
        builder.Property(x => x.LockoutEnabled);
        builder.Property(x => x.AccessFailedCount);
        builder.Property(x => x.ApplicationId);
        builder.Property(x => x.MobileAlias).IsDefaultLengthText();
        builder.Property(x => x.IsAnonymous);
        builder.Property(x => x.LastActivityDate);
        builder.Property(x => x.MobilePIN).IsDefaultLengthText();
        builder.Property(x => x.LoweredEmail).IsDefaultLengthText();
        builder.Property(x => x.LoweredUserName).IsDefaultLengthText();
        builder.Property(x => x.IsApproved);
        builder.Property(x => x.IsLockedOut);
        builder.Property(x => x.CreateDate);
        builder.Property(x => x.LastLoginDate);
        builder.Property(x => x.LastPasswordChangedDate);
        builder.Property(x => x.LastLockoutDate);
        builder.Property(x => x.FailedPasswordAttemptCount);
        builder.Property(x => x.FailedPasswordAttemptWindowStart);
        builder.Property(x => x.FailedPasswordAnswerAttemptCount);
        builder.Property(x => x.FailedPasswordAnswerAttemptWindowStart);
        builder.Property(x => x.Comment).IsDefaultLengthText();
        builder.Property(x => x.Profile_Birthday);
        builder.Property(x => x.Profile_Blog).HasMaxLength(255);
        builder.Property(x => x.Profile_Gender);
        builder.Property(x => x.Profile_Homepage).HasMaxLength(255);
        builder.Property(x => x.Profile_Interests).HasMaxLength(4000);
        builder.Property(x => x.Profile_Location).HasMaxLength(255);
        builder.Property(x => x.Profile_Country).HasMaxLength(2);
        builder.Property(x => x.Profile_Region).HasMaxLength(255);
        builder.Property(x => x.Profile_City).HasMaxLength(255);
        builder.Property(x => x.Profile_Occupation).HasMaxLength(400);
        builder.Property(x => x.Profile_RealName).HasMaxLength(255);
        builder.Ignore(x => x.NormalizedUserName);
        builder.Ignore(x => x.NormalizedEmail);

        builder.HasIndex(x => x.UserName).HasDatabaseName(names.Index("AspNetUsers", "UserName", true)).IsUnique();
    }
}
