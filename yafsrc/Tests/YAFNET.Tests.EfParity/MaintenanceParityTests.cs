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

namespace YAF.Tests.EfParity;

using Autofac;

using YAF.Core.Context;
using YAF.Core.Data;
using YAF.Core.Data.OrmLite;
using YAF.Data.EF.Infrastructure;
using YAF.Data.EF.Stores;
using YAF.Tests.EfParity.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Data.Stores;

/// <summary>
/// 50-12: the database tools of the host admin (version, size, fragmentation, shrink, re-index, recovery mode, run
/// SQL) give the same results on both engines, on one database installed on the EF engine.
/// </summary>
[TestFixture]
[NonParallelizable]
public class MaintenanceParityTests
{
    private string database;

    private ForumApplication forum;

    private IDatabaseMaintenanceStore ormLite;

    private IDatabaseMaintenanceStore ef;

    private static string ServerName => DatabaseServer.Current.Name switch { "SqlServer" => "Microsoft SQL Server", "MySql" => "MySQL", "Sqlite" => "SQLite", _ => "PostgreSQL" };

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.database = DatabaseServer.Current.CreateDatabase("yaf_maintenance");

        var selector = new ParityForum.ParityEngineSelector { Engine = DataEngines.EF };

        this.forum = await ForumApplication.InstallAsync(
            this.database,
            builder => builder.RegisterInstance(selector).As<IDataEngineSelector>());

        var locator = BoardContext.Current;

        this.ormLite = new OrmLiteDatabaseMaintenanceStore(locator.Get<IDbAccess>());
        this.ef = new EfDatabaseMaintenanceStore(locator.Get<IYafDbContextFactory>());

