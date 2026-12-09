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
using System.IO;

using SpinYaff.Data.EF;

/// <summary>
/// The database server of the tests (50-13): PostgreSQL by default, SQL Server, MySQL or SQLite with the environment
/// variable <c>YAF_TEST_PROVIDER</c> (<c>PostgreSQL</c>, <c>SqlServer</c>, <c>MySql</c>, <c>Sqlite</c>). Each fixture works on its own
/// database. Without a server the tests are ignored.
/// </summary>
public abstract class DatabaseServer
{
    /// <summary>
    /// Gets the server of the test run.
    /// </summary>
    public static DatabaseServer Current { get; } = Create(Environment.GetEnvironmentVariable("YAF_TEST_PROVIDER"));

    /// <summary>
    /// Gets the name of the provider (the file names of the snapshots and the expected differences).
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    /// Gets the provider name of the forum (<c>BoardConfiguration.ConnectionProviderName</c>).
    /// </summary>
    public abstract string ProviderName { get; }

    /// <summary>
    /// Gets the ADO.NET factory of the provider (all OrmLite providers of the test project register theirs, the last
    /// one wins).
    /// </summary>
    public abstract DbProviderFactory Factory { get; }

    /// <summary>
    /// Gets the EF provider.
    /// </summary>
    public abstract IYafDbProvider EfProvider { get; }

    /// <summary>
    /// Gets the connection string of the server, without a database.
    /// </summary>
    public abstract string ConnectionString { get; }

    /// <summary>
    /// Gets a value indicating whether the server is PostgreSQL.
    /// </summary>
    public bool IsPostgreSql => this is PostgreSqlDatabaseServer;

    /// <summary>
    /// Ignores a test that only runs on PostgreSQL.
    /// </summary>
    /// <param name="reason">Why.</param>
    public static void RequirePostgreSql(string reason)
    {
        if (!Current.IsPostgreSql)
        {
            Assert.Ignore($"PostgreSQL only: {reason}");
        }
    }

    /// <summary>
    /// Creates a new empty database, or ignores the test when there is no server.
    /// </summary>
    /// <param name="prefix">The prefix of the database name.</param>
    /// <returns>The connection string of the database.</returns>
    public virtual string CreateDatabase(string prefix)
    {
        var name = $"{prefix}_{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 33, 63)].ToLowerInvariant();

        try
        {
            this.ExecuteOnServer(this.CreateDatabaseSql(name));
        }
        catch (Exception exception) when (exception is DbException or System.Net.Sockets.SocketException or InvalidOperationException)
        {
            Assert.Ignore($"No {this.Name} server for the EF parity tests ({exception.Message}).");
        }

        return this.WithDatabase(this.ConnectionString, name);
    }

    /// <summary>
    /// Drops a database of the tests.
    /// </summary>
    /// <param name="connectionString">The connection string of the database.</param>
    public virtual void DropDatabase(string connectionString)
    {
        // YAF_TEST_KEEP_DATABASES=1 keeps the databases of a run to look at
        if (connectionString == null || Environment.GetEnvironmentVariable("YAF_TEST_KEEP_DATABASES") == "1")
        {
            return;
        }

        this.ClearPools();
        this.ExecuteOnServer(this.DropDatabaseSql(this.DatabaseName(connectionString)));
    }

    /// <summary>
    /// Replaces a database with a copy of another one.
    /// </summary>
    /// <param name="template">The connection string of the database copied.</param>
    /// <param name="target">The connection string of the copy.</param>
    public abstract void CopyDatabase(string template, string target);

    /// <summary>
    /// Opens a connection.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The open connection.</returns>
    public async Task<DbConnection> OpenAsync(string connectionString)
    {
        var connection = this.Factory.CreateConnection()!;

        connection.ConnectionString = connectionString;

        await connection.OpenAsync();

        return connection;
    }

    /// <summary>
    /// Clears the connection pools of the provider.
    /// </summary>
    public abstract void ClearPools();

    /// <summary>
    /// Gets the database of a connection string.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The database name.</returns>
    public string DatabaseName(string connectionString)
    {
        var builder = this.Factory.CreateConnectionStringBuilder()!;

        builder.ConnectionString = connectionString;

        return (string)builder[this.DatabaseKey];
    }

