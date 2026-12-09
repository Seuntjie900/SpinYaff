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

using System.Collections.Generic;

/// <summary>
/// The database tools on SQLite (50-13): the statements of the OrmLite dialect provider. SQLite has no fragmentation
/// info and no recovery mode; shrink is VACUUM, re-index is REINDEX.
/// </summary>
internal class SqliteMaintenanceSql : IYafMaintenanceSql
{
    /// <inheritdoc />
    public string ServerName => "SQLite";

    /// <inheritdoc />
    public string Version => "select sqlite_version()";

    /// <inheritdoc />
    public string Size => "SELECT (page_count * page_size) / 1048576.0 as size FROM pragma_page_count(), pragma_page_size();";

    /// <inheritdoc />
    public string FragmentationInfo => null;

    /// <inheritdoc />
    public string Shrink(string database, IReadOnlyList<string> tables)
    {
        // VACUUM rebuilds the database file without the unused pages
        return "VACUUM;";
    }

    /// <inheritdoc />
    public string ReIndex(string database, IReadOnlyList<string> tables)
    {
        return "REINDEX;";
    }

    /// <inheritdoc />
    public string ChangeRecoveryMode(string database, string recoveryMode)
    {
        return null;
    }
}