        DataEngineStores.Resolve<IDatabaseMaintenanceStore>(locator.Get<IComponentContext>()).Should()
            .BeOfType<EfDatabaseMaintenanceStore>("the forum runs on the EF engine");
    }

    [OneTimeTearDown]
    public async Task DropAsync()
    {
        if (this.forum != null)
        {
            await this.forum.DisposeAsync();
        }

        DatabaseServer.Current.ClearPools();
        DatabaseServer.Current.DropDatabase(this.database);
    }

    [Test]
    public async Task The_Server_Its_Version_And_The_Size()
    {
        this.ef.ServerName.Should().Be(ServerName).And.Be(this.ormLite.ServerName);
        this.ef.SupportsRecoveryMode.Should().Be(DatabaseServer.Current is SqlServerDatabaseServer).And.Be(this.ormLite.SupportsRecoveryMode);

        var version = await this.ef.GetVersionAsync();

        if (DatabaseServer.Current is SqliteDatabaseServer)
        {
            // the version of the SQLite library: EF's Microsoft.Data.Sqlite and OrmLite's System.Data.SQLite bring their own
            version.Should().StartWith($"{ServerName} 3.");
            (await this.ormLite.GetVersionAsync()).Should().StartWith($"{ServerName} 3.");
        }
        else
        {
            version.Should().StartWith($"{ServerName} ").And.Be(await this.ormLite.GetVersionAsync());
        }

        var size = await this.ef.GetSizeAsync();

        size.Should().BePositive().And.Be(await this.ormLite.GetSizeAsync());
    }

    [Test]
    public async Task The_Fragmentation_Has_A_Line_Per_Table()
    {
        var efInfo = await this.ef.GetFragmentationInfoAsync();
        var ormLiteInfo = await this.ormLite.GetFragmentationInfoAsync();

        if (DatabaseServer.Current is SqliteDatabaseServer)
        {
            // SQLite has no fragmentation statistics
            efInfo.Should().Be($"Not Supported by {ServerName} Server").And.Be(ormLiteInfo);

            return;
        }

        efInfo.Should().Contain(DatabaseServer.Current.Name switch { "SqlServer" => "TableName : yaf_Message ", "MySql" => ".yaf_Message ", _ => "tblname : yaf_Message " }).And.EndWith("\r\n");

        // the estimates (and on SQL Server the order, by the fragmentation) can change between the calls, the lines and their columns not
        Shape(efInfo).Should().BeEquivalentTo(Shape(ormLiteInfo));
    }

    [Test]
    public async Task Shrink_And_ReIndex_Run_And_The_Recovery_Mode_Is_Not_Supported()
    {
        if (DatabaseServer.Current is SqlServerDatabaseServer)
        {
            // DBCC SHRINKDATABASE returns a row (its first column the database id) only when it freed space: the
            // second shrink finds nothing left
            var shrunk = await this.ef.ShrinkAsync("yaf_");

            (await this.ormLite.ShrinkAsync("yaf_")).Should().BeOneOf([null, shrunk]);
            (await this.ef.ShrinkAsync("yaf_")).Should().BeOneOf([null, shrunk]);
        }
        else
        {
            (await this.ef.ShrinkAsync("yaf_")).Should().Be(await this.ormLite.ShrinkAsync("yaf_"));
        }

        (await this.ef.ReIndexAsync("yaf_")).Should().Be(await this.ormLite.ReIndexAsync("yaf_"));

        if (DatabaseServer.Current is SqlServerDatabaseServer)
        {
            (await this.ef.ChangeRecoveryModeAsync("SIMPLE")).Should().Be(await this.ormLite.ChangeRecoveryModeAsync("SIMPLE"));

            return;
        }

        await this.ef.Invoking(s => s.ChangeRecoveryModeAsync("FULL")).Should().ThrowAsync<NotSupportedException>()
            .WithMessage($"Not Supported by {ServerName} Server");
        await this.ormLite.Invoking(s => s.ChangeRecoveryModeAsync("FULL")).Should().ThrowAsync<NotSupportedException>()
            .WithMessage($"Not Supported by {ServerName} Server");
        await this.ef.Invoking(s => s.ChangeRecoveryModeAsync("FULL; drop table x")).Should()
            .ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Test]
    public void Run_Sql_Gives_The_Same_Result_Sets_Messages_And_Errors()
    {
        const string Query = """select 1 as "One", null as "Nothing", 'a"b' as "Quote" union all select 2, 'x', 'c'""";

        var efResult = this.ef.RunSql(Query, 30);

        efResult.Error.Should().BeNull();
        efResult.ResultSets.Should().ContainSingle().Which.Rows.Should().HaveCount(2);
        efResult.ToString().Should().Be(this.ormLite.RunSql(Query, 30).ToString());

        // MySQL quotes the names with backticks (no ANSI_QUOTES)
        var update = DatabaseServer.Current.Name == "MySql"
            ? "update `yaf_Board` set `Name` = `Name`"
            : """update "yaf_Board" set "Name" = "Name" """;

        this.ef.RunSql(update, 30).ToString().Should().Be("1 Record(s) Affected" + Environment.NewLine)
            .And.Be(this.ormLite.RunSql(update, 30).ToString());

        var rows = DatabaseServer.Current.Name switch
        {
            "SqlServer" => "select value from generate_series(1, 1001)",
            "MySql" => "select 1 from information_schema.collations a, information_schema.collations b limit 1001",
            "Sqlite" => "with recursive n(x) as (select 1 union all select x + 1 from n where x < 1001) select x from n",
            _ => "select generate_series(1, 1001)"
        };

        this.ef.RunSql(rows, 30).ResultSets[0].Truncated.Should().BeTrue();
        this.ef.RunSql(rows, 30).ToString().Should().Be(this.ormLite.RunSql(rows, 30).ToString());

        const string Wrong = "select * from no_such_table";

        if (DatabaseServer.Current is SqliteDatabaseServer)
        {
            // the libraries word the error of SQLite differently
            this.ef.RunSql(Wrong, 30).Error.Should().Contain("no such table: no_such_table");
            this.ormLite.RunSql(Wrong, 30).Error.Should().Contain("no such table: no_such_table");

            return;
        }

        this.ef.RunSql(Wrong, 30).Error.Should().Contain("no_such_table").And.Be(this.ormLite.RunSql(Wrong, 30).Error);
    }

    [Test]
    public void The_Connection_Test_Gives_The_Error_Of_The_Database()
    {
        var store = new EfDatabaseSchemaStore(BoardContext.Current.Get<IYafDbContextFactory>());

        store.TestConnection(out var message).Should().BeTrue();
        message.Should().BeEmpty();

        if (DatabaseServer.Current is SqliteDatabaseServer)
        {
            // SQLite creates a missing database file: a file in a missing folder can't be opened
            var unreachable = DatabaseServer.Current.WithDatabase(
                this.database,
                System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"yaf_no_such_folder_{Guid.NewGuid():N}", "yaf.db"));

            new EfDatabaseSchemaStore(new Contexts(unreachable)).TestConnection(out message).Should().BeFalse();
            message.Should().Contain("unable to open database file");

            return;
        }

        var missing = DatabaseServer.Current.WithDatabase(this.database, "yaf_no_such_database");
        new EfDatabaseSchemaStore(new Contexts(missing)).TestConnection(out message).Should().BeFalse();
        message.Should().Contain("yaf_no_such_database");
    }

    /// <summary>
    /// The lines of the fragmentation info without the values: the table and the column names.
    /// </summary>
    /// <param name="info">The info.</param>
    /// <returns>One entry per line.</returns>
    private static List<string> Shape(string info)
    {
        return
        [
            .. info.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Select(
                line => string.Join(
                    ",",
                    System.Text.RegularExpressions.Regex.Matches(line, @"(\w+) : (yaf_\w+ )?").Select(m => m.Value.Trim())))
        ];
    }

    /// <summary>
    /// The contexts of a connection string.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    private sealed class Contexts(string connectionString) : IYafDbContextFactory
    {
        public bool IsAvailable => true;

        public YAF.Data.EF.YafDbNames Names => throw new NotSupportedException();

        public YAF.Data.EF.YafDbContext CreateDbContext() => EfContexts.Create(connectionString);

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<YAF.Data.EF.YafDbContext, Task<TResult>> action,
            System.Threading.CancellationToken token = default) => throw new NotSupportedException();
    }
}
