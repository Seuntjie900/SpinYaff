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

using Autofac;
using Autofac.Builder;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

using Sample.HelloExtension;
using Sample.HelloExtension.Data;

using SpinYaff.Core.Context;
using SpinYaff.Core.Extensibility;
using SpinYaff.Core.Extensions;
using SpinYaff.Data.EF;
using SpinYaff.Tests.EfParity.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models;

/// <summary>
/// 50-15: the tables of an extension (the sample extension, <see cref="HelloDbContext"/>) on the forum's database:
/// its migrations, generated with SQLite, run on every provider; it joins the forum's tables; the unit of work spans
/// the forum stores and the extension context.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ExtensionDataTests
{
    private string database;

    private ForumApplication forum;

    private int adminId;

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.database = DatabaseServer.Current.CreateDatabase("yaf_extdata");

        // the registrations of AddDbContext<HelloDbContext>(), without the static registry of the extensions (the other
        // fixtures run without the extension)
        var services = new ServiceCollection();

        new ForumExtensionBuilder(new HelloExtension(), services, new ForumExtensionRegistry()).AddDbContext<HelloDbContext>();

        this.forum = await ForumApplication.InstallAsync(this.database, builder => Register(builder, services));

        // what InitializeDb does on every start: the migrations of the extension, then its install for the boards
        await new ForumExtensionInstaller(BoardContext.Current.ServiceLocator).RunAsync([new HelloExtension()]);

        this.adminId = BoardContext.Current.GetRepository<User>().GetSingle(u => u.Name == ForumApplication.AdminName).ID;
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
    public async Task The_Migrations_Create_The_Tables_Of_The_Extension_With_The_Qualifier()
    {
        var tables = await this.TablesAsync();

        tables.Should().Contain(["yaf_Hello_Greeting", "yaf___EFMigrationsHistory_Hello", "yaf___EFMigrationsHistory", "yaf_User"]);

        // the forum's tables are not the extension's: its history table has its own migrations only
        await using var context = Factory.CreateDbContext();

        (await context.Database.GetAppliedMigrationsAsync()).Should().ContainSingle().Which.Should().EndWith("_Initial");
        (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();

        // a second run (the next start) changes nothing
        await new ForumExtensionInstaller(BoardContext.Current.ServiceLocator).RunAsync([new HelloExtension()]);

        (await this.TablesAsync()).Should().BeEquivalentTo(tables);
    }

    [Test]
    public void The_Model_Has_No_Changes_The_Migrations_Lack()
    {
        // the design-time context the migrations are generated with
        using var context = new HelloDesignTimeFactoryAccessor().Create();

        context.Database.HasPendingModelChanges().Should().BeFalse();

        // only the forum entity the extension uses, read-only
        var model = context.GetService<IDesignTimeModel>().Model;
        var user = model.FindEntityType(typeof(User));

        user.Should().NotBeNull();
        user!.IsTableExcludedFromMigrations().Should().BeTrue();
        model.FindEntityType(typeof(Topic)).Should().BeNull();
        model.FindEntityType(typeof(Greeting))!.GetTableName().Should().Be("{YafQ}Hello_Greeting");
    }

    [Test]
    public async Task The_Extension_Writes_Its_Table_And_Joins_The_Users_Of_The_Forum()
    {
        await using (var context = Factory.CreateDbContext())
        {
            context.Greetings.Add(new Greeting { BoardID = 1, UserID = this.adminId, Text = "Join me", Created = DateTime.UtcNow });

            await context.SaveChangesAsync();
        }

        await using (var context = Factory.CreateDbContext())
        {
            var names = await context.Greetings.Where(g => g.Text == "Join me")
                            .Join(context.Users, g => g.UserID, u => u.ID, (g, u) => u.Name)
                            .ToListAsync();

            names.Should().Equal(ForumApplication.AdminName);
        }
    }

    [Test]
    public async Task The_Unit_Of_Work_Commits_The_Forum_And_The_Extension_Together()
    {
        var unitOfWork = BoardContext.Current.Get<IYafUnitOfWork>();

        await unitOfWork.ExecuteAsync(
            async token =>
            {
                await BoardContext.Current.GetRepository<Registry>().InsertAsync(new Registry { Name = "hello.uow.commit", Value = "1", BoardID = 1 }, token: token);

                await using var context = Factory.CreateDbContext();

                context.Greetings.Add(new Greeting { BoardID = 1, UserID = this.adminId, Text = "Committed", Created = DateTime.UtcNow });

                await context.SaveChangesAsync(token);
            });

        (await this.CountAsync("hello.uow.commit", "Committed")).Should().Be((1, 1));
    }

    [Test]
    public async Task The_Unit_Of_Work_Rolls_Back_The_Forum_And_The_Extension_Together()
    {
        var unitOfWork = BoardContext.Current.Get<IYafUnitOfWork>();

        var run = () => unitOfWork.ExecuteAsync(
            async token =>
            {
                await BoardContext.Current.GetRepository<Registry>().InsertAsync(new Registry { Name = "hello.uow.rollback", Value = "1", BoardID = 1 }, token: token);

                // a unit of work in the unit of work is part of it
                await unitOfWork.ExecuteAsync(
                    async inner =>
                    {
                        await using var context = Factory.CreateDbContext();

                        context.Greetings.Add(new Greeting { BoardID = 1, UserID = this.adminId, Text = "Rolled back", Created = DateTime.UtcNow });

                        await context.SaveChangesAsync(inner);
                    },
                    token);

                // the writes are visible inside
                (await BoardContext.Current.GetRepository<Registry>().CountAsync(r => r.Name == "hello.uow.rollback")).Should().Be(1);

                throw new InvalidOperationException("Roll back");
            });

        await run.Should().ThrowAsync<InvalidOperationException>().WithMessage("Roll back");

        (await this.CountAsync("hello.uow.rollback", "Rolled back")).Should().Be((0, 0));
    }

    private static IYafExtensionDbContextFactory<HelloDbContext> Factory =>
        BoardContext.Current.Get<IYafExtensionDbContextFactory<HelloDbContext>>();

    /// <summary>
    /// Registers the services of a service collection (factories only) in the container of the forum.
    /// </summary>
    private static void Register(ContainerBuilder builder, IServiceCollection services)
    {
        foreach (var descriptor in services)
        {
            var factory = descriptor.ImplementationFactory!;

            builder.RegisterComponent(
                RegistrationBuilder.ForDelegate(descriptor.ServiceType, (c, _) => factory(c.Resolve<IServiceProvider>()))
                    .As(descriptor.ServiceType)
                    .SingleInstance()
                    .CreateRegistration());
        }
    }

    private async Task<(long Registry, long Greetings)> CountAsync(string registryName, string text)
    {
        var registry = await BoardContext.Current.GetRepository<Registry>().CountAsync(r => r.Name == registryName);

        await using var context = Factory.CreateDbContext();

        return (registry, await context.Greetings.LongCountAsync(g => g.Text == text));
    }

    private async Task<List<string>> TablesAsync()
    {
        await using var connection = await DatabaseServer.Current.OpenAsync(this.database);
        await using var command = connection.CreateCommand();

        command.CommandText = DatabaseServer.Current.TablesSql;

        var tables = new List<string>();

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    /// <summary>
    /// The design-time factory of the sample (internal to it).
    /// </summary>
    private sealed class HelloDesignTimeFactoryAccessor
    {
        public HelloDbContext Create() =>
            new(SpinYaff.Data.EF.Sqlite.SqliteYafDesignTime.CreateOptions<HelloDbContext>(HelloExtension.ExtensionName));
    }
}
