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

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using SpinYaff.Data.EF;
using SpinYaff.Data.EF.Migrations;
using SpinYaff.Tests.EfParity.TestInfrastructure;

/// <summary>
/// 50-04: the EF migrations of the PostgreSQL provider.
/// </summary>
[TestFixture]
[NonParallelizable]
public class MigrationTests
{
    [Test]
    public void The_Migrations_Have_Every_Change_Of_The_Model()
    {
        // the model of the migrations has the placeholder qualifier (the design-time factory of the provider)
        using var context = DatabaseServer.Current.CreateDesignTimeContext();

        context.Database.HasPendingModelChanges().Should().BeFalse(
            $"a change of the model needs a migration: dotnet ef migrations add <Name> -p SpinYaff.Data/SpinYaff.Data.EF.{DatabaseServer.Current.Name} -s SpinYaff.Data/SpinYaff.Data.EF.{DatabaseServer.Current.Name} -o Migrations");
    }

    [Test]
    public void The_Migrations_Have_No_Literal_Qualifier()
    {
        using var context = DatabaseServer.Current.CreateDesignTimeContext();

        var assembly = context.GetService<IMigrationsAssembly>();

        assembly.Migrations.Should().NotBeEmpty();

        foreach (var (id, type) in assembly.Migrations)
        {
            var migration = assembly.CreateMigration(type, context.Database.ProviderName!);

            migration.Should().BeAssignableTo<YafMigration>($"{id} puts the names of the forum in");

            var text = string.Join(
                Environment.NewLine,
                migration.UpOperations.Concat(migration.DownOperations).Select(Describe));

            text.Should().NotContain("yaf_", $"{id} takes the qualifier at runtime");
            text.Should().Contain(YafMigrationNames.Placeholder);
        }
    }

    /// <summary>
    /// A forum with another qualifier gets the same schema with its names. (The qualifier has the length of
    /// <c>yaf_</c>: PostgreSQL cuts the long names at 63 characters.) Two qualifiers can not share one PostgreSQL
    /// schema: the index names have no qualifier (<c>idx_achievement_boardid</c>, as the OrmLite installer creates
    /// them), and PostgreSQL index names are unique in a schema.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task Another_Qualifier_Gets_The_Same_Schema()
    {
        var snapshots = new Dictionary<string, SortedSet<string>>();

        foreach (var qualifier in new[] { "yaf_", "Ab1_" })
        {
            var database = DatabaseServer.Current.CreateDatabase("yaf_migrations");

            try
            {
                await using var context = EfContexts.Create(database, qualifier);

                YafMigrator.Migrate(context);

                (await context.Database.GetAppliedMigrationsAsync()).Should().Equal(context.Database.GetMigrations());
                (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();

                // the views work with the tables of the qualifier
                await context.Set<SpinYaff.Types.Models.VAccess>().Take(1).ToListAsync();

                snapshots[qualifier] = await DatabaseServer.Current.ReadSchemaAsync(database);
            }
            finally
            {
                DatabaseServer.Current.DropDatabase(database);
            }
        }

        snapshots["Ab1_"].Should().Contain(f => f.StartsWith("table Ab1_Topic", StringComparison.Ordinal));
        snapshots["Ab1_"].Should().Contain(f => f.StartsWith("view Ab1_vaccess", StringComparison.Ordinal));

        snapshots["Ab1_"]
            .Select(f => f.Replace("Ab1_", "yaf_", StringComparison.Ordinal).Replace("ab1_", "yaf_", StringComparison.Ordinal))
            .Select(Unquote)
            .Should().BeEquivalentTo(snapshots["yaf_"].Select(Unquote));

        // PostgreSQL prints a lower-case name in a view without quotes, a mixed-case one with them
        static string Unquote(string fact) =>
            System.Text.RegularExpressions.Regex.Replace(fact, "\"(yaf_[a-z_]+)\"", "$1");
    }

    [Test]
    public async Task The_Baseline_Can_Be_Reverted()
    {
        var database = DatabaseServer.Current.CreateDatabase("yaf_migrations_down");

        try
        {
            await using var context = EfContexts.Create(database);

            YafMigrator.Migrate(context);

            using (YafMigrationNames.Use(context.Names))
            {
                await context.GetService<IMigrator>().MigrateAsync(Migration.InitialDatabase);
            }

            // only the empty history table is left
            (await DatabaseServer.Current.ReadSchemaAsync(database)).Should()
                .OnlyContain(f => f.Contains("__EFMigrationsHistory", StringComparison.Ordinal));
        }
        finally
        {
            DatabaseServer.Current.DropDatabase(database);
        }
    }

    private static string Describe(object operation)
    {
        return string.Join(
            "; ",
            operation.GetType().GetProperties()
                .Where(p => p.GetIndexParameters().Length == 0)
                .Select(p => p.GetValue(operation))
                .SelectMany(v => v is System.Collections.IEnumerable items and not string ? items.Cast<object>().Select(i => i is Microsoft.EntityFrameworkCore.Migrations.Operations.MigrationOperation o ? Describe(o) : i?.ToString()) : [v?.ToString()]));
    }
}
