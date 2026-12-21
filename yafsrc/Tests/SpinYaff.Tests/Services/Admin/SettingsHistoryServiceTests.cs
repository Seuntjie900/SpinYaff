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

using Autofac;

using SpinYaff.Configuration;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Services;
using SpinYaff.Core.Services.Cache;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// The history of the settings (upstream YAF.NET SettingsHistoryTests, on the service).
/// </summary>
[TestFixture]
[NonParallelizable]
public class SettingsHistoryServiceTests : ServiceTestBase
{
    private BoardSettingsService Settings => this.Resolve<BoardSettingsService>();

    private ISettingsHistoryService History => this.Resolve<ISettingsHistoryService>();

    [Test]
    [Description("A save of a settings page keeps the changed values (a value that was never saved had its default), not the unchanged values, the statistics and the saves of the forum itself")]
    public void SaveRegistry_Records_The_Changed_Values_Test()
    {
        var settings = this.Load();

        settings.AppealDays = 30;
        settings.TopicsFeedItemsCount = 50;
        settings.MaxUsers = 99;

        this.Settings.SaveRegistry(settings, "Admin_HostSettings");

        var version = this.Resolve<IRepository<SettingsVersion>>().GetSingle(v => v.BoardID == TestDatabase.BoardId);

        version.Source.Should().Be("Admin_HostSettings");
        version.UserID.Should().Be(this.Board.PageUser.ID);
        version.RevertOf.Should().BeNull();

        var changes = this.Changes(version.ID);

        changes.Select(c => c.Name).Should().BeEquivalentTo("appealdays", "topicsfeeditemscount");
        changes.Single(c => c.Name == "appealdays").Should().BeEquivalentTo(new { IsBoard = false, OldValue = "14", NewValue = "30" });
        changes.Single(c => c.Name == "topicsfeeditemscount").Should().BeEquivalentTo(new { IsBoard = true, OldValue = "20", NewValue = "50" });

        // nothing changed
        this.Settings.SaveRegistry(this.Load(), "Admin_HostSettings");

        // the forum saves the settings itself
        settings = this.Load();
        settings.AppealDays = 1;
        this.Settings.SaveRegistry(settings);

        this.Resolve<IRepository<SettingsVersion>>().Count(v => v.BoardID == TestDatabase.BoardId).Should().Be(1);

        // a switch is saved as 1 / 0
        settings = this.Load();
        settings.ShowModeratorNamesInLog = true;
        this.Settings.SaveRegistry(settings, "Admin_HostSettings");

        var last = this.Versions().MaxBy(v => v.ID);

        this.Changes(last.ID).Should().ContainSingle().Which.Should()
            .BeEquivalentTo(new { Name = "showmoderatornamesinlog", OldValue = "0", NewValue = "1" });
    }

    [Test]
    [Description("A rollback gives the settings of a version their old values as a new version, a setting that was changed again later keeps its value, a single value can be restored")]
    public void Revert_Test()
    {
        var settings = this.Load();

        settings.AppealDays = 30;
        settings.TopicsFeedItemsCount = 50;
        settings.ShowModerationLogTo = 2;
        this.Settings.SaveRegistry(settings, "Admin_HostSettings");

        var first = this.Versions().Single();

        // changed again later
        settings = this.Load();
        settings.AppealDays = 7;
        this.Settings.SaveRegistry(settings, "Admin_HostSettings");

        // one value
        var (restored, skipped) = this.History.Revert(this.Actors.HostAdmin, first.ID, "showmoderationlogto");

        restored.Should().Equal("showmoderationlogto");
        skipped.Should().BeEmpty();
        this.Load().ShowModerationLogTo.Should().Be(1);

        // the others: the days were changed again
        (restored, skipped) = this.History.Revert(this.Actors.HostAdmin, first.ID, null);

        restored.Should().Equal("topicsfeeditemscount");
        skipped.Should().BeEquivalentTo("appealdays", "showmoderationlogto");

        var reloaded = this.Load();

        reloaded.TopicsFeedItemsCount.Should().Be(20);
        reloaded.AppealDays.Should().Be(7);

        var rollback = this.Versions().MaxBy(v => v.ID);

        rollback.RevertOf.Should().Be(first.ID);
        rollback.UserID.Should().Be(this.Actors.HostAdminId);
        rollback.Source.Should().Be(nameof(ForumPages.Admin_SettingsHistory));
        this.Changes(rollback.ID).Should().ContainSingle().Which.Should()
            .BeEquivalentTo(new { Name = "topicsfeeditemscount", OldValue = "50", NewValue = "20" });

        // a version that doesn't exist
        this.History.Revert(this.Actors.HostAdmin, -1, null).Restored.Should().BeEmpty();
    }

