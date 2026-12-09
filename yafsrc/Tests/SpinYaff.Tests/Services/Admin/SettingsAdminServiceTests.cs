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
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Hosting;

using NSubstitute;


using SpinYaff.Configuration;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Services;
using SpinYaff.Core.Services.Admin;
using SpinYaff.Core.Services.Cache;
using SpinYaff.Core.Tasks;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// <see cref="ISettingsAdminService"/>, the backup settings of <see cref="IDatabaseBackupService"/> and the
/// server version of <see cref="IMaintenanceService"/> (the Settings, Backup and HostSettings pages).
/// </summary>
[TestFixture]
public class SettingsAdminServiceTests : ServiceTestBase
{
    private readonly string webRoot = Path.Combine(Path.GetTempPath(), $"yaf-settings-{Guid.NewGuid():N}");

    private ISettingsAdminService Settings => this.Resolve<ISettingsAdminService>();

    [TearDown]
    public void DeleteWebRoot()
    {
        if (Directory.Exists(this.webRoot))
        {
            Directory.Delete(this.webRoot, true);
        }
    }

    [Test]
    public void The_Name_And_The_Digest_Hours_Are_Checked()
    {
        var noName = this.Settings.Save(this.Actors.Admin, Command(" ", 24));

        noName.Error.Should().BeEquivalentTo(new { Page = "ADMIN_EDITBOARD", Tag = "MSG_NAME_BOARD" });
        noName.Severity.Should().Be(MessageTypes.danger);

        this.Settings.Save(this.Actors.Admin, Command("Board", 0)).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_BOARDSETTINGS", Tag = "MSG_DIGEST_HOURS" });
    }

    [Test]
    public async Task Save_The_Settings_Of_The_Board()
    {
        this.Settings.Save(this.Actors.Admin, Command("  Renamed  ", 12, s => s.ForumEmail = "forum@example.com"))
            .Succeeded.Should().BeTrue();

        (await this.Settings.GetBoardAsync(this.Actors.Admin)).Name.Should().Be("Renamed");

        using var db = this.Database.Open();

        var registry = db.Select<Registry>(r => r.BoardID == TestDatabase.BoardId)
            .ToDictionary(r => r.Name.ToLower(), r => r.Value);

        registry["culture"].Should().Be("en-US");
        registry["language"].Should().Be("english.json");
        registry["digestsendeveryxhours"].Should().Be("12");
        registry["forumemail"].Should().Be("forum@example.com");
    }

    [Test]
    public async Task The_Access_Masks_Of_The_Board()
    {
        var masks = await this.Settings.GetAccessMasksAsync(this.Actors.Admin);

        masks.Should().NotBeEmpty().And.OnlyContain(m => m.BoardID == TestDatabase.BoardId);

        // a mask of another board is no default
        this.Settings.GetDefaultForumAccessMaskId(this.Actors.Admin, 9999).Should().BeOneOf(masks.Select(m => m.ID));
        this.Settings.GetDefaultForumAccessMaskId(this.Actors.Admin, masks[0].ID).Should().Be(masks[0].ID);
    }

    [Test]
    public async Task Only_Host_Admins_Change_The_Backup_And_See_The_Server_Version()
    {
        var backup = this.Resolve<IDatabaseBackupService>();

        backup.Invoking(b => b.SaveSettings(this.Actors.Admin, true, 3)).Should().Throw<UnauthorizedAccessException>();
        await this.Resolve<IMaintenanceService>().Invoking(m => m.GetSqlVersionAsync(this.Actors.Admin))
            .Should().ThrowAsync<UnauthorizedAccessException>();

        backup.SaveSettings(this.Actors.HostAdmin, false, -5).Should().Be(0);
        backup.SaveSettings(this.Actors.HostAdmin, true, 3).Should().Be(3);

        // an invalid number keeps the setting
        backup.SaveSettings(this.Actors.HostAdmin, true, null).Should().Be(3);

        this.Board.BoardSettings.DatabaseBackupEnabled.Should().BeTrue();
        this.Resolve<ITaskModuleManager>().Received(2)
            .StartTask(nameof(DatabaseBackupTask), Arg.Any<Func<IBackgroundTask>>());

        using var db = this.Database.Open();

        db.Single<Registry>(r => r.Name == "databasebackupkeep" && r.BoardID == null).Value
            .Should().Be("3");
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<SettingsAdminService>().As<ISettingsAdminService>().InstancePerLifetimeScope();
        builder.RegisterType<DatabaseBackupService>().As<IDatabaseBackupService>().InstancePerLifetimeScope();
        builder.RegisterType<MaintenanceService>().As<IMaintenanceService>().InstancePerLifetimeScope();
        builder.RegisterType<BoardSettingsService>().AsSelf();
        builder.RegisterType<CurrentBoardSettings>().AsSelf().InstancePerLifetimeScope();
        builder.RegisterType<TreatCacheKeyWithBoard>().As<ITreatCacheKey>();
        builder.RegisterInstance(Substitute.For<ITaskModuleManager>()).As<ITaskModuleManager>();

        // the cultures are read from the language files
        var languages = Path.Combine(this.webRoot, "languages");
        Directory.CreateDirectory(languages);
        File.Copy(
            Path.Combine(TestContext.CurrentContext.TestDirectory, "languages", "english.json"),
            Path.Combine(languages, "english.json"),
            true);

        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(this.webRoot);
        environment.ContentRootPath.Returns(this.webRoot);

        builder.RegisterInstance(environment).As<IWebHostEnvironment>();
        builder.RegisterType<BoardInfo>().AsSelf();
        builder.RegisterType<BoardFolders>().AsSelf();
    }

    private static SaveBoardSettingsCommand Command(string name, int digestHours, Action<BoardSettings> apply = null)
    {
        return new SaveBoardSettingsCommand(name, "Description", "en-US", digestHours, apply);
    }
}
