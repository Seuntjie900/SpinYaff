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

namespace SpinYaff.Data.Legacy.Migrations;

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

using ServiceStack.OrmLite;

using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Models;

/// <summary>
/// The last legacy upgrade step (50-04): the drift of an old database that OrmLite reads, but the EF engine does not.
/// It runs at the end of every legacy upgrade, so a database upgraded before (on OrmLite) gets it too.
/// </summary>
internal static class LegacySchemaAlignment
{
    /// <summary>
    /// The databases of YAF.NET 1.x and 2.x (SQL Server) have SMALLINT and TINYINT columns (the sort orders, the topic
    /// priority), where a new install has INT: OrmLite reads either, EF reads an INT column only. Every such column
    /// of a model becomes INT, with its nullability, its default and its indexes.
    /// </summary>
    /// <param name="db">The connection.</param>
    /// <returns>The widened columns (table.column).</returns>
    public static List<string> WidenSmallIntegerColumns(IDbConnection db)
    {
        var widened = new List<string>();
        var dialect = db.GetDialectProvider();

        // only the SQL Server versions of 1.x and 2.x created such columns
        if (dialect.Kind != DbKind.SqlServer)
        {
            return widened;
        }

        var columns = db.SqlList<Dictionary<string, object>>(
            "SELECT TABLE_SCHEMA, TABLE_NAME, COLUMN_NAME, IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS WHERE DATA_TYPE IN ('smallint', 'tinyint')");

        if (columns.Count == 0)
        {
            return widened;
        }

        // the models by their table names (with the qualifier)
        var models = typeof(Board).Assembly.GetTypes()
            .Where(t => t.IsClass && t.IsPublic && !t.IsAbstract && !t.ContainsGenericParameters && typeof(IEntity).IsAssignableFrom(t))
            .Select(t => t.GetModelMetadata())
            .GroupBy(m => dialect.NamingStrategy.GetTableName(m), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var column in columns)
        {
            var schema = (string)column["TABLE_SCHEMA"];
            var tableName = (string)column["TABLE_NAME"];
            var columnName = (string)column["COLUMN_NAME"];

            // a column of no model (a legacy column the upgrade kept) is not read by EF
            if (!models.TryGetValue(tableName, out var modelDef) || !modelDef.FieldDefinitions.Exists(
                    f => string.Equals(f.FieldName, columnName, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var table = $"{dialect.GetQuotedName(schema)}.{dialect.GetQuotedName(tableName)}";
            var quotedColumn = dialect.GetQuotedName(columnName);
            var nullable = (string)column["IS_NULLABLE"] == "YES" ? "NULL" : "NOT NULL";
            var objectId = $"OBJECT_ID({dialect.GetQuotedValue(table)})";
            var columnId = $"COLUMNPROPERTY({objectId}, {dialect.GetQuotedValue(columnName)}, 'ColumnId')";

            // a default and an index keep the type of their column: dropped before, added again after
            var defaults = db.SqlList<Dictionary<string, object>>(
                $"SELECT name, definition FROM sys.default_constraints WHERE parent_object_id = {objectId} AND parent_column_id = {columnId}");

            var indexes = db.SqlList<Dictionary<string, object>>(
                $"""
                 SELECT i.name, i.is_unique, i.is_unique_constraint, i.type_desc,
                     STUFF((SELECT ', ' + QUOTENAME(c.name) + CASE WHEN ic2.is_descending_key = 1 THEN ' DESC' ELSE '' END
                            FROM sys.index_columns ic2 JOIN sys.columns c ON c.object_id = ic2.object_id AND c.column_id = ic2.column_id
                            WHERE ic2.object_id = i.object_id AND ic2.index_id = i.index_id AND ic2.is_included_column = 0
                            ORDER BY ic2.key_ordinal FOR XML PATH('')), 1, 2, '') AS columns
                 FROM sys.indexes i
                 WHERE i.object_id = {objectId} AND i.is_primary_key = 0 AND EXISTS (
                     SELECT 1 FROM sys.index_columns ic WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.column_id = {columnId})
                 """);

            foreach (var constraint in defaults)
            {
                db.ExecuteSql($"ALTER TABLE {table} DROP CONSTRAINT {dialect.GetQuotedName((string)constraint["name"])}");
            }

            foreach (var index in indexes)
            {
                var name = dialect.GetQuotedName((string)index["name"]);

                db.ExecuteSql(
                    (bool)index["is_unique_constraint"]
                        ? $"ALTER TABLE {table} DROP CONSTRAINT {name}"
                        : $"DROP INDEX {name} ON {table}");
            }

            db.ExecuteSql($"ALTER TABLE {table} ALTER COLUMN {quotedColumn} INT {nullable}");

            foreach (var index in indexes)
            {
                var name = dialect.GetQuotedName((string)index["name"]);
                var kind = (string)index["type_desc"] == "CLUSTERED" ? "CLUSTERED" : "NONCLUSTERED";
                var unique = (bool)index["is_unique"] ? "UNIQUE " : string.Empty;

                db.ExecuteSql(
                    (bool)index["is_unique_constraint"]
                        ? $"ALTER TABLE {table} ADD CONSTRAINT {name} UNIQUE {kind} ({index["columns"]})"
                        : $"CREATE {unique}{kind} INDEX {name} ON {table} ({index["columns"]})");
            }

            foreach (var constraint in defaults)
            {
                db.ExecuteSql(
                    $"ALTER TABLE {table} ADD CONSTRAINT {dialect.GetQuotedName((string)constraint["name"])} DEFAULT {constraint["definition"]} FOR {quotedColumn}");
            }

            widened.Add($"{tableName}.{columnName}");
        }

        return widened;
    }
}