    [Test]
    [Description("Board admins see and roll back only the settings of the board; the history can be searched by the name of a setting")]
    public void Board_Only_And_Search_Test()
    {
        var settings = this.Load();

        settings.AppealDays = 30;
        this.Settings.SaveRegistry(settings, "Admin_HostSettings");

        settings = this.Load();
        settings.AppealDays = 20;
        settings.TopicsFeedItemsCount = 50;
        this.Settings.SaveRegistry(settings, "Admin_Settings");

        var all = this.History.GetVersions(this.Actors.HostAdmin, null, 0, 10);

        all.Total.Should().Be(2);
        all.BoardOnly.Should().BeFalse();
        all.Versions[0].Changes.Should().HaveCount(2, "the newest first");

        var board = this.History.GetVersions(this.Actors.Admin, null, 0, 10);

        board.BoardOnly.Should().BeTrue();
        board.Total.Should().Be(1, "the first version changed only a setting of the installation");
        board.Versions.Single().Changes.Should().ContainSingle().Which.Name.Should().Be("topicsfeeditemscount");

        this.History.GetVersions(this.Actors.HostAdmin, "appeal days", 0, 10).Total.Should().Be(2);
        this.History.GetVersions(this.Actors.HostAdmin, "feed", 0, 10).Total.Should().Be(1);
        this.History.GetVersions(this.Actors.HostAdmin, "feed", 1, 10).Versions.Should().BeEmpty();

        var (restored, _) = this.History.Revert(this.Actors.Admin, all.Versions[0].Version.ID, null);

        restored.Should().Equal("topicsfeeditemscount");
        this.Load().AppealDays.Should().Be(20, "a board admin can't roll back the settings of the installation");
    }

    [Test]
    [Description("Passwords and keys are secrets; a setting has the property of the board settings with its name")]
    public void Secret_And_Label_Test()
    {
        SettingsHistoryHelper.IsSecret("recaptchaprivatekey").Should().BeTrue();
        SettingsHistoryHelper.IsSecret("smtppassword").Should().BeTrue();
        SettingsHistoryHelper.IsSecret("appealdays").Should().BeFalse();

        SettingsHistoryHelper.GetProperty("showmoderationlogto").Name.Should().Be("ShowModerationLogTo");
        SettingsHistoryHelper.GetProperty("nosuchsetting").Should().BeNull();
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<BoardSettingsService>().AsSelf();
        builder.RegisterType<CurrentBoardSettings>().AsSelf();
        builder.RegisterType<TreatCacheKeyWithBoard>().As<ITreatCacheKey>();
    }

    private BoardSettings Load()
    {
        return this.Settings.LoadBoardSettings(TestDatabase.BoardId, null);
    }

    private System.Collections.Generic.List<SettingsVersion> Versions()
    {
        return this.Resolve<IRepository<SettingsVersion>>().Get(v => v.BoardID == TestDatabase.BoardId);
    }

    private System.Collections.Generic.List<SettingsChange> Changes(int versionId)
    {
        return this.Resolve<IRepository<SettingsChange>>().Get(c => c.SettingsVersionID == versionId);
    }
}
