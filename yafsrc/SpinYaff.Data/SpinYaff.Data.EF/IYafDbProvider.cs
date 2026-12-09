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

namespace SpinYaff.Data.EF;

using Microsoft.EntityFrameworkCore;

/// <summary>
/// A database provider of the EF data layer (50-05): registered by the provider assembly
/// (<c>SpinYaff.Data.EF.PostgreSQL</c>, ...) and selected by <c>BoardConfiguration.ConnectionProviderName</c>.
/// </summary>
public interface IYafDbProvider
{
    /// <summary>
    /// Gets the provider name: the value of <c>BoardConfiguration.ConnectionProviderName</c> it serves (the same names
    /// the OrmLite providers use).
    /// </summary>
    string ProviderName { get; }

    /// <summary>
    /// Creates the names of the database objects for the qualifier and schema.
    /// </summary>
    /// <param name="qualifier">The object qualifier.</param>
    /// <param name="schema">The schema.</param>
    /// <returns>The names.</returns>
    YafDbNames CreateNames(string qualifier, string schema);

    /// <summary>
    /// Configures the EF provider (<c>UseNpgsql</c>, ...) on the options.
    /// </summary>
    /// <param name="options">The options builder.</param>
    /// <param name="connectionString">The connection string.</param>
    /// <param name="names">The names (for the migrations history table).</param>
    /// <param name="commandTimeout">The command timeout in seconds, <see langword="null"/> for the default.</param>
    void Configure(DbContextOptionsBuilder options, string connectionString, YafDbNames names, int? commandTimeout);

    /// <summary>
    /// Applies the provider conventions to the model (column types of the text columns and dates, key generation).
    /// Called at the end of <c>OnModelCreating</c>.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    void ConfigureModel(ModelBuilder modelBuilder);

    /// <summary>
    /// The query whether a table exists (<c>TableExists</c>): one row, one column <c>Value</c>, the number of tables
    /// with the name (0 or 1).
    /// </summary>
    /// <param name="table">The table name.</param>
    /// <param name="schema">The schema, <see langword="null"/> for the default schema.</param>
    /// <returns>The query.</returns>
    System.FormattableString TableExistsQuery(string table, string schema);

    /// <summary>
    /// Gets the SQL of the full-text search of the database (50-11), <see langword="null"/> when the provider has none.
    /// </summary>
    IYafFullTextSearchSql FullTextSearch { get; }

    /// <summary>
    /// Gets the statements of the database tools of the host admin (50-12), <see langword="null"/> when the provider has none.
    /// </summary>
    IYafMaintenanceSql Maintenance { get; }

    /// <summary>
    /// Prepares the database once per start, before the first context of the forum is created (e.g. the WAL journal
    /// mode of SQLite, 50-14). The provider handles its own errors: the start goes on.
    /// </summary>
    /// <param name="connectionString">The configured connection string.</param>
    void Initialize(string connectionString)
    {
        // nothing to prepare
    }
}
