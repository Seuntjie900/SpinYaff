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

using System;
using System.Text;
using System.Threading.Tasks;

using Autofac;

using ServiceStack.OrmLite;

using YAF.Core.Services.Admin;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// <see cref="IBanAdminService"/>: the ban lists of the board.
/// </summary>
[TestFixture]
public class BanAdminServiceTests : ServiceTestBase
{
    private IBanAdminService Bans => this.Resolve<IBanAdminService>();

    [Test]
    public async Task The_Ip_Bans_Of_The_Board()
    {
        this.Board.BoardSettings.LogBannedIP = false;

        int ip, other;

        using (var db = this.Database.Open())
        {
            ip = (int)db.Insert(new BannedIP { BoardID = TestDatabase.BoardId, Mask = "10.0.0.*", Since = DateTime.UtcNow }, true);
            db.Insert(new BannedIP { BoardID = TestDatabase.BoardId, Mask = "192.168.1.1", Since = DateTime.UtcNow });
            other = (int)db.Insert(new BannedIP { BoardID = 2, Mask = "10.0.0.1", Since = DateTime.UtcNow }, true);
        }

        var all = this.Bans.GetPaged<BannedIP>(this.Actors.Admin, null, 0, 1);

        all.Items.Should().ContainSingle();
        all.TotalRows.Should().Be(2);
        this.Bans.GetPaged<BannedIP>(this.Actors.Admin, "10.0", 0, 10).TotalRows.Should().Be(1);

        this.Bans.Test<BannedIP>(this.Actors.Admin, "10.0.0.7").Should().Equal("10.0.0.*");

        Encoding.UTF8.GetString(await this.Bans.ExportAsync<BannedIP>(this.Actors.Admin))
            .Should().Contain("10.0.0.*").And.Contain("192.168.1.1").And.NotContain("10.0.0.1");

        (await this.Bans.DeleteAsync<BannedIP>(this.Actors.Admin, other)).Should().BeNull();
        (await this.Bans.DeleteAsync<BannedIP>(this.Actors.Admin, ip)).Should().Be("10.0.0.*");
        this.Bans.Get<BannedIP>(this.Actors.Admin, ip).Should().BeNull();
    }

    [Test]
    public async Task The_Other_Ban_Lists()
    {
        int country;

        using (var db = this.Database.Open())
        {
            db.Insert(new BannedName { BoardID = TestDatabase.BoardId, Mask = "spam*", Since = DateTime.UtcNow });
            db.Insert(new BannedEmail { BoardID = TestDatabase.BoardId, Mask = "@spam.com$", Since = DateTime.UtcNow });
            db.Insert(new BannedUserAgent { BoardID = TestDatabase.BoardId, UserAgent = "BadBot" });
            db.Insert(new BannedUserAgent { BoardID = 2, UserAgent = "OtherBot" });
            country = (int)db.Insert(new BannedCountry { BoardID = TestDatabase.BoardId, Country = "XX" }, true);
        }

        this.Bans.Test<BannedName>(this.Actors.Admin, "spammer").Should().Equal("spam*");
        this.Bans.Test<BannedEmail>(this.Actors.Admin, "a@spam.com").Should().Equal("@spam.com$");

        this.Bans.GetPaged<BannedUserAgent>(this.Actors.Admin, "Bot", 0, 10).Items.Should().ContainSingle()
            .Which.UserAgent.Should().Be("BadBot");
        Encoding.UTF8.GetString(await this.Bans.ExportAsync<BannedUserAgent>(this.Actors.Admin)).Should().Contain("BadBot");

        this.Bans.GetPaged<BannedCountry>(this.Actors.Admin, null, 0, 10).TotalRows.Should().Be(1);
        (await this.Bans.DeleteAsync<BannedCountry>(this.Actors.Admin, country)).Should().Be("XX");
        this.Bans.GetPaged<BannedCountry>(this.Actors.Admin, null, 0, 10).TotalRows.Should().Be(0);
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<BanAdminService>().As<IBanAdminService>().InstancePerLifetimeScope();
    }
}
