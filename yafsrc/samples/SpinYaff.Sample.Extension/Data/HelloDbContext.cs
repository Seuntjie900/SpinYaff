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

namespace Sample.HelloExtension.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using SpinYaff.Data.EF;
using SpinYaff.Data.EF.Sqlite;
using SpinYaff.Types.Models;

/// <summary>
/// The tables of the extension (50-15): <c>yaf_Hello_Greeting</c>, with its own migrations (<c>Data/Migrations</c>)
/// and the forum's <c>User</c> table to join (read-only, the forum owns it). Created with
/// <c>IYafExtensionDbContextFactory&lt;HelloDbContext&gt;</c>.
/// </summary>
/// <param name="options">The options.</param>
public sealed class HelloDbContext(DbContextOptions<HelloDbContext> options) : YafExtensionDbContext(options)
{
    /// <summary>
    /// Gets the greetings.
    /// </summary>
    public DbSet<Greeting> Greetings => this.Set<Greeting>();

    /// <summary>
    /// Gets the members of the forum (read-only).
    /// </summary>
    public DbSet<User> Users => this.Set<User>();

    /// <inheritdoc />
    protected override void OnExtensionModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Greeting>(
            greeting =>
            {
                greeting.ToTable("Greeting");
                greeting.HasKey(g => g.ID);
                greeting.Property(g => g.Text).HasMaxLength(255).IsRequired();
                greeting.HasIndex(g => new { g.BoardID, g.Created });

                // the greetings of a member go when the member is deleted
                greeting.HasOne<User>().WithMany().HasForeignKey(g => g.UserID).OnDelete(DeleteBehavior.Cascade);
            });
    }
}

/// <summary>
/// The context of <c>dotnet ef migrations add</c> (the migrations run on every provider, see
/// <see cref="YafExtensionMigration"/>):
/// <code>
/// dotnet ef migrations add &lt;Name&gt; -p samples/SpinYaff.Sample.Extension -s samples/SpinYaff.Sample.Extension -o Data/Migrations
/// </code>
/// Then change the base class of the new migration to <see cref="YafExtensionMigration"/>.
/// </summary>
internal sealed class HelloDesignTimeFactory : IDesignTimeDbContextFactory<HelloDbContext>
{
    /// <inheritdoc />
    public HelloDbContext CreateDbContext(string[] args)
    {
        return new HelloDbContext(
            SqliteYafDesignTime.CreateOptions<HelloDbContext>(HelloExtension.ExtensionName));
    }
}
