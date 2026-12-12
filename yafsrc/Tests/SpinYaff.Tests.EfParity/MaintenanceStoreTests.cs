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

namespace SpinYaff.Tests.EfParity;


using SpinYaff.Core.Context;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Data.EF.Stores;
using SpinYaff.Tests.EfParity.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Data.Stores;

/// <summary>
/// 50-12: the database tools of the host admin (version, size, fragmentation, shrink, re-index, recovery mode, run
/// SQL) on an installed forum. Their results were compared with the OrmLite tools until 50-14 removed them.
/// </summary>
[TestFixture]
[NonParallelizable]
public class MaintenanceStoreTests
{
    private string database;

    private ForumApplication forum;

    private IDatabaseMaintenanceStore ef;

    private static string ServerName => DatabaseServer.Current.Name switch { "SqlServer" => "Microsoft SQL Server", "MySql" => "MySQL", "Sqlite" => "SQLite", _ => "PostgreSQL" };

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.database = DatabaseServer.Current.CreateDatabase("yaf_maintenance");

        this.forum = await ForumApplication.InstallAsync(this.database);

        this.ef = BoardContext.Current.Get<IDatabaseMaintenanceStore>();

        this.ef.Should().BeOfType<EfDatabaseMaintenanceStore>();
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
        this.ef.ServerName.Should().Be(ServerName);
        this.ef.SupportsRecoveryMode.Should().Be(DatabaseServer.Current is SqlServerDatabaseServer);

        var version = await this.ef.GetVersionAsync();

        // the version of the server (on SQLite of the library)
        version.Should().MatchRegex($@"^{ServerName} \d+");

        (await this.ef.GetSizeAsync()).Should().BePositive();
    }

    [Test]
    public async Task The_Fragmentation_Has_A_Line_Per_Table()
    {
        var efInfo = await this.ef.GetFragmentationInfoAsync();

        if (DatabaseServer.Current is SqliteDatabaseServer)
        {
            // SQLite has no fragmentation statistics
            efInfo.Should().Be($"Not Supported by {ServerName} Server");

            return;
        }

        efInfo.Should().Contain(DatabaseServer.Current.Name switch { "SqlServer" => "TableName : yaf_Message ", "MySql" => ".yaf_Message ", _ => "tblname : yaf_Message " }).And.EndWith("\r\n");

        // the estimates (and on SQL Server the order, by the fragmentation) can change between the calls, the lines and their columns not
        Shape(efInfo).Should().BeEquivalentTo(Shape(await this.ef.GetFragmentationInfoAsync()));
    }

    [Test]
    public async Task Shrink_And_ReIndex_Run_And_The_Recovery_Mode_Is_Not_Supported()
    {
        if (DatabaseServer.Current is SqlServerDatabaseServer)
        {
            // DBCC SHRINKDATABASE returns a row (its first column the database id) only when it freed space: the
            // second shrink finds nothing left
            var shrunk = await this.ef.ShrinkAsync("yaf_");

            (await this.ef.ShrinkAsync("yaf_")).Should().BeOneOf([null, shrunk]);
        }
        else
        {
            await this.ef.Invoking(s => s.ShrinkAsync("yaf_")).Should().NotThrowAsync();
        }

        await this.ef.Invoking(s => s.ReIndexAsync("yaf_")).Should().NotThrowAsync();

        if (DatabaseServer.Current is SqlServerDatabaseServer)
        {
            await this.ef.Invoking(s => s.ChangeRecoveryModeAsync("SIMPLE")).Should().NotThrowAsync();

            return;
        }

        await this.ef.Invoking(s => s.ChangeRecoveryModeAsync("FULL")).Should().ThrowAsync<NotSupportedException>()
            .WithMessage($"Not Supported by {ServerName} Server");
        await this.ef.Invoking(s => s.ChangeRecoveryModeAsync("FULL; drop table x")).Should()
            .ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Test]
    public void Run_Sql_Gives_The_Result_Sets_Messages_And_Errors()
    {
        const string Query = """select 1 as "One", null as "Nothing", 'a"b' as "Quote" union all select 2, 'x', 'c'""";

        var efResult = this.ef.RunSql(Query, 30);

        efResult.Error.Should().BeNull();
        efResult.ResultSets.Should().ContainSingle().Which.Rows.Should().HaveCount(2);
        efResult.ToString().Should().StartWith("RowNumber,One,Nothing,Quote").And.Contain("\"1\",\"1\",\"\",\"a\"\"b\"")
            .And.Contain("\"2\",\"2\",\"x\",\"c\"");

        // MySQL quotes the names with backticks (no ANSI_QUOTES)
        var update = DatabaseServer.Current.Name == "MySql"
            ? "update `yaf_Board` set `Name` = `Name`"
            : """update "yaf_Board" set "Name" = "Name" """;

        this.ef.RunSql(update, 30).ToString().Should().Be("1 Record(s) Affected" + Environment.NewLine);

        var rows = DatabaseServer.Current.Name switch
        {
            "SqlServer" => "select value from generate_series(1, 1001)",
            "MySql" => "select 1 from information_schema.collations a, information_schema.collations b limit 1001",
            "Sqlite" => "with recursive n(x) as (select 1 union all select x + 1 from n where x < 1001) select x from n",
            _ => "select generate_series(1, 1001)"
        };

        this.ef.RunSql(rows, 30).ResultSets[0].Truncated.Should().BeTrue();

        const string Wrong = "select * from no_such_table";

        if (DatabaseServer.Current is SqliteDatabaseServer)
        {
            this.ef.RunSql(Wrong, 30).Error.Should().Contain("no such table: no_such_table");

            return;
        }

        this.ef.RunSql(Wrong, 30).Error.Should().Contain("no_such_table");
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

        public SpinYaff.Data.EF.YafDbNames Names => throw new NotSupportedException();

        public SpinYaff.Data.EF.YafDbContext CreateDbContext() => EfContexts.Create(connectionString);

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<SpinYaff.Data.EF.YafDbContext, Task<TResult>> action,
            System.Threading.CancellationToken token = default) => throw new NotSupportedException();

        public void ConfigureOptions(Microsoft.EntityFrameworkCore.DbContextOptionsBuilder options) => throw new NotSupportedException();

        public void Enlist(Microsoft.EntityFrameworkCore.DbContext context)
        {
            // no unit of work
        }
    }
}
