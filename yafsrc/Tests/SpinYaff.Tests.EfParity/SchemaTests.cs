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

using System.IO;
using System.Text.Json;

using Autofac;

using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using SpinYaff.Core.Data;
using SpinYaff.Data.EF.Migrations;
using SpinYaff.Tests.EfParity.TestInfrastructure;

/// <summary>
/// 50-03: the schema of a new install, of a 3.2.19 database upgraded by the forum and of the schema the EF
/// migrations create. Every difference must be in <c>expected-differences.json</c>, with its reason. (Until 50-14 the
/// new install was also compared with an install of the OrmLite engine.)
/// </summary>
[TestFixture]
[NonParallelizable]
public class SchemaTests
{
    private readonly HashSet<ExpectedDifference> used = [];

    private IReadOnlyList<ExpectedDifference> expected;

    private string installDatabase;

    private string efDatabase;

    private string upgradedDatabase;

    private SortedSet<string> install;

    private SortedSet<string> ef;

    private SortedSet<string> upgraded;

    [OneTimeSetUp]
    public async Task CreateDatabasesAsync()
    {
        this.expected = JsonSerializer.Deserialize<List<ExpectedDifference>>(
            await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, $"expected-differences.{DatabaseServer.Current.Name}.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip });

        // A: a new install of the forum
        this.installDatabase = DatabaseServer.Current.CreateDatabase("yaf_schema_new");

        await using (await ForumApplication.InstallAsync(this.installDatabase))
        {
            this.install = await DatabaseServer.Current.ReadSchemaAsync(this.installDatabase);
        }

        // B: the EF migrations (50-04: the baseline with the views) on an empty database
        this.efDatabase = DatabaseServer.Current.CreateDatabase("yaf_schema_ef");

        await using (var context = EfContexts.Create(this.efDatabase))
        {
            YafMigrator.Migrate(context);
        }

        this.ef = await DatabaseServer.Current.ReadSchemaAsync(this.efDatabase);

        // C: the 3.2.19 snapshot of the upgrade tests, upgraded by the first request of the forum: the legacy upgrade
        // steps (OrmLite), then the baseline is stamped (50-04)
        this.upgradedDatabase = DatabaseServer.Current.CreateDatabase("yaf_schema_upg");
        await DatabaseServer.Current.RestoreSnapshotAsync(this.upgradedDatabase);

        await using (var forum = await ForumApplication.StartAsync(this.upgradedDatabase))
        {
            await RequestAsync(forum);
        }

        this.upgraded = await DatabaseServer.Current.ReadSchemaAsync(this.upgradedDatabase);
    }

    [OneTimeTearDown]
    public void DropDatabases()
    {
        DatabaseServer.Current.DropDatabase(this.installDatabase);
        DatabaseServer.Current.DropDatabase(this.efDatabase);
        DatabaseServer.Current.DropDatabase(this.upgradedDatabase);
    }

    [Test]
    [Order(1)]
    public void A_New_Install_Has_The_Schema_Of_The_EF_Migrations()
    {
        var differences = SchemaSnapshot.Diff("NewInstall", this.install, "EF", this.ef, [], new HashSet<ExpectedDifference>());

        differences.Should().BeEmpty(string.Join(Environment.NewLine, differences));
        this.install.Should().Contain(f => f.StartsWith("table ", StringComparison.Ordinal));
    }

    [Test]
    [Order(2)]
    public async Task An_Upgraded_Database_Has_The_Schema_Of_A_New_Install_And_Stamps_The_Baseline()
    {
        var differences = SchemaSnapshot.Diff("Upgraded", this.upgraded, "NewInstall", this.install, this.expected, this.used);

        differences.Should().BeEmpty(string.Join(Environment.NewLine, differences));

        await using var context = EfContexts.Create(this.upgradedDatabase);

        (await context.Database.GetAppliedMigrationsAsync()).Should().Equal(context.Database.GetMigrations());
    }

    [Test]
    [Order(3)]
    public async Task The_EF_Model_Reads_Every_Mapped_Column_Of_The_Upgraded_Database()
    {
        await using var context = EfContexts.Create(this.upgradedDatabase);
        await using var connection = await DatabaseServer.Current.OpenAsync(this.upgradedDatabase);

        var missing = new List<string>();

        foreach (var entityType in context.Model.GetEntityTypes())
        {
            var name = entityType.GetTableName() ?? entityType.GetViewName();
            var storeObject = entityType.GetTableName() != null
                                  ? StoreObjectIdentifier.Table(name!, entityType.GetSchema())
                                  : StoreObjectIdentifier.View(name!, entityType.GetViewSchema());

            await using var command = connection.CreateCommand();
            command.CommandText = $"select * from {DatabaseServer.Current.Quote(name!)} where 1 = 0";
            await using var reader = await command.ExecuteReaderAsync();

            var columns = (await reader.GetColumnSchemaAsync()).Select(c => c.ColumnName).ToHashSet(StringComparer.Ordinal);

            missing.AddRange(
                entityType.GetProperties()
                    .Select(p => p.GetColumnName(storeObject))
                    .Where(column => column != null && !columns.Contains(column))
                    .Select(column => $"{name}.{column}"));
        }

        missing.Should().BeEmpty();

        // and every entity can be read
        foreach (var entityType in context.Model.GetEntityTypes())
        {
            var set = (IQueryable<object>)typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!
                .MakeGenericMethod(entityType.ClrType).Invoke(context, null)!;

            await set.Take(1).ToListAsync();
        }
    }

    [Test]
    [Order(4)]
    public void Every_Expected_Difference_Is_Still_A_Difference()
    {
        this.expected.Except(this.used).Select(e => $"{e.Only}: {e.Pattern}").Should().BeEmpty(
            "an expected difference that no longer occurs is removed from expected-differences.json");
    }

    /// <summary>
    /// The first request of the forum: it upgrades the database.
    /// </summary>
    /// <param name="forum">The forum.</param>
    /// <returns>The task.</returns>
    private async static Task RequestAsync(ForumApplication forum)
    {
        using var client = forum.App.GetTestServer().CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36");
        using var response = await client.GetAsync("/");

        var body = await response.Content.ReadAsStringAsync();

        // the test host has no pages (404): the upgrade is the middleware before them
        ((int)response.StatusCode).Should().BeLessThan(500, body[..Math.Min(body.Length, 3000)]);
    }
}
