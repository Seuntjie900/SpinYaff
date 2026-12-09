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

using Npgsql;

using SpinYaff.Data.EF;
using SpinYaff.Data.EF.PostgreSQL;

/// <summary>
/// The PostgreSQL server of the tests: the connection string is in the environment variable <c>YAF_TEST_POSTGRES</c>
/// (without a database), by default a local server on port 55432
/// (<c>docker run -d -p 55432:5432 -e POSTGRES_PASSWORD=yafpass postgres:17-alpine</c>).
/// </summary>
public sealed class PostgreSqlDatabaseServer : DatabaseServer
{
    /// <summary>
    /// The default connection string.
    /// </summary>
    public const string DefaultConnectionString = "Host=localhost;Port=55432;Username=postgres;Password=yafpass";

    /// <inheritdoc />
    public override string Name => "PostgreSQL";

    /// <inheritdoc />
    public override string ProviderName => PostgreSqlYafDbProvider.Name;

    /// <inheritdoc />
    public override DbProviderFactory Factory => NpgsqlFactory.Instance;

    /// <inheritdoc />
    public override IYafDbProvider EfProvider { get; } = new PostgreSqlYafDbProvider();

    /// <inheritdoc />
    public override string ConnectionString =>
        Environment.GetEnvironmentVariable("YAF_TEST_POSTGRES") is { Length: > 0 } value ? value : DefaultConnectionString;

    /// <inheritdoc />
    public override string TablesSql =>
        "select table_name from information_schema.tables where table_schema = current_schema() and table_type = 'BASE TABLE' order by table_name";

    /// <inheritdoc />
    public override string ColumnOrderSql =>
        """
        select c.table_name || ': ' || string_agg(c.column_name, ', ' order by c.ordinal_position)
        from information_schema.columns c
        join information_schema.tables t on t.table_schema = c.table_schema and t.table_name = c.table_name
        where c.table_schema = 'public' and t.table_type = 'BASE TABLE' and c.table_name not like '%EFMigrationsHistory' and c.table_name <> 'yaf_Migration'
          and c.is_generated = 'NEVER'
        group by c.table_name
        order by c.table_name
        """;

    /// <inheritdoc />
    protected override string DatabaseKey => "Database";

    /// <inheritdoc />
    public override void CopyDatabase(string template, string target)
    {
        this.ClearPools();
        this.ExecuteOnServer(
            $"""DROP DATABASE IF EXISTS "{this.DatabaseName(target)}" WITH (FORCE); CREATE DATABASE "{this.DatabaseName(target)}" TEMPLATE "{this.DatabaseName(template)}";""");
    }

    /// <inheritdoc />
    public override void ClearPools()
    {
        NpgsqlConnection.ClearAllPools();
    }

    /// <inheritdoc />
    public override string Quote(string name)
    {
        return $"\"{name}\"";
    }

    /// <inheritdoc />
    public override Task<SortedSet<string>> ReadSchemaAsync(string connectionString)
    {
        return SchemaSnapshot.ReadAsync(connectionString);
    }

    /// <inheritdoc />
    public override Task RestoreSnapshotAsync(string connectionString)
    {
        return PostgreSqlDump.RestoreAsync(connectionString, FindSnapshot("3.2.19-PostgreSQL.sql.gz"));
    }

    /// <inheritdoc />
    public override YafDbContext CreateDesignTimeContext()
    {
        return new PostgreSqlDesignTimeFactory().CreateDbContext([]);
    }

    /// <inheritdoc />
    protected override string CreateDatabaseSql(string name)
    {
        return $"CREATE DATABASE \"{name}\"";
    }

    /// <inheritdoc />
    protected override string DropDatabaseSql(string name)
    {
        return $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)";
    }
}
