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

namespace SpinYaff.Data.EF.Sqlite;

using Microsoft.EntityFrameworkCore;

/// <summary>
/// The design-time options of an extension context (50-15): the migrations of an extension are generated with SQLite,
/// without a database server, and run on every provider (see <see cref="YafExtensionMigration"/>). The extension has a
/// design-time factory:
/// <code>
/// internal class ChatDesignTimeFactory : IDesignTimeDbContextFactory&lt;ChatDbContext&gt;
/// {
///     public ChatDbContext CreateDbContext(string[] args) =&gt; new(SqliteYafDesignTime.CreateOptions&lt;ChatDbContext&gt;("Chat"));
/// }
/// </code>
/// and references <c>Microsoft.EntityFrameworkCore.Design</c> and this assembly with <c>PrivateAssets="all"</c>. Generate
/// a migration with <c>dotnet ef migrations add &lt;Name&gt; -p &lt;extension project&gt; -s &lt;extension project&gt;</c>,
/// then change its base class to <see cref="YafExtensionMigration"/>.
/// </summary>
public static class SqliteYafDesignTime
{
    /// <summary>
    /// Creates the design-time options of an extension context: the model with the placeholder qualifier, so the
    /// migrations hold no literal qualifier.
    /// </summary>
    /// <typeparam name="TContext">The context.</typeparam>
    /// <param name="extensionName">The name of the extension (<c>IForumExtension.Name</c>).</param>
    /// <returns>The options.</returns>
    public static DbContextOptions<TContext> CreateOptions<TContext>(string extensionName)
        where TContext : YafExtensionDbContext
    {
        return YafExtensionDesignTime.CreateOptions<TContext>(
            new SqliteYafDbProvider(SqliteYafDbProvider.MicrosoftDataSqlite),
            extensionName,
            "Data Source=:memory:");
    }
}
