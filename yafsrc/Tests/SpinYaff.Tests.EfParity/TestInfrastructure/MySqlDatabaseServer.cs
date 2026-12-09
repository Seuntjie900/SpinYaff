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

using MySql.Data.MySqlClient;

using SpinYaff.Data.EF;
using SpinYaff.Data.EF.MySql;

/// <summary>
/// The MySQL server of the tests (50-13): the connection string is in the environment variable <c>YAF_TEST_MYSQL</c>
/// (without a database), by default the MariaDB container of the upgrade tests on port 8013
/// (<c>docker run -d --name yaf-upgrade-mariadb -e MARIADB_ROOT_PASSWORD=MyPass@word -p 8013:3306 mariadb:12.2</c>).
/// The copies of the databases and the snapshot of the upgrade tests use the tools of the container
/// <c>YAF_TEST_MYSQL_CONTAINER</c> (by default <c>yaf-upgrade-mariadb</c>).
/// </summary>
public sealed partial class MySqlDatabaseServer : DatabaseServer
{
    /// <summary>
    /// The default connection string.
    /// </summary>
    public const string DefaultConnectionString =
        "Server=localhost;Port=8013;User Id=root;Password=MyPass@word;CharSet=utf8mb4;AllowUserVariables=true";

    /// <inheritdoc />
    public override string Name => "MySql";

    /// <inheritdoc />
    public override string ProviderName => MySqlYafDbProvider.Name;

    /// <inheritdoc />
    public override DbProviderFactory Factory => MySqlClientFactory.Instance;

    /// <inheritdoc />
    public override IYafDbProvider EfProvider { get; } = new MySqlYafDbProvider();

    /// <inheritdoc />
    public override string ConnectionString =>
        Environment.GetEnvironmentVariable("YAF_TEST_MYSQL") is { Length: > 0 } value ? value : DefaultConnectionString;

    /// <inheritdoc />
    public override string TablesSql =>
        "select table_name from information_schema.tables where table_schema = database() and table_type = 'BASE TABLE' order by table_name";

    /// <inheritdoc />
    public override string ColumnOrderSql =>
        """
        select concat(table_name, ': ', group_concat(column_name order by ordinal_position separator ', '))
        from information_schema.columns
        where table_schema = database() and table_name not like '%EFMigrationsHistory' and table_name <> 'yaf_Migration'
          and extra not like '%GENERATED%'
          and table_name in (select table_name from information_schema.tables where table_schema = database() and table_type = 'BASE TABLE')
        group by table_name
        order by table_name
        """;

    /// <inheritdoc />
    protected override string DatabaseKey => "database";

    private static string Container =>
        Environment.GetEnvironmentVariable("YAF_TEST_MYSQL_CONTAINER") is { Length: > 0 } value ? value : "yaf-upgrade-mariadb";

    private string Password => new MySqlConnectionStringBuilder(this.ConnectionString).Password;

    /// <inheritdoc />
    public override void CopyDatabase(string template, string target)
    {
        var copy = this.DatabaseName(target);

        this.ClearPools();
        this.ExecuteOnServer($"DROP DATABASE IF EXISTS `{copy}`; CREATE DATABASE `{copy}` CHARACTER SET utf8mb4");

        // the dump of the tools of the container, no pipe: the shell of the image does not fail on an error in a pipe
        var file = $"/tmp/{copy}.sql";

        Docker(
            $"exec {Container} sh -c \"mariadb-dump -uroot -p'{this.Password}' --single-transaction --routines --triggers --skip-dump-date {this.DatabaseName(template)} > {file} && mariadb -uroot -p'{this.Password}' {copy} < {file} && rm -f {file}\"");
    }

    /// <inheritdoc />
    public override void ClearPools()
    {
        MySqlConnection.ClearAllPools();
    }

    /// <inheritdoc />
    public override string Quote(string name)
    {
        return $"`{name}`";
    }

    /// <inheritdoc />
    public override Task<SortedSet<string>> ReadSchemaAsync(string connectionString)
    {
        return MySqlSchemaSnapshot.ReadAsync(connectionString);
    }

