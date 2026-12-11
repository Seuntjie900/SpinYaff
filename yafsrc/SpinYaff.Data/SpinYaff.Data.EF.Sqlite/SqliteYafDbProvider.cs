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

using System;
using System.Data.Common;
using System.Globalization;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

/// <summary>
/// The SQLite provider of the EF data layer (50-13), on Microsoft.Data.Sqlite (the only SQLite library of EF Core). It
/// serves both SQLite forums: the provider names of System.Data.SQLite and of Microsoft.Data.Sqlite.
/// <para>
/// The values are stored as the OrmLite providers store them, so a database can be used by both engines: the dates
/// as text with a Z (<c>yyyy-MM-dd HH:mm:ss.FFFFFFFZ</c>), the Guids as 16 bytes.
/// </para>
/// </summary>
/// <param name="providerName">The provider name (<c>BoardConfiguration.ConnectionProviderName</c>).</param>
internal class SqliteYafDbProvider(string providerName) : IYafDbProvider
{
    /// <summary>
    /// The provider name of the System.Data.SQLite forum (<c>SpinYaff-Sqlite</c>).
    /// </summary>
    public const string SystemDataSqlite = "System.Data.SQLite";

    /// <summary>
    /// The provider name of the Microsoft.Data.Sqlite forum (<c>SpinYaff-SqliteData</c>).
    /// </summary>
    public const string MicrosoftDataSqlite = "Microsoft.Data.Sqlite";

    /// <summary>
    /// The format of the dates: System.Data.SQLite writes a UTC date with a Z (the OrmLite providers write UTC dates).
    /// </summary>
    private const string DateFormat = "yyyy-MM-dd HH:mm:ss.FFFFFFF";

    /// <summary>
    /// The dates as text in the format of the OrmLite providers: comparisons and sorting of the text then work on the
    /// dates written by either engine.
    /// </summary>
    private readonly static ValueConverter<DateTime, string> UtcDateTime = new(
        v => ToText(v),
        v => FromText(v));

    /// <summary>
    /// The Guids as System.Data.SQLite stores them (16 bytes, BinaryGUID).
    /// </summary>
    private readonly static ValueConverter<Guid, byte[]> BinaryGuid = new(
        v => v.ToByteArray(),
        v => new Guid(v));

    /// <inheritdoc />
    public string ProviderName => providerName;

    /// <summary>
    /// Writes a date as the OrmLite providers do.
    /// </summary>
    /// <param name="value">The date.</param>
    /// <returns>The text.</returns>
    public static string ToText(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;

        return utc.ToString(DateFormat, CultureInfo.InvariantCulture) + "Z";
    }

    /// <summary>
    /// Reads a date written by either engine (or by SQLite, <c>CURRENT_TIMESTAMP</c>): a date without a time zone is UTC.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <returns>The UTC date.</returns>
    public static DateTime FromText(string value)
    {
        return DateTime.Parse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
    }

    /// <summary>
    /// The connection string of Microsoft.Data.Sqlite: the System.Data.SQLite keywords it does not know are left out
    /// (<c>Version=3</c>), and the foreign keys are not checked unless the connection string says so (System.Data.SQLite
    /// does not check them, YAF deletes rows in an order which depends on that). The same as the OrmLite provider of
    /// Microsoft.Data.Sqlite.
    /// </summary>
    /// <param name="connectionString">The configured connection string.</param>
    /// <returns>The connection string.</returns>
    public static string ConnectionString(string connectionString)
    {
        var settings = new DbConnectionStringBuilder { ConnectionString = connectionString };
        var builder = new SqliteConnectionStringBuilder();

        foreach (string key in settings.Keys)
        {
            if (IsKeyword(key))
            {
                builder[key] = settings[key];
            }
        }

        if (!settings.ContainsKey("foreign keys"))
        {
            builder.ForeignKeys = false;
        }

        return builder.ConnectionString;
    }

    /// <inheritdoc />
    public YafDbNames CreateNames(string qualifier, string schema)
    {
        // SQLite has no schemas
        return new YafDbNames(qualifier, null);
    }

    /// <inheritdoc />
    public void Configure(DbContextOptionsBuilder options, string connectionString, YafDbNames names, int? commandTimeout)
    {
        options.UseSqlite(
            ConnectionString(connectionString),
            sqlite =>
            {
                sqlite.MigrationsHistoryTable(names.Table("__EFMigrationsHistory"));
                sqlite.MigrationsAssembly(typeof(SqliteYafDbProvider).Assembly.GetName().Name);

                // a locked database: Microsoft.Data.Sqlite waits until the command timeout has passed
                if (commandTimeout is > 0)
                {
                    sqlite.CommandTimeout(commandTimeout.Value);
                }
            });

        // a locked database: SQLite waits until the lock is free, not Microsoft.Data.Sqlite in steps of 150 ms
        options.AddInterceptors(SqliteBusyTimeoutInterceptor.Instance);

        // string.Contains/StartsWith/EndsWith as LIKE, which ignores the case like OrmLite
        ((Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsBuilderInfrastructure)options)
            .AddOrUpdateExtension(new SqliteYafOptionsExtension());
    }

    /// <inheritdoc />
    public void ConfigureModel(ModelBuilder modelBuilder)
    {
        // the types of the SQLite dialect of OrmLite (SqliteOrmLiteDialectProviderBase); SQLite only knows the
        // affinity of a type, the names matter for the schema of a new install
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;

                if (type == typeof(string))
                {
                    // the max text is NVARCHAR(1000000), the text of the default length NVARCHAR(8000)
                    var length = property.IsDefaultLengthTextColumn ? 8000 : property.GetMaxLength() ?? 8000;

                    if (property.IsMaxTextColumn)
                    {
                        length = 1000000;
                    }

                    property.SetColumnType($"NVARCHAR({length})");
                }
                else if (type == typeof(DateTime))
                {
                    property.SetColumnType("VARCHAR(8000)");
                    property.SetValueConverter(UtcDateTime);
                }
                else if (type == typeof(Guid))
                {
                    property.SetColumnType("CHAR(36)");
                    property.SetValueConverter(BinaryGuid);
                }
            }
        }
    }

    /// <summary>
    /// Sets the WAL journal mode, once per start (the mode is stored in the database file), so readers don't wait for
    /// a writer. Not when the connection string sets a journal mode; an in-memory database keeps its own mode. Before
    /// 50-14 the OrmLite provider did this (<c>SetSqliteDialectEvent</c>).
    /// </summary>
    /// <param name="connectionString">The configured connection string.</param>
    public void Initialize(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)
            || new DbConnectionStringBuilder { ConnectionString = connectionString }.ContainsKey("journal mode"))
        {
            return;
        }

        try
        {
            using var connection = new SqliteConnection(ConnectionString(connectionString));

            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA journal_mode=WAL;";
            command.ExecuteScalar();
        }
        catch (SqliteException)
        {
            // the journal mode is only an optimization, the next start tries it again
        }
    }

    /// <inheritdoc />
    public IYafFullTextSearchSql FullTextSearch => null;

    /// <inheritdoc />
    public IYafMaintenanceSql Maintenance { get; } = new SqliteMaintenanceSql();

    /// <inheritdoc />
    public FormattableString TableExistsQuery(string table, string schema)
    {
        return $"SELECT COUNT(*) AS \"Value\" FROM sqlite_master WHERE type = 'table' AND name = {table}";
    }

    /// <summary>
    /// Whether a key is a keyword of Microsoft.Data.Sqlite.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsKeyword(string key)
    {
        try
        {
            _ = new SqliteConnectionStringBuilder()[key];

            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
