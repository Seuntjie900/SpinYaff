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

namespace SpinYaff.Data.EF.SqlServer;

using System.Collections.Generic;
using System.Text;

/// <summary>
/// The database tools on SQL Server (50-13): the statements of the OrmLite dialect provider.
/// </summary>
internal class SqlServerMaintenanceSql : IYafMaintenanceSql
{
    /// <inheritdoc />
    public string ServerName => "Microsoft SQL Server";

    /// <inheritdoc />
    public string Version => "select @@version";

    /// <inheritdoc />
    public string Size => "SELECT sum(reserved_page_count) * 8.0 / 1024 FROM sys.dm_db_partition_stats";

    /// <inheritdoc />
    public string FragmentationInfo =>
        """
        SELECT object_name(IPS.object_id) AS [TableName],
        IPS.avg_fragmentation_in_percent,
        IPS.avg_fragment_size_in_pages,
        IPS.avg_page_space_used_in_percent,
        IPS.record_count,
        IPS.ghost_record_count,
        IPS.fragment_count,
        IPS.avg_fragment_size_in_pages
        FROM sys.dm_db_index_physical_stats(db_id(), NULL, NULL, NULL, 'DETAILED') IPS
        JOIN sys.tables ST WITH(nolock) ON IPS.object_id = ST.object_id
        JOIN sys.indexes SI WITH(nolock) ON IPS.object_id = SI.object_id AND IPS.index_id = SI.index_id
        WHERE ST.is_ms_shipped = 0
        ORDER BY avg_fragmentation_in_percent desc
        """;

    /// <inheritdoc />
    public string Shrink(string database, IReadOnlyList<string> tables)
    {
        // the name of the database is a string
        return $"DBCC SHRINKDATABASE(N'{database.Replace("'", "''")}')";
    }

    /// <inheritdoc />
    /// <remarks>The tables of the model (the dialect took the tables whose name starts with the qualifier).</remarks>
    public string ReIndex(string database, IReadOnlyList<string> tables)
    {
        var sql = new StringBuilder();

        foreach (var table in tables)
        {
            var name = table.Replace("'", "''");

            sql.AppendLine($"PRINT 'Reindexing Table:  {name}'");
            sql.AppendLine($"DBCC DBREINDEX(N'[{name.Replace("]", "]]")}]', '', 80)");
        }

        return sql.ToString();
    }

    /// <inheritdoc />
    public string ChangeRecoveryMode(string database, string recoveryMode)
    {
        // the name of the database is quoted (a name with a - or a space failed)
        return $"ALTER DATABASE [{database.Replace("]", "]]")}] SET RECOVERY {recoveryMode}";
    }
}
