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
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using NSubstitute;


using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// <see cref="IAdminDashboardService"/>: the admin dashboard.
/// </summary>
[TestFixture]
public class AdminDashboardServiceTests : ServiceTestBase
{
    private IAspNetUsersHelper users;

    private IAdminDashboardService Dashboard => this.Resolve<IAdminDashboardService>();

    [Test]
    public void Host_Admins_Use_All_Pages()
    {
        this.Dashboard.HasPageAccess(this.Actors.HostAdmin, ForumPages.Admin_Users).Should().BeTrue();
        this.Dashboard.HasPageAccess(this.Actors.Admin, ForumPages.Admin_Users).Should().BeFalse();

        using (var db = this.Database.Open())
        {
            db.Insert(new AdminPageUserAccess { UserID = this.Actors.AdminId, PageName = nameof(ForumPages.Admin_Users), ReadAccess = true });
        }

        this.Dashboard.HasPageAccess(this.Actors.Admin, ForumPages.Admin_Users).Should().BeTrue();
    }

    [Test]
    public async Task The_Unapproved_Users_Of_The_Board()
    {
        var older = this.Database.AddUser("Older", u => { u.Flags = 0; u.Joined = DateTime.UtcNow.AddDays(-2); });
        var newer = this.Database.AddUser("Newer", u => u.Flags = 0);
        var other = this.Database.AddUser("Other", u => { u.Flags = 0; u.BoardID = 2; });

        (await this.Dashboard.GetUnapprovedUsersAsync(this.Actors.Admin)).Select(u => u.ID)
            .Should().Equal(newer, older);

        // approved users and users of another board are not approved (again)
        (await this.Dashboard.ApproveAsync(this.Actors.Admin, other)).Should().BeFalse();
        (await this.Dashboard.ApproveAsync(this.Actors.Admin, this.Actors.MemberId)).Should().BeFalse();
        (await this.Dashboard.ResendVerificationAsync(this.Actors.Admin, other)).Failure
            .Should().Be(ServiceFailure.AccessDenied);

        (await this.Dashboard.ApproveAsync(this.Actors.Admin, older)).Should().BeTrue();
        await this.users.Received(1).ApproveUserAsync(older);
    }

    [Test]
    public async Task Ban_An_Ip_Address_Once()
    {
        (await this.Dashboard.BanIpAsync(this.Actors.Admin, "10.0.0.1")).Should().BeTrue();
        (await this.Dashboard.BanIpAsync(this.Actors.Admin, "10.0.0.1")).Should().BeFalse();

        using var db = this.Database.Open();

        db.Single<BannedIP>(b => b.Mask == "10.0.0.1")
            .Should().BeEquivalentTo(new { BoardID = TestDatabase.BoardId, UserID = this.Actors.AdminId, Reason = "-" });
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        this.users = Substitute.For<IAspNetUsersHelper>();

        builder.RegisterType<AdminDashboardService>().As<IAdminDashboardService>().InstancePerLifetimeScope();
        builder.RegisterInstance(this.users).As<IAspNetUsersHelper>();
    }
}
