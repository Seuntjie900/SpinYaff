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

namespace SpinYaff.Tests.Services.Admin;

using System;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.InputModels;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// <see cref="ITestDataService"/>: the test data generator.
/// </summary>
[TestFixture]
public class TestDataServiceTests : ServiceTestBase
{
    private ITestDataService TestData => this.Resolve<ITestDataService>();

    [Test]
    public async Task Only_Host_Admins_Generate_Test_Data()
    {
        this.TestData.Invoking(t => t.GetCategories(this.Actors.Admin)).Should().Throw<UnauthorizedAccessException>();
        await this.TestData.Invoking(t => t.CreateAsync(this.Actors.Admin, new TestDataInputModel()))
            .Should().ThrowAsync<UnauthorizedAccessException>();

        this.TestData.GetCategories(this.Actors.HostAdmin).Should().NotBeEmpty();
        using var db = this.Database.Open();

        var categoryId = db.SingleById<Forum>(this.Actors.ForumId).CategoryID;

        this.TestData.GetForums(this.Actors.HostAdmin, categoryId).Should().Contain(f => f.ForumID == this.Actors.ForumId);
    }

    [Test]
    public async Task Create_Private_Messages()
    {
        var input = new TestDataInputModel { PMessagesNumber = 3, From = "Unknown", To = "Unknown" };

        var unknown = await this.TestData.CreateAsync(this.Actors.HostAdmin, input);

        unknown.Notices.Should().ContainSingle().Which.Text.Should().Contain("'from'");
        unknown.Text.Should().Contain("0 Private Messages");

        string memberName;

        using (var db = this.Database.Open())
        {
            memberName = db.SingleById<User>(this.Actors.MemberId).Name;
        }

        var report = await this.TestData.CreateAsync(
            this.Actors.HostAdmin,
            new TestDataInputModel { PMessagesNumber = 3, From = memberName, To = memberName, PMessageText = "Hi" });

        report.Notices.Should().BeEmpty();
        report.Text.Should().Contain("3 Private Messages");

        using var db2 = this.Database.Open();

        db2.Count<PrivateMessage>(m => m.FromUserId == this.Actors.MemberId).Should().Be(3);
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<TestDataService>().As<ITestDataService>().InstancePerLifetimeScope();
    }
}