    /// <inheritdoc />
    public override Task RestoreSnapshotAsync(string connectionString)
    {
        var database = this.DatabaseName(connectionString);
        var file = $"/tmp/{database}.snapshot.sql";

        Docker($"cp \"{FindSnapshot("3.2.19-MySql.sql.gz")}\" {Container}:{file}.gz");
        Docker(
            $"exec {Container} sh -c \"gunzip -f {file}.gz && mariadb -uroot -p'{this.Password}' {database} < {file} > /dev/null && rm -f {file}\"");

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override YafDbContext CreateDesignTimeContext()
    {
        return new MySqlDesignTimeFactory().CreateDbContext([]);
    }

    /// <inheritdoc />
    protected override string CreateDatabaseSql(string name)
    {
        return $"CREATE DATABASE `{name}` CHARACTER SET utf8mb4";
    }

    /// <inheritdoc />
    protected override string DropDatabaseSql(string name)
    {
        return $"DROP DATABASE IF EXISTS `{name}`";
    }
}

/// <summary>
/// The schema of a MySQL database as facts (50-03, 50-13).
/// </summary>
public static partial class MySqlSchemaSnapshot
{
    /// <summary>
    /// Reads the schema.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The facts.</returns>
    public async static Task<SortedSet<string>> ReadAsync(string connectionString)
    {
        var facts = new SortedSet<string>(StringComparer.Ordinal);

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        static string Filter(string alias) =>
            $"{alias}table_schema = database() and {alias}table_name not like '%EFMigrationsHistory' and {alias}table_name in (select t.table_name from information_schema.tables t where t.table_schema = database() and t.table_type = 'BASE TABLE')";

        var tables = Filter(string.Empty);

        await ReadAsync(
            connection,
            "select table_name, engine, table_collation from information_schema.tables where table_schema = database() and table_type = 'BASE TABLE' and table_name not like '%EFMigrationsHistory'",
            r => $"table {Text(r, 0)} {Text(r, 1)} {Text(r, 2)}",
            facts);

        await ReadAsync(
            connection,
            $"""
             select table_name, column_name, column_type, is_nullable, coalesce(column_default, '<none>'), extra,
                    coalesce(collation_name, ''), coalesce(generation_expression, '')
             from information_schema.columns
             where {tables}
             """,
            r =>
            {
                var fact = $"column {Text(r, 0)}.{Text(r, 1)} {Text(r, 2)}{(Text(r, 3) == "YES" ? " null" : " not null")}";

                if (Text(r, 4) != "<none>")
                {
                    fact += $" default {Text(r, 4)}";
                }

                if (Text(r, 5).Length > 0)
                {
                    fact += $" {Text(r, 5)}";
                }

                if (Text(r, 6).Length > 0)
                {
                    fact += $" collate {Text(r, 6)}";
                }

                if (Text(r, 7).Length > 0)
                {
                    fact += $" as {Text(r, 7)}";
                }

                return fact;
            },
            facts);

        // the indexes (with the primary keys and the unique constraints: in MySQL a unique constraint is an index)
        await ReadAsync(
            connection,
            $"""
             select table_name, index_name, non_unique, index_type,
                    group_concat(concat(column_name, coalesce(concat('(', sub_part, ')'), ''), case when collation = 'D' then ' desc' else '' end)
                        order by seq_in_index separator ', ')
             from information_schema.statistics
             where {tables}
             group by table_name, index_name, non_unique, index_type
             """,
            r => Text(r, 1) == "PRIMARY"
                     ? $"constraint {Text(r, 0)} PRIMARY: PRIMARY KEY ({Text(r, 4)})"
                     : $"index {Text(r, 0)} {Text(r, 1)}: {(Convert.ToString(r.GetValue(2)) == "0" ? "UNIQUE " : string.Empty)}{Text(r, 3)} ({Text(r, 4)})",
            facts);

        await ReadAsync(
            connection,
            $"""
             select k.table_name, k.constraint_name, k.referenced_table_name,
                    group_concat(k.column_name order by k.ordinal_position separator ', '),
                    group_concat(k.referenced_column_name order by k.ordinal_position separator ', '),
                    r.delete_rule, r.update_rule
             from information_schema.key_column_usage k
             join information_schema.referential_constraints r
                  on r.constraint_schema = k.constraint_schema and r.constraint_name = k.constraint_name and r.table_name = k.table_name
             where {Filter("k.")} and k.referenced_table_name is not null
             group by k.table_name, k.constraint_name, k.referenced_table_name, r.delete_rule, r.update_rule
             """,
            r => $"constraint {Text(r, 0)} {Text(r, 1)}: FOREIGN KEY ({Text(r, 3)}) REFERENCES {Text(r, 2)}({Text(r, 4)}) ON DELETE {Text(r, 5)} ON UPDATE {Text(r, 6)}",
            facts);

        await ReadAsync(
            connection,
            "select table_name, view_definition from information_schema.views where table_schema = database()",
            r => $"view {Text(r, 0)}: {Whitespace().Replace(Text(r, 1).Replace($"`{connection.Database}`.", string.Empty), " ").Trim()}",
            facts);

        return facts;
    }

    private static string Text(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? "<null>" : Convert.ToString(reader.GetValue(ordinal), System.Globalization.CultureInfo.InvariantCulture)!;
    }

    private async static Task ReadAsync(MySqlConnection connection, string sql, Func<DbDataReader, string> fact, SortedSet<string> facts)
    {
        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            facts.UnionWith(fact(reader).Split(Environment.NewLine));
        }
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
