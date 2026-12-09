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
using System.Data.SQLite;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;

using SpinYaff.Data.EF;
using SpinYaff.Data.EF.Sqlite;

/// <summary>
/// The SQLite "server" of the tests (50-13): each database is a file in the folder of the environment variable
/// <c>YAF_TEST_SQLITE</c> (by default <c>yaf-ef-sqlite</c> in the temp folder). The OrmLite side is the forum of
/// System.Data.SQLite (<c>SpinYaff-Sqlite</c>), the EF side reads and writes the same files with Microsoft.Data.Sqlite.
/// </summary>
public sealed partial class SqliteDatabaseServer : DatabaseServer
{
    /// <inheritdoc />
    public override string Name => "Sqlite";

    /// <inheritdoc />
    public override string ProviderName => SqliteYafDbProvider.SystemDataSqlite;

    /// <inheritdoc />
    public override DbProviderFactory Factory => SQLiteFactory.Instance;

    /// <inheritdoc />
    public override IYafDbProvider EfProvider { get; } = new SqliteYafDbProvider(SqliteYafDbProvider.SystemDataSqlite);

    /// <inheritdoc />
    public override string ConnectionString => "Data Source=:memory:";

    /// <inheritdoc />
    public override string TablesSql =>
        "select name from sqlite_master where type = 'table' and name not like 'sqlite_%' order by name";

    /// <inheritdoc />
    public override string ColumnOrderSql =>
        """
        select m.name || ': ' || (select group_concat(c.name, ', ') from (select name from pragma_table_info(m.name) order by cid) c)
        from sqlite_master m
        where m.type = 'table' and m.name not like 'sqlite_%' and m.name not like '%EFMigrations%' and m.name <> 'yaf_Migration'
        order by m.name
        """;

    /// <inheritdoc />
    protected override string DatabaseKey => "data source";

    private static string Folder =>
        Environment.GetEnvironmentVariable("YAF_TEST_SQLITE") is { Length: > 0 } value
            ? value
            : Path.Combine(Path.GetTempPath(), "yaf-ef-sqlite");

    /// <inheritdoc />
    public override string CreateDatabase(string prefix)
    {
        Directory.CreateDirectory(Folder);

        var file = Path.Combine(Folder, $"{prefix}_{Guid.NewGuid():N}.db".ToLowerInvariant());

        // System.Data.SQLite creates the file when it opens it
        return $"Data Source={file}";
    }

    /// <inheritdoc />
    public override void DropDatabase(string connectionString)
    {
        if (connectionString == null || Environment.GetEnvironmentVariable("YAF_TEST_KEEP_DATABASES") == "1")
        {
            return;
        }

        this.ClearPools();

        var file = this.DatabaseName(connectionString);

        foreach (var path in new[] { file, $"{file}-wal", $"{file}-shm", $"{file}-journal" })
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // still open somewhere: the temp folder is cleaned later
            }
        }
    }

    /// <inheritdoc />
    public override void CopyDatabase(string template, string target)
    {
        this.ClearPools();

        // a connection of the last run that closes rebuilds the WAL index meanwhile: SQLITE_BUSY_RECOVERY, which the
        // busy timeout doesn't wait for
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Backup(template, target);

                return;
            }
            catch (SQLiteException exception) when (((int)exception.ResultCode & 0xFF) == (int)SQLiteErrorCode.Busy && attempt < 10)
            {
                System.Threading.Thread.Sleep(100 * attempt);
            }
        }
    }

    /// <summary>
    /// Copies a database with the online backup, which replaces the content of the target through a connection: the
    /// file of the working database can still be open in a connection of the last run (deleting it fails on Windows).
    /// </summary>
    /// <param name="template">The connection string of the source.</param>
    /// <param name="target">The connection string of the target.</param>
    private static void Backup(string template, string target)
    {
        using var source = new SQLiteConnection(template);
        source.Open();

        using var destination = new SQLiteConnection(target);
        destination.Open();

        source.BackupDatabase(destination, "main", "main", -1, null, 0);
    }

    /// <inheritdoc />
    public override string NormalizeCell(string value)
    {
        // a date without a time zone is UTC on both engines: OrmLite writes some without "Z" (SQL literals and
        // dates of kind Unspecified), EF always with "Z"
        return ZonelessDate().IsMatch(value) ? $"{value}Z" : value;
    }

    /// <inheritdoc />
    public override TimeSpan OrmLiteDateShift(DateTime value)
    {
        // OrmLite's System.Data.SQLite converter reads a date stored without a time zone as local time and converts
        // it to UTC (an OrmLite bug on servers that do not run in UTC); EF reads it as UTC
        return -TimeZoneInfo.Local.GetUtcOffset(value);
    }

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}(?:\.\d+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex ZonelessDate();

    /// <inheritdoc />
    public override void ClearPools()
    {
        SQLiteConnection.ClearAllPools();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }

    /// <inheritdoc />
    public override string Quote(string name)
    {
        return $"\"{name}\"";
    }

    /// <inheritdoc />
    public override Task<SortedSet<string>> ReadSchemaAsync(string connectionString)
    {
        return SqliteSchemaSnapshot.ReadAsync(connectionString);
    }

    /// <inheritdoc />
    public async override Task RestoreSnapshotAsync(string connectionString)
    {
        this.ClearPools();

        await using var source = new GZipStream(File.OpenRead(FindSnapshot("3.2.19-Sqlite.db.gz")), CompressionMode.Decompress);
        await using var target = File.Create(this.DatabaseName(connectionString));

        await source.CopyToAsync(target);
    }

    /// <inheritdoc />
    public override YafDbContext CreateDesignTimeContext()
    {
        return new SqliteDesignTimeFactory().CreateDbContext([]);
    }

    /// <inheritdoc />
    protected override string CreateDatabaseSql(string name)
    {
        throw new NotSupportedException("A SQLite database is a file.");
    }

    /// <inheritdoc />
    protected override string DropDatabaseSql(string name)
    {
        throw new NotSupportedException("A SQLite database is a file.");
    }
}