    /// <summary>
    /// Gets a connection string with another database.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <param name="database">The database.</param>
    /// <returns>The connection string.</returns>
    public string WithDatabase(string connectionString, string database)
    {
        var builder = this.Factory.CreateConnectionStringBuilder()!;

        builder.ConnectionString = connectionString;
        builder[this.DatabaseKey] = database;

        return builder.ConnectionString;
    }

    /// <summary>
    /// Quotes a name.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The quoted name.</returns>
    public abstract string Quote(string name);

    /// <summary>
    /// The text of a column value in the compared rows, where both engines store the same value in different text.
    /// </summary>
    /// <param name="value">The value as text.</param>
    /// <returns>The text to compare.</returns>
    public virtual string NormalizeCell(string value)
    {
        return value;
    }

    /// <summary>
    /// A known difference between the date OrmLite reads and the one EF reads (the EF date plus this value is a valid
    /// OrmLite date), zero if there is none.
    /// </summary>
    /// <param name="value">The date EF read.</param>
    /// <returns>The shift.</returns>
    public virtual TimeSpan OrmLiteDateShift(DateTime value)
    {
        return TimeSpan.Zero;
    }

    /// <summary>
    /// The SQL of the table names of the database (one column), ordered.
    /// </summary>
    public abstract string TablesSql { get; }

    /// <summary>
    /// The SQL of the column order per table: one row <c>table: column, column, ...</c> per table, without the
    /// history tables and the generated columns.
    /// </summary>
    public abstract string ColumnOrderSql { get; }

    /// <summary>
    /// Reads the schema of a database as facts (50-03).
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The facts.</returns>
    public abstract Task<SortedSet<string>> ReadSchemaAsync(string connectionString);

    /// <summary>
    /// Restores the 3.2.19 snapshot of the upgrade tests into an empty database.
    /// </summary>
    /// <param name="connectionString">The connection string of the database.</param>
    /// <returns>The task.</returns>
    public abstract Task RestoreSnapshotAsync(string connectionString);

    /// <summary>
    /// Creates the context of the migrations (the design-time factory of the provider).
    /// </summary>
    /// <returns>The context.</returns>
    public abstract YafDbContext CreateDesignTimeContext();

    /// <summary>
    /// Finds a snapshot of the upgrade tests.
    /// </summary>
    /// <param name="fileName">The file name, e.g. <c>3.2.19-PostgreSQL.sql.gz</c>.</param>
    /// <returns>The path.</returns>
    public static string FindSnapshot(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null)
        {
            var path = Path.Combine(directory.FullName, "Tests", "SpinYaff.Tests.UpgradeTests", "Snapshots", fileName);

            if (File.Exists(path))
            {
                return path;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("The snapshot of the upgrade tests was not found.", fileName);
    }

    /// <summary>
    /// Runs SQL on the server (without a database).
    /// </summary>
    /// <param name="sql">The SQL.</param>
    public void ExecuteOnServer(string sql)
    {
        using var connection = this.Factory.CreateConnection()!;

        connection.ConnectionString = this.ConnectionString;
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = sql;
        command.CommandTimeout = 300;
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Gets the key of the database in the connection string.
    /// </summary>
    protected abstract string DatabaseKey { get; }

    /// <summary>
    /// The SQL that creates a database.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The SQL.</returns>
    protected abstract string CreateDatabaseSql(string name);

    /// <summary>
    /// The SQL that drops a database.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The SQL.</returns>
    protected abstract string DropDatabaseSql(string name);

    /// <summary>
    /// Runs docker (the containers of the servers).
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    protected static void Docker(string arguments)
    {
        using var process = System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo("docker", arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            })!;

        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        _ = output.Result;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"docker {arguments}: {error}");
        }
    }

    private static DatabaseServer Create(string provider)
    {
        return provider?.ToLowerInvariant() switch
        {
            "sqlserver" => new SqlServerDatabaseServer(),
            "mysql" => new MySqlDatabaseServer(),
            "sqlite" => new SqliteDatabaseServer(),
            null or "" or "postgresql" => new PostgreSqlDatabaseServer(),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "YAF_TEST_PROVIDER: PostgreSQL, SqlServer, MySql or Sqlite")
        };
    }
}
