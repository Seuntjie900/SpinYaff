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

using SpinYaff.Tests.EfParity.TestInfrastructure;

/// <summary>
/// 50-02 step 3: the EF model on a database the OrmLite installer created: every entity can be read.
/// </summary>
[TestFixture]
[NonParallelizable]
public class EfModelSmokeTests
{
    private string connectionString;

    private ForumApplication forum;

    [OneTimeSetUp]
    public async Task InstallAsync()
    {
        this.connectionString = DatabaseServer.Current.CreateDatabase("yaf_smoke");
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
    public async Task Every_Entity_Can_Be_Read()
    {
        await using var context = EfContexts.Create(this.connectionString);

        var failures = new List<string>();

        foreach (var entityType in context.Model.GetEntityTypes())
        {
            try
            {
                var set = (IQueryable<object>)typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!
                    .MakeGenericMethod(entityType.ClrType).Invoke(context, null)!;

                await set.Take(1).ToListAsync();
            }
            catch (Exception exception)
            {
                failures.Add($"{entityType.ClrType.Name}: {exception.GetBaseException().Message}");
            }
        }

        failures.Should().BeEmpty();
        context.Model.GetEntityTypes().Should().HaveCount(68);
    }

    [Test]
    public async Task The_Installed_Board_Is_Read()
    {
        await using var context = EfContexts.Create(this.connectionString);

        var board = await context.Set<SpinYaff.Types.Models.Board>().SingleAsync();
        var admin = await context.Set<SpinYaff.Types.Models.User>().SingleAsync(u => u.Name == ForumApplication.AdminName);

        board.Name.Should().Be("Parity Forum");
        admin.Joined.Kind.Should().Be(DateTimeKind.Utc);
        admin.Joined.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(5));
    }
}
