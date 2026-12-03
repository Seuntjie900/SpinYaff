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

namespace YAF.Tests.Services.Admin;

using System.Linq;
using System.Threading.Tasks;

using Autofac;

using ServiceStack.OrmLite;

using YAF.Core.Services.Admin;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// <see cref="IAdminPageAccessService"/>: the admin pages granted to the admins of the board.
/// </summary>
[TestFixture]
public class AdminPageAccessServiceTests : ServiceTestBase
{
    private IAdminPageAccessService Access => this.Resolve<IAdminPageAccessService>();

    [Test]
    public void The_Pages_Of_The_Host_Admin_Are_Never_Granted()
    {
        var userId = this.Database.AddUser("PageAdmin");

        var pages = this.Access.GetAccess(userId);

        pages.Should().Contain(p => p.PageName == "Admin_Users").And.NotContain(p => p.PageName == "Admin_Boards");
        pages.Should().OnlyContain(p => !p.ReadAccess);

        this.Access.SetAccess(
            userId,
            [
                new AdminPageUserAccess { PageName = "Admin_Users", ReadAccess = true },
                new AdminPageUserAccess { PageName = "Admin_Boards", ReadAccess = true },
                new AdminPageUserAccess { PageName = "Admin_Admin", ReadAccess = false }
            ]);

        // the admin index is always granted
        this.Granted(userId).Should().BeEquivalentTo("Admin_Users", "Admin_Admin");
        this.Access.GetAccess(userId).Where(p => p.ReadAccess).Select(p => p.PageName).Should()
            .BeEquivalentTo("Admin_Users", "Admin_Admin");

        this.Access.GrantAll(userId, ["Admin_Ranks", "Admin_RunSql"]);
        this.Granted(userId).Should().BeEquivalentTo("Admin_Users", "Admin_Admin", "Admin_Ranks");

        this.Access.RevokeAll(userId, ["Admin_Users", "Admin_Ranks", "Admin_Admin"]);
        this.Granted(userId).Should().BeEquivalentTo("Admin_Admin");
    }

    [Test]
    public async Task The_Overview_Lists_The_Admins_Without_Host_Admins()
    {
        this.Access.GrantAll(this.Actors.AdminId, ["Admin_Users", "Admin_Ranks"]);

        var overview = await this.Access.GetOverviewAsync(this.Actors.HostAdmin);

        overview.Admins.Should().Contain(u => u.ID == this.Actors.AdminId)
            .And.NotContain(u => u.ID == this.Actors.HostAdminId);
        overview.GrantedPages[this.Actors.AdminId].Should().Be(2);
        overview.PageCount.Should().Be(this.Access.GetAccess(this.Actors.AdminId).Count);
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<AdminPageAccessService>().As<IAdminPageAccessService>().InstancePerLifetimeScope();
    }

    private string[] Granted(int userId)
    {
        using var db = this.Database.Open();

        return [.. db.Select<AdminPageUserAccess>(a => a.UserID == userId).Select(a => a.PageName)];
    }
}
