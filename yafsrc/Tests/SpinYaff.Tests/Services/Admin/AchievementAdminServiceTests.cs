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

using YAF.Core.Events;
using YAF.Core.Services;
using YAF.Core.Services.Admin;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Commands.Admin;

/// <summary>
/// <see cref="IAchievementAdminService"/>: the achievements of the board.
/// </summary>
[TestFixture]
public class AchievementAdminServiceTests : ServiceTestBase
{
    private IAchievementAdminService Achievements => this.Resolve<IAchievementAdminService>();

    [Test]
    public async Task Save_And_Delete_An_Achievement()
    {
        (await this.Achievements.SaveAsync(this.Actors.Admin, Command(0, " "))).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_EDITACHIEVEMENT", Tag = "MSG_NAME" });
        (await this.Achievements.SaveAsync(this.Actors.Admin, Command(0, "Writer") with { Icon = "no-icon" })).Error.Tag
            .Should().Be("MSG_ICON");
        (await this.Achievements.SaveAsync(this.Actors.Admin, Command(0, "Writer") with { Threshold = 0 })).Error.Tag
            .Should().Be("MSG_GOAL");
        (await this.Achievements.SaveAsync(
                this.Actors.Admin,
                Command(0, "Writer") with { HasExtraGoal = true, ExtraType = (int)AchievementType.Posts })).Error.Tag
            .Should().Be("MSG_SAME_TYPE");

        var saved = await this.Achievements.SaveAsync(this.Actors.Admin, Command(0, " Writer "));

        saved.Value.Should().Be("Writer");

        var writer = this.Achievements.List(this.Actors.Admin).Achievements.Single(a => a.Name == "Writer");

        this.Achievements.IsBoardAchievement(this.Actors.Admin, writer.ID).Should().BeTrue();
        (await this.Achievements.GetUserCountAsync(this.Actors.Admin, writer.ID)).Should().Be(0);

        (await this.Achievements.SaveAsync(this.Actors.Admin, Command(writer.ID, "Author"))).Value.Should().Be("Author");
        this.Achievements.Get(this.Actors.Admin, writer.ID).Name.Should().Be("Author");

        (await this.Achievements.DeleteAsync(this.Actors.Admin, writer.ID)).Value.Should().Be("Author");
        (await this.Achievements.DeleteAsync(this.Actors.Admin, writer.ID)).Failure.Should().Be(ServiceFailure.NotFound);
        this.Achievements.Get(this.Actors.Admin, writer.ID).Should().BeNull();
    }

    [Test]
    public async Task Check_All_Users_Only_When_Enabled()
    {
        this.Board.BoardSettings.EnableAchievements = false;

        (await this.Achievements.CheckAllAsync(this.Actors.Admin)).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_ACHIEVEMENTS", Tag = "MSG_DISABLED" });

        this.Board.BoardSettings.EnableAchievements = true;

        (await this.Achievements.CheckAllAsync(this.Actors.Admin)).Succeeded.Should().BeTrue();
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<AchievementAdminService>().As<IAchievementAdminService>().InstancePerLifetimeScope();
        builder.RegisterType<AchievementService>().As<IAchievementService>();
        builder.RegisterType<ActivityStream>().As<IActivityStream>();
    }

    private static SaveAchievementCommand Command(int id, string name)
    {
        return new SaveAchievementCommand(
            id,
            name,
            "Description",
            AchievementIcons.Default,
            (int)AchievementType.Posts,
            10,
            false,
            (int)AchievementType.ReactionsReceived,
            1,
            5,
            (int)AchievementRarity.Common,
            true);
    }
}
