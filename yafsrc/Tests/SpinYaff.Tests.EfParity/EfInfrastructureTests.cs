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

using SpinYaff.Core.Context;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Tests.EfParity.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models;

/// <summary>
/// 50-05: the EF infrastructure in the forum: the context factory of the board configuration, the provider of the
/// database (registered by its module), transactions through the execution strategy.
/// </summary>
[TestFixture]
[NonParallelizable]
public class EfInfrastructureTests
{
    private string connectionString;

    private ForumApplication forum;

    [OneTimeSetUp]
    public async Task InstallAsync()
    {
        this.connectionString = DatabaseServer.Current.CreateDatabase("yaf_infra");
        this.forum = await ForumApplication.InstallAsync(this.connectionString);
    }

    [OneTimeTearDown]
    public async Task DropAsync()
    {
        if (this.forum != null)
        {
            await this.forum.DisposeAsync();
        }

        DatabaseServer.Current.DropDatabase(this.connectionString);
    }

    [Test]
    public async Task The_Factory_Of_The_Forum_Reads_The_Board()
    {
        var factory = BoardContext.Current.Get<IYafDbContextFactory>();

        factory.IsAvailable.Should().BeTrue();
        factory.Names.Table("Board").Should().Be("yaf_Board");

        await using var context = factory.CreateDbContext();

        context.ChangeTracker.QueryTrackingBehavior.Should().Be(QueryTrackingBehavior.NoTracking);
        (await context.Set<Board>().SingleAsync()).Name.Should().Be("Parity Forum");
    }

    [Test]
    public async Task A_Transaction_Commits_Or_Rolls_Back()
    {
        var factory = BoardContext.Current.Get<IYafDbContextFactory>();

        var failing = () => factory.ExecuteInTransactionAsync<int>(
            async context =>
            {
                await context.Set<Board>().ExecuteUpdateAsync(s => s.SetProperty(b => b.Name, "Rolled Back"));

                throw new InvalidOperationException("rollback");
            });

        await failing.Should().ThrowAsync<InvalidOperationException>();

        await using (var context = factory.CreateDbContext())
        {
            (await context.Set<Board>().SingleAsync()).Name.Should().Be("Parity Forum");
        }

        var updated = await factory.ExecuteInTransactionAsync(
            context => context.Set<Board>().ExecuteUpdateAsync(s => s.SetProperty(b => b.Name, "Committed")));

        updated.Should().Be(1);

        await using (var context = factory.CreateDbContext())
        {
            (await context.Set<Board>().SingleAsync()).Name.Should().Be("Committed");

            await context.Set<Board>().ExecuteUpdateAsync(s => s.SetProperty(b => b.Name, "Parity Forum"));
        }
    }
}