/// <summary>
/// The schema of a SQLite database as facts (50-03, 50-13). SQLite keeps no names of the foreign keys and of the
/// unique constraints (their indexes are <c>sqlite_autoindex_*</c>).
/// </summary>
public static partial class SqliteSchemaSnapshot
{
    /// <summary>
    /// Reads the schema.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The facts.</returns>
    public async static Task<SortedSet<string>> ReadAsync(string connectionString)
    {
        var facts = new SortedSet<string>(StringComparer.Ordinal);

        await using var connection = new SQLiteConnection(connectionString);
        await connection.OpenAsync();

        const string Tables =
            "select name from sqlite_master where type = 'table' and name not like 'sqlite_%' and name not like '%EFMigrations%'";

        await ReadAsync(
            connection,
            $"select name, case when sql like '%AUTOINCREMENT%' then ' autoincrement' else '' end from sqlite_master where name in ({Tables})",
            r => $"table {Text(r, 0)}{Text(r, 1)}",
            facts);

        await ReadAsync(
            connection,
            $"""
             select m.name, c.name, c.type, c."notnull", c.dflt_value, c.pk
             from sqlite_master m, pragma_table_info(m.name) c
             where m.name in ({Tables})
             """,
            r =>
            {
                var fact = $"column {Text(r, 0)}.{Text(r, 1)} {Text(r, 2).ToUpperInvariant()}{(Text(r, 3) == "0" ? " null" : " not null")}";

                if (!r.IsDBNull(4))
                {
                    fact += $" default {Text(r, 4)}";
                }

                if (Text(r, 5) != "0")
                {
                    fact += $" pk{Text(r, 5)}";
                }

                return fact;
            },
            facts);

        // the indexes: c = CREATE INDEX, u = a UNIQUE constraint, pk = the primary key
        await ReadAsync(
            connection,
            $"""
             select m.name, i.name, i."unique", i.origin,
                    (select group_concat(x.name, ', ') from (select name from pragma_index_info(i.name) order by seqno) x)
             from sqlite_master m, pragma_index_list(m.name) i
             where m.name in ({Tables})
             """,
            r => Text(r, 3) switch
            {
                "pk" => $"constraint {Text(r, 0)} PRIMARY KEY ({Text(r, 4)})",
                "u" => $"constraint {Text(r, 0)} UNIQUE ({Text(r, 4)})",
                _ => $"index {Text(r, 0)} {Text(r, 1)}: {(Text(r, 2) == "1" ? "UNIQUE " : string.Empty)}({Text(r, 4)})"
            },
            facts);

        await ReadAsync(
            connection,
            $"""
             select m.name, f.id, f."table", group_concat(f."from", ', '), group_concat(f."to", ', '), f.on_delete, f.on_update
             from sqlite_master m, pragma_foreign_key_list(m.name) f
             where m.name in ({Tables})
             group by m.name, f.id, f."table", f.on_delete, f.on_update
             """,
            r => $"constraint {Text(r, 0)} FOREIGN KEY ({Text(r, 3)}) REFERENCES {Text(r, 2)}({Text(r, 4)}) ON DELETE {Text(r, 5)} ON UPDATE {Text(r, 6)}",
            facts);

        await ReadAsync(
            connection,
            "select name, sql from sqlite_master where type = 'view'",
            r => $"view {Text(r, 0)}: {Whitespace().Replace(Text(r, 1), " ").Trim()}",
            facts);

        return facts;
    }

    private static string Text(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? "<null>" : Convert.ToString(reader.GetValue(ordinal), System.Globalization.CultureInfo.InvariantCulture)!;
    }

    private async static Task ReadAsync(SQLiteConnection connection, string sql, Func<DbDataReader, string> fact, SortedSet<string> facts)
    {
        await using var command = new SQLiteCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            facts.UnionWith(fact(reader).Split(Environment.NewLine));
        }
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
