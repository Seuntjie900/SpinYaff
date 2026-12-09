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

using System.Collections.Generic;

/// <summary>
/// The statements of the database tools of a provider (Admin > ReIndex, the version and size, 50-12). A
/// <see langword="null"/> statement: the server has no such tool.
/// </summary>
public interface IYafMaintenanceSql
{
    /// <summary>
    /// Gets the name of the database server (for example <c>PostgreSQL</c>).
    /// </summary>
    string ServerName { get; }

    /// <summary>
    /// Gets the query of the server version (one value).
    /// </summary>
    string Version { get; }

    /// <summary>
    /// Gets the query of the database size in MB (one value).
    /// </summary>
    string Size { get; }

    /// <summary>
    /// Gets the query of the fragmentation of the tables (any columns), or <see langword="null"/>.
    /// </summary>
    string FragmentationInfo { get; }

    /// <summary>
    /// The statement that frees the unused space of the database, or <see langword="null"/>.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    /// <param name="tables">The tables of the forum.</param>
    /// <returns>The statement.</returns>
    string Shrink(string database, IReadOnlyList<string> tables);

    /// <summary>
    /// The statement that rebuilds the indexes, or <see langword="null"/>.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    /// <param name="tables">The tables of the forum.</param>
    /// <returns>The statement.</returns>
    string ReIndex(string database, IReadOnlyList<string> tables);

    /// <summary>
    /// The statement that changes the recovery mode, or <see langword="null"/>.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    /// <param name="recoveryMode">FULL, SIMPLE or BULK_LOGGED (checked by the caller).</param>
    /// <returns>The statement.</returns>
    string ChangeRecoveryMode(string database, string recoveryMode);

    /// <summary>
    /// The query of the table names of the database (one column), or <see langword="null"/> (the default). Set by a
    /// provider whose <see cref="Shrink"/> and <see cref="ReIndex"/> optimize tables (MySQL, OPTIMIZE TABLE): they then
    /// get the tables of the database whose name starts with the qualifier, and the result rows are read as the
    /// messages of the tables (<c>Table</c>, <c>Msg_type</c>, <c>Msg_text</c>), as on the OrmLite engine.
    /// </summary>
    string TablesQuery => null;
}
