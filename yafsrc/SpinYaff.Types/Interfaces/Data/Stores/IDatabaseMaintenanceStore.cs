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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System.Threading.Tasks;

using SpinYaff.Types.Objects;

/// <summary>
/// The database tools of the host admin (Admin > ReIndex, Admin > RunSql, the version and size on the admin pages,
/// 50-12): statements of the database server, not of the forum model. Each engine runs them on its own connection.
/// </summary>
internal interface IDatabaseMaintenanceStore
{
    /// <summary>
    /// Gets the name of the database server (for example <c>PostgreSQL</c>).
    /// </summary>
    string ServerName { get; }

    /// <summary>
    /// Gets a value indicating whether the database has a recovery mode (SQL Server).
    /// </summary>
    bool SupportsRecoveryMode { get; }

    /// <summary>
    /// The version of the database server, starting with its name.
    /// </summary>
    /// <returns>The version.</returns>
    Task<string> GetVersionAsync();

    /// <summary>
    /// The size of the database in MB.
    /// </summary>
    /// <returns>The size.</returns>
    Task<int> GetSizeAsync();

    /// <summary>
    /// The fragmentation of the tables, one line per row (<c>column : value</c>), or a "Not Supported" text.
    /// </summary>
    /// <returns>The text.</returns>
    Task<string> GetFragmentationInfoAsync();

    /// <summary>
    /// Frees the unused space of the database.
    /// </summary>
    /// <param name="objectQualifier">The object qualifier of the forum's tables.</param>
    /// <returns>The output of the server.</returns>
    /// <exception cref="System.NotSupportedException">The server has no such statement.</exception>
    Task<string> ShrinkAsync(string objectQualifier);

    /// <summary>
    /// Rebuilds the indexes of the database.
    /// </summary>
    /// <param name="objectQualifier">The object qualifier of the forum's tables.</param>
    /// <returns>The output of the server.</returns>
    /// <exception cref="System.NotSupportedException">The server has no such statement.</exception>
    Task<string> ReIndexAsync(string objectQualifier);

    /// <summary>
    /// Changes the recovery mode of the database.
    /// </summary>
    /// <param name="recoveryMode">FULL, SIMPLE or BULK_LOGGED.</param>
    /// <returns>The output of the server.</returns>
    /// <exception cref="System.NotSupportedException">The server has no recovery mode.</exception>
    Task<string> ChangeRecoveryModeAsync(string recoveryMode);

    /// <summary>
    /// Runs the SQL of the host admin and reads its result sets.
    /// </summary>
    /// <param name="sql">The SQL (the qualifier placeholders already replaced).</param>
    /// <param name="timeout">The command timeout in seconds.</param>
    /// <returns>The result sets, or the error.</returns>
    RunSqlResult RunSql(string sql, int timeout);
}
