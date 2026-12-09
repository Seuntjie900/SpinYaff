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
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Hosting;

using NSubstitute;


using SpinYaff.Core.Services;
using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// <see cref="IBoardAdminService"/>: the boards of the host admin.
/// </summary>
[TestFixture]
public class BoardAdminServiceTests : ServiceTestBase
{
    private readonly string webRoot = Path.Combine(Path.GetTempPath(), $"yaf-boards-{Guid.NewGuid():N}");

    private IBoardAdminService Boards => this.Resolve<IBoardAdminService>();

    [TearDown]
    public void DeleteWebRoot()
    {
        if (Directory.Exists(this.webRoot))
        {
            Directory.Delete(this.webRoot, true);
        }
    }

    [Test]
    public async Task Only_Host_Admins_Use_The_Boards()
    {
        (await this.Boards.ListAsync(this.Actors.Admin)).Failure.Should().Be(ServiceFailure.AccessDenied);
        this.Boards.Get(this.Actors.Admin, TestDatabase.BoardId).Should().BeNull();
        (await this.Boards.SaveAsync(this.Actors.Admin, Command(TestDatabase.BoardId, "Renamed"))).Failure
            .Should().Be(ServiceFailure.AccessDenied);
        (await this.Boards.DeleteAsync(this.Actors.Admin, 2, "Other")).Failure.Should().Be(ServiceFailure.AccessDenied);

        var list = await this.Boards.ListAsync(this.Actors.HostAdmin);

        list.Succeeded.Should().BeTrue();
        list.Value.Boards.Should().Contain(b => b.ID == TestDatabase.BoardId);
        list.Value.Stats.Should().ContainKey(TestDatabase.BoardId);
    }

    [Test]
    public async Task Save_A_Board()
    {
        (await this.Boards.SaveAsync(this.Actors.HostAdmin, Command(TestDatabase.BoardId, "  Renamed  "))).Value
            .Should().Be(TestDatabase.BoardId);

        this.Boards.Get(this.Actors.HostAdmin, TestDatabase.BoardId).Name.Should().Be("Renamed");
        this.Boards.GetCulture(this.Actors.HostAdmin, TestDatabase.BoardId).Should().Be("de-DE");

        // a new board with a new admin user needs the same password twice
        var result = await this.Boards.SaveAsync(
            this.Actors.HostAdmin,
            new SaveBoardCommand(null, "New", null, "en-US", true, "admin2", "admin2@example.com", "a", "b"));

        result.Error.Should().BeEquivalentTo(new { Page = "ADMIN_EDITBOARD", Tag = "MSG_PASS_MATCH" });
        result.Severity.Should().Be(MessageTypes.warning);
    }

    [Test]
    public async Task Delete_A_Board()
    {
        int otherBoard;

        using (var db = this.Database.Open())
        {
            otherBoard = (int)db.Insert(new Board { Name = "Other" }, true);
        }

        // not the own board, the name has to be typed in
        (await this.Boards.DeleteAsync(this.Actors.HostAdmin, TestDatabase.BoardId, "x")).Failure
            .Should().Be(ServiceFailure.AccessDenied);
        (await this.Boards.DeleteAsync(this.Actors.HostAdmin, 9999, "x")).Failure.Should().Be(ServiceFailure.NotFound);

        var mismatch = await this.Boards.DeleteAsync(this.Actors.HostAdmin, otherBoard, "other");

        mismatch.Error.Should().BeEquivalentTo(new { Page = "ADMIN_BOARDS", Tag = "DELETE_NAME_MISMATCH" });
        mismatch.Severity.Should().Be(MessageTypes.danger);

        (await this.Boards.DeleteAsync(this.Actors.HostAdmin, otherBoard, " Other ")).Value.Should().Be("Other");
        this.Boards.Get(this.Actors.HostAdmin, otherBoard).Should().BeNull();
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<BoardAdminService>().As<IBoardAdminService>().InstancePerLifetimeScope();

        // the cultures are read from the language files
        var languages = Path.Combine(this.webRoot, "languages");
        Directory.CreateDirectory(languages);
        File.Copy(
            Path.Combine(TestContext.CurrentContext.TestDirectory, "languages", "english.json"),
            Path.Combine(languages, "english.json"),
            true);

        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(this.webRoot);

        builder.RegisterInstance(environment).As<IWebHostEnvironment>();
        builder.RegisterType<BoardInfo>().AsSelf();
        builder.RegisterType<BoardFolders>().AsSelf();
    }

    private static SaveBoardCommand Command(int? id, string name)
    {
        return new SaveBoardCommand(id, name, null, "de-DE", false, null, null, null, null);
    }
}
