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

namespace SpinYaff.Tests.EfParity.TestInfrastructure;

using System.Data.Common;
using System.Text.RegularExpressions;

using Microsoft.Data.SqlClient;

using SpinYaff.Data.EF;
using SpinYaff.Data.EF.SqlServer;

/// <summary>
/// The SQL Server server of the tests (50-13): the connection string is in the environment variable
/// <c>YAF_TEST_SQLSERVER</c> (without a database), by default the container of the upgrade tests on port 8012
/// (<c>docker run -d --name yaf-upgrade-mssql -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD=MyPass@word -p 8012:1433
/// mcr.microsoft.com/mssql/server:2025-latest</c>). The snapshot of the upgrade tests is copied into the container
/// <c>YAF_TEST_SQLSERVER_CONTAINER</c> (by default <c>yaf-upgrade-mssql</c>).
/// </summary>
public sealed partial class SqlServerDatabaseServer : DatabaseServer
{
    /// <summary>
    /// The default connection string.
    /// </summary>
    public const string DefaultConnectionString =
        "Data Source=localhost,8012;User ID=sa;Password=MyPass@word;TrustServerCertificate=true";

    private readonly HashSet<string> backups = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override string Name => "SqlServer";

    /// <inheritdoc />
    public override string ProviderName => SqlServerYafDbProvider.Name;

    /// <inheritdoc />
    public override DbProviderFactory Factory => SqlClientFactory.Instance;

    /// <inheritdoc />
    public override IYafDbProvider EfProvider { get; } = new SqlServerYafDbProvider();

    /// <inheritdoc />
    /// <remarks>
    /// The working database is restored before every run while the forum of the tests is open: a connection that
    /// opens in the moment it is single user fails, and with the pool blocking period SqlClient then fails the next
    /// opens of the pool with that error without asking the server (the next run's operation, seconds later).
    /// </remarks>
    public override string ConnectionString =>
        new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("YAF_TEST_SQLSERVER") is { Length: > 0 } value ? value : DefaultConnectionString)
        {
            PoolBlockingPeriod = PoolBlockingPeriod.NeverBlock
        }.ConnectionString;

    /// <inheritdoc />
    public override string TablesSql => "select name from sys.tables where schema_id = schema_id('dbo') order by name";

    /// <inheritdoc />
    public override string ColumnOrderSql =>
        """
        select t.name + ': ' + string_agg(c.name, ', ') within group (order by c.column_id)
        from sys.columns c
        join sys.tables t on t.object_id = c.object_id
        where t.schema_id = schema_id('dbo') and t.name not like '%EFMigrationsHistory' and t.name <> 'yaf_Migration'
          and c.is_computed = 0
        group by t.name
        order by t.name
        """;

    /// <inheritdoc />
    protected override string DatabaseKey => "Initial Catalog";

    private static string Container =>
        Environment.GetEnvironmentVariable("YAF_TEST_SQLSERVER_CONTAINER") is { Length: > 0 } value ? value : "yaf-upgrade-mssql";

    /// <inheritdoc />
    public override void CopyDatabase(string template, string target)
    {
        var source = this.DatabaseName(template);
        var copy = this.DatabaseName(target);

        this.ClearPools();

        // the template does not change once copied: one backup
        if (this.backups.Add(source))
        {
            this.ExecuteOnServer($"BACKUP DATABASE [{source}] TO DISK = N'/var/opt/mssql/data/{source}.bak' WITH FORMAT, INIT, COPY_ONLY");
        }

        this.ExecuteOnServer(
            $"""
             IF DB_ID('{copy}') IS NOT NULL ALTER DATABASE [{copy}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
             RESTORE DATABASE [{copy}] FROM DISK = N'/var/opt/mssql/data/{source}.bak' WITH REPLACE,
                 MOVE N'{source}' TO N'/var/opt/mssql/data/{copy}.mdf',
                 MOVE N'{source}_log' TO N'/var/opt/mssql/data/{copy}_log.ldf';
             ALTER DATABASE [{copy}] SET MULTI_USER;
             """);
    }

    /// <inheritdoc />
    public override void ClearPools()
    {
        SqlConnection.ClearAllPools();
    }

    /// <inheritdoc />
    public override string Quote(string name)
    {
        return $"[{name}]";
    }

    /// <inheritdoc />
    public override Task<SortedSet<string>> ReadSchemaAsync(string connectionString)
    {
        return SqlServerSchemaSnapshot.ReadAsync(connectionString);
    }

    /// <inheritdoc />
    public override async Task RestoreSnapshotAsync(string connectionString)
    {
        var database = this.DatabaseName(connectionString);
        var file = $"/var/opt/mssql/data/{database}.snapshot.bak";

        Docker($"cp \"{FindSnapshot("3.2.19-SqlServer.bak")}\" {Container}:{file}");
        Docker($"exec -u root {Container} chown mssql {file}");

        var moves = new List<string>();

        await using (var connection = await this.OpenAsync(this.ConnectionString))
        {
            await using var command = connection.CreateCommand();

            command.CommandText = $"RESTORE FILELISTONLY FROM DISK = N'{file}'";

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var logicalName = reader.GetString(reader.GetOrdinal("LogicalName"));
                var extension = reader.GetString(reader.GetOrdinal("Type")) == "L" ? "_log.ldf" : ".mdf";

                moves.Add($"MOVE N'{logicalName}' TO N'/var/opt/mssql/data/{database}{extension}'");
            }
        }

        this.ClearPools();
        this.ExecuteOnServer(
            $"""
             ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
             RESTORE DATABASE [{database}] FROM DISK = N'{file}' WITH REPLACE, {string.Join(", ", moves)};
             ALTER DATABASE [{database}] SET MULTI_USER;
             """);

        Docker($"exec {Container} rm -f {file}");
    }

    /// <inheritdoc />
    public override YafDbContext CreateDesignTimeContext()
    {
        return new SqlServerDesignTimeFactory().CreateDbContext([]);
    }

    /// <inheritdoc />
    protected override string CreateDatabaseSql(string name)
    {
        return $"CREATE DATABASE [{name}]";
    }

    /// <inheritdoc />
    protected override string DropDatabaseSql(string name)
    {
        return $"""
                IF DB_ID('{name}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{name}];
                END
                """;
    }

}

