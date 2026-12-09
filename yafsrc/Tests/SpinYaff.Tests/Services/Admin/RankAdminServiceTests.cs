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

using System.Linq;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// <see cref="IRankAdminService"/>: the ranks of the board.
/// </summary>
[TestFixture]
public class RankAdminServiceTests : ServiceTestBase
{
    private IRankAdminService Ranks => this.Resolve<IRankAdminService>();

    [Test]
    public async Task Save_A_Rank()
    {
        (await this.Ranks.SaveAsync(this.Actors.Admin, Command(null, "   "))).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_EDITRANK", Tag = "NEED_NAME" });
        (await this.Ranks.SaveAsync(this.Actors.Admin, Command(null, " Member "))).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_EDITRANK", Tag = "MSG_RANK_EXISTS" });

        (await this.Ranks.SaveAsync(this.Actors.Admin, Command(null, " Veteran "))).Succeeded.Should().BeTrue();

        var list = await this.Ranks.ListAsync(this.Actors.Admin);
        var veteran = list.Ranks.Single(r => r.Name == "Veteran");

        list.UserCounts[veteran.ID].Should().Be(0);
        list.UserCounts[TestDatabase.RankId].Should().BeGreaterThan(0);

        // the start rank keeps its flag, the other rank names the start rank
        (await this.Ranks.SaveAsync(this.Actors.Admin, Command(TestDatabase.RankId, "Member"))).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_EDITRANK", Tag = "MSG_START_RANK" });
        this.Ranks.GetOtherStartRankName(this.Actors.Admin, veteran.ID).Should().Be("Member");
        this.Ranks.GetOtherStartRankName(this.Actors.Admin, TestDatabase.RankId).Should().BeNull();
    }

    [Test]
    public async Task Delete_A_Rank()
    {
        var unused = this.Database.AddRank("Unused");

        (await this.Ranks.DeleteAsync(this.Actors.Admin, TestDatabase.RankId)).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_RANKS", Tag = "MSG_NOT_DELETE" });

        int otherBoard;

        using (var db = this.Database.Open())
        {
            otherBoard = (int)db.Insert(new Rank { BoardID = 2, Name = "Other", SortOrder = 1, Flags = 0 }, true);
        }

        this.Ranks.IsBoardRank(this.Actors.Admin, unused).Should().BeTrue();
        this.Ranks.IsBoardRank(this.Actors.Admin, otherBoard).Should().BeFalse();
        this.Ranks.Get(this.Actors.Admin, otherBoard).Should().BeNull();

        // a rank of another board is not deleted
        (await this.Ranks.DeleteAsync(this.Actors.Admin, otherBoard)).Succeeded.Should().BeTrue();
        (await this.Ranks.DeleteAsync(this.Actors.Admin, unused)).Succeeded.Should().BeTrue();

        using (var db = this.Database.Open())
        {
            db.Exists<Rank>(r => r.ID == otherBoard).Should().BeTrue();
            db.Exists<Rank>(r => r.ID == unused).Should().BeFalse();
        }
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<RankAdminService>().As<IRankAdminService>().InstancePerLifetimeScope();
    }

    private static SaveRankCommand Command(int? id, string name)
    {
        return new SaveRankCommand(id, name, false, false, 0, null, 1, null, 128, null, 0, 0);
    }
}
