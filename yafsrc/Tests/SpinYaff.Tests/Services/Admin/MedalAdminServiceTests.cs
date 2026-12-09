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


using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// <see cref="IMedalAdminService"/>: the medals of the board and their awards.
/// </summary>
[TestFixture]
public class MedalAdminServiceTests : ServiceTestBase
{
    private IMedalAdminService Medals => this.Resolve<IMedalAdminService>();

    [Test]
    public void Save_A_Medal()
    {
        this.Medals.Save(this.Actors.Admin, Command(0, "  ", "gold.png")).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_EDITMEDAL", Tag = "MSG_NAME" });

        // only an image of the medals folder
        this.Medals.Save(this.Actors.Admin, Command(0, "Gold", "other.png")).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_EDITMEDAL", Tag = "MSG_IMAGE" });

        this.Medals.Save(this.Actors.Admin, Command(0, " Gold ", "gold.png")).Succeeded.Should().BeTrue();

        var gold = this.Medals.List(this.Actors.Admin).Medals.Single();

        gold.Name.Should().Be("Gold");
        gold.Category.Should().Be("Awards");
        this.Medals.GetCategories(this.Actors.Admin).Should().Equal("Awards");

        var other = this.AddMedal(2, "Other");

        this.Medals.Save(this.Actors.Admin, Command(other, "Changed", "gold.png")).Failure
            .Should().Be(ServiceFailure.AccessDenied);
        this.Medals.Get(this.Actors.Admin, other).Should().BeNull();
        this.Medals.List(this.Actors.Admin).Medals.Should().ContainSingle();
    }

    [Test]
    public async Task Awards_Of_A_Medal()
    {
        var medal = this.AddMedal(TestDatabase.BoardId, "Silver");
        var other = this.AddMedal(2, "Other");

        using (var db = this.Database.Open())
        {
            db.Insert(new UserMedal { UserID = this.Actors.MemberId, MedalID = medal, DateAwarded = DateTime.UtcNow });
            db.Insert(new UserMedal { UserID = this.Actors.MemberId, MedalID = other, DateAwarded = DateTime.UtcNow });
        }

        var list = this.Medals.List(this.Actors.Admin);

        list.UserCounts[medal].Should().Be(1);
        list.GroupCounts[medal].Should().Be(0);

        this.Medals.GetUserAwards(this.Actors.Admin, medal).Should().ContainSingle();
        this.Medals.GetUserAward(this.Actors.Admin, this.Actors.MemberId, medal).Should().NotBeNull();
        this.Medals.GetUserAward(this.Actors.Admin, this.Actors.MemberId, other).Should().BeNull();

        // not the awards of a medal of another board
        (await this.Medals.RemoveUserAsync(this.Actors.Admin, other, this.Actors.MemberId)).Should().BeFalse();
        (await this.Medals.RemoveUserAsync(this.Actors.Admin, medal, this.Actors.MemberId)).Should().BeTrue();
        this.Medals.GetUserAwards(this.Actors.Admin, medal).Should().BeEmpty();

        this.Medals.Delete(this.Actors.Admin, other).Should().BeFalse();
        this.Medals.Delete(this.Actors.Admin, medal).Should().BeTrue();

        using (var db = this.Database.Open())
        {
            db.Exists<Medal>(m => m.ID == medal).Should().BeFalse();
            db.Exists<UserMedal>(m => m.MedalID == other).Should().BeTrue();
        }
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<MedalAdminService>().As<IMedalAdminService>().InstancePerLifetimeScope();
    }

    private static SaveMedalCommand Command(int id, string name, string image)
    {
        return new SaveMedalCommand(id, name, "Description", "Message", "Awards", image, true, false, ["gold.png"]);
    }

    private int AddMedal(int boardId, string name)
    {
        using var db = this.Database.Open();

        return (int)db.Insert(
            new Medal { BoardID = boardId, Name = name, Description = name, Message = name, MedalURL = "gold.png", Flags = 0 },
            true);
    }
}
