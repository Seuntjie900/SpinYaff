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

namespace SpinYaff.Types.Interfaces.Services;

using System.ComponentModel;

using System.Threading.Tasks;

using SpinYaff.Types.Objects;

/// <summary>
/// The maintenance of the database (the ReIndex and RunSql admin pages of the host admin).
/// </summary>
/// <remarks>
/// Only host admins may use the methods. A database that doesn't support an operation gives a warning with the
/// message of the provider, another error <c>ADMIN_REINDEX</c> <c>INDEX_STATS_FAIL</c> as danger.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IMaintenanceService
{
    /// <summary>
    /// Gets the name of the database server and whether it has a recovery mode.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The server name and the support of the recovery mode.</returns>
    (string ServerName, bool SupportsRecoveryMode) GetServerInfo(IForumActor host);

    /// <summary>
    /// Gets the size of the database.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The size in MB, or null when it can't be read.</returns>
    Task<int?> GetDatabaseSizeAsync(IForumActor host);

    /// <summary>
    /// Gets the version of the database server.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The version text.</returns>
    /// <exception cref="System.UnauthorizedAccessException">The actor is no host admin.</exception>
    Task<string> GetSqlVersionAsync(IForumActor host);

    /// <summary>
    /// Gets the fragmentation of the indexes.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The statistics, or the text of the failure.</returns>
    Task<ServiceResult<string>> GetFragmentationInfoAsync(IForumActor host);

    /// <summary>
    /// Changes the recovery mode of the database.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="mode">The recovery mode.</param>
    /// <returns>The output of the database.</returns>
    Task<ServiceResult<string>> ChangeRecoveryModeAsync(IForumActor host, string mode);

    /// <summary>
    /// Rebuilds the indexes of the database.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The output of the database.</returns>
    Task<ServiceResult<string>> ReIndexAsync(IForumActor host);

    /// <summary>
    /// Shrinks the database.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The output of the database and the size after the shrink.</returns>
    Task<ServiceResult<(string Output, int Size)>> ShrinkAsync(IForumActor host);

    /// <summary>
    /// Runs a SQL script (the object qualifier is replaced).
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="sql">The script.</param>
    /// <returns>The result, or access denied.</returns>
    ServiceResult<RunSqlResult> RunSql(IForumActor host, string sql);
}
