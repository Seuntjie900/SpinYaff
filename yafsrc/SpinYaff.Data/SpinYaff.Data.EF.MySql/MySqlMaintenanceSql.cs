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

namespace SpinYaff.Data.EF.MySql;

using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The database tools on MySQL (50-13): the statements of the OrmLite dialect provider. MySQL has no shrink and no
/// re-index of a database: both run OPTIMIZE TABLE on the tables of the forum (as on the OrmLite engine).
/// </summary>
internal class MySqlMaintenanceSql : IYafMaintenanceSql
{
    /// <inheritdoc />
    public string ServerName => "MySQL";

    /// <inheritdoc />
    public string Version => "select @@version";

    /// <inheritdoc />
    public string Size => "SELECT sum( data_length + index_length ) / 1024 / 1024 FROM information_schema.TABLES WHERE table_schema = DATABASE()";

    /// <inheritdoc />
    public string FragmentationInfo =>
        """
        select ENGINE,
        concat(TABLE_SCHEMA, '.', TABLE_NAME) as table_name, 
        round(DATA_LENGTH/1024/1024, 2) as data_length,
        round(INDEX_LENGTH/1024/1024, 2) as index_length,
        round(DATA_FREE/1024/1024, 2) as data_free,
        (data_free/(index_length+data_length)) as frag_ratio
        FROM information_schema.tables
        WHERE table_schema = DATABASE()
        ORDER BY frag_ratio DESC;
        """;

    /// <inheritdoc />
    public string TablesQuery =>
        "SELECT table_name FROM information_schema.tables WHERE table_schema = DATABASE() AND table_type = 'BASE TABLE'";

    /// <inheritdoc />
    public string Shrink(string database, IReadOnlyList<string> tables)
    {
        return OptimizeTables(tables);
    }

    /// <inheritdoc />
    public string ReIndex(string database, IReadOnlyList<string> tables)
    {
        return OptimizeTables(tables);
    }

    /// <inheritdoc />
    public string ChangeRecoveryMode(string database, string recoveryMode)
    {
        return null;
    }

    private static string OptimizeTables(IReadOnlyList<string> tables)
    {
        return $"OPTIMIZE TABLE {string.Join(", ", tables.Select(t => $"`{t.Replace("`", "``")}`"))}";
    }
}