/// <summary>
/// The schema of a SQL Server database as facts (50-03, 50-13). The names that SQL Server makes up (a constraint
/// without a name) are written as <c>&lt;system&gt;</c>.
/// </summary>
public static partial class SqlServerSchemaSnapshot
{
    /// <summary>
    /// Reads the schema.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The facts.</returns>
    public async static Task<SortedSet<string>> ReadAsync(string connectionString)
    {
        var facts = new SortedSet<string>(StringComparer.Ordinal);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        const string Tables = "t.schema_id = schema_id('dbo') and t.name not like '%__EFMigrationsHistory'";

        await ReadAsync(connection, $"select t.name from sys.tables t where {Tables}", r => $"table {r.GetString(0)}", facts);

        await ReadAsync(
            connection,
            $"""
             select t.name, c.name, ty.name, c.max_length, c.precision, c.scale, c.is_nullable,
                    coalesce(d.definition, ''), c.is_identity, coalesce(cc.definition, ''), coalesce(c.collation_name, '')
             from sys.columns c
             join sys.tables t on t.object_id = c.object_id
             join sys.types ty on ty.user_type_id = c.user_type_id
             left join sys.default_constraints d on d.object_id = c.default_object_id
             left join sys.computed_columns cc on cc.object_id = c.object_id and cc.column_id = c.column_id
             where {Tables}
             """,
            r =>
            {
                var type = r.GetString(2);
                var length = r.GetInt16(3);

                type = type switch
                {
                    "nvarchar" or "nchar" => $"{type}({(length < 0 ? "max" : (length / 2).ToString())})",
                    "varchar" or "char" or "varbinary" or "binary" => $"{type}({(length < 0 ? "max" : length.ToString())})",
                    "decimal" or "numeric" => $"{type}({r.GetByte(4)},{r.GetByte(5)})",
                    _ => type
                };

                var fact = $"column {r.GetString(0)}.{r.GetString(1)} {type}{(r.GetBoolean(6) ? " null" : " not null")}";

                if (r.GetString(7).Length > 0)
                {
                    fact += $" default {r.GetString(7)}";
                }

                if (r.GetBoolean(8))
                {
                    fact += " identity";
                }

                if (r.GetString(9).Length > 0)
                {
                    fact += $" computed {r.GetString(9)}";
                }

                if (r.GetString(10).Length > 0)
                {
                    fact += $" collate {r.GetString(10)}";
                }

                return fact;
            },
            facts);

        // the keys and the unique constraints
        await ReadAsync(
            connection,
            $"""
             select t.name, k.name, k.type, k.is_system_named, i.type_desc,
                    string_agg(c.name + case when ic.is_descending_key = 1 then ' desc' else '' end, ', ')
                        within group (order by ic.key_ordinal)
             from sys.key_constraints k
             join sys.tables t on t.object_id = k.parent_object_id
             join sys.indexes i on i.object_id = k.parent_object_id and i.index_id = k.unique_index_id
             join sys.index_columns ic on ic.object_id = i.object_id and ic.index_id = i.index_id
             join sys.columns c on c.object_id = ic.object_id and c.column_id = ic.column_id
             where {Tables}
             group by t.name, k.name, k.type, k.is_system_named, i.type_desc
             """,
            r =>
            {
                var name = r.GetBoolean(3) ? "<system>" : r.GetString(1);

                return r.GetString(2).Trim() == "PK"
                           ? $"constraint {r.GetString(0)} {name}: PRIMARY KEY {r.GetString(4)} ({r.GetString(5)})"
                           : $"unique {r.GetString(0)} {name}: ({r.GetString(5)}){Environment.NewLine}unique-kind {r.GetString(0)} {name}: constraint";
            },
            facts);

        await ReadAsync(
            connection,
            $"""
             select t.name, f.name, f.is_system_named, rt.name,
                    string_agg(c.name, ', ') within group (order by fc.constraint_column_id),
                    string_agg(rc.name, ', ') within group (order by fc.constraint_column_id),
                    f.delete_referential_action_desc, f.update_referential_action_desc
             from sys.foreign_keys f
             join sys.tables t on t.object_id = f.parent_object_id
             join sys.tables rt on rt.object_id = f.referenced_object_id
             join sys.foreign_key_columns fc on fc.constraint_object_id = f.object_id
             join sys.columns c on c.object_id = fc.parent_object_id and c.column_id = fc.parent_column_id
             join sys.columns rc on rc.object_id = fc.referenced_object_id and rc.column_id = fc.referenced_column_id
             where {Tables}
             group by t.name, f.name, f.is_system_named, rt.name, f.delete_referential_action_desc, f.update_referential_action_desc
             """,
            r => $"constraint {r.GetString(0)} {(r.GetBoolean(2) ? "<system>" : r.GetString(1))}: FOREIGN KEY ({r.GetString(4)}) REFERENCES {r.GetString(3)}({r.GetString(5)}) ON DELETE {r.GetString(6)} ON UPDATE {r.GetString(7)}",
            facts);

        await ReadAsync(
            connection,
            $"""
             select t.name, k.name, k.is_system_named, k.definition
             from sys.check_constraints k
             join sys.tables t on t.object_id = k.parent_object_id
             where {Tables}
             """,
            r => $"constraint {r.GetString(0)} {(r.GetBoolean(2) ? "<system>" : r.GetString(1))}: CHECK {r.GetString(3)}",
            facts);

        // the indexes that are not a key (of the tables and the views)
        await ReadAsync(
            connection,
            """
             select o.name, i.name, i.is_unique, i.type_desc, coalesce(i.filter_definition, ''),
                    string_agg(case when ic.is_included_column = 0 then c.name + case when ic.is_descending_key = 1 then ' desc' else '' end end, ', ')
                        within group (order by ic.key_ordinal, c.name),
                    coalesce(string_agg(case when ic.is_included_column = 1 then c.name end, ', ') within group (order by ic.key_ordinal, c.name), '')
             from sys.indexes i
             join sys.objects o on o.object_id = i.object_id
             join sys.index_columns ic on ic.object_id = i.object_id and ic.index_id = i.index_id
             join sys.columns c on c.object_id = ic.object_id and c.column_id = ic.column_id
             where o.schema_id = schema_id('dbo') and o.type in ('U', 'V') and o.name not like '%__EFMigrationsHistory'
                   and i.is_primary_key = 0 and i.is_unique_constraint = 0 and i.type > 0
             group by o.name, i.name, i.is_unique, i.type_desc, i.filter_definition
             """,
            r =>
            {
                var definition = $"{r.GetString(3)} ({r.GetString(5)})";

                if (r.GetString(6).Length > 0)
                {
                    definition += $" INCLUDE ({r.GetString(6)})";
                }

                if (r.GetString(4).Length > 0)
                {
                    definition += $" WHERE {r.GetString(4)}";
                }

                return r.GetBoolean(2) && r.GetString(4).Length == 0 && r.GetString(6).Length == 0 && r.GetString(3) == "NONCLUSTERED"
                           ? $"unique {r.GetString(0)} {r.GetString(1)}: ({r.GetString(5)}){Environment.NewLine}unique-kind {r.GetString(0)} {r.GetString(1)}: index"
                           : $"index {r.GetString(0)} {r.GetString(1)}: {(r.GetBoolean(2) ? "UNIQUE " : string.Empty)}{definition}";
            },
            facts);

        await ReadAsync(
            connection,
            """
             select o.name, m.definition, m.is_schema_bound
             from sys.views o
             join sys.sql_modules m on m.object_id = o.object_id
             where o.schema_id = schema_id('dbo')
             """,
            r => $"view {r.GetString(0)}{(r.GetBoolean(2) ? " schemabinding" : string.Empty)}: {Whitespace().Replace(r.GetString(1), " ").Trim()}",
            facts);

        return facts;
    }

    private async static Task ReadAsync(SqlConnection connection, string sql, Func<SqlDataReader, string> fact, SortedSet<string> facts)
    {
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            facts.UnionWith(fact(reader).Split(Environment.NewLine));
        }
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
