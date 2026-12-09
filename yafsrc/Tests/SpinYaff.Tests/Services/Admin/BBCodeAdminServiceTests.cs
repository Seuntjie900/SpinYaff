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
using System.Text;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// <see cref="IBBCodeAdminService"/>: the bb code extensions of the board.
/// </summary>
[TestFixture]
public class BBCodeAdminServiceTests : ServiceTestBase
{
    private IBBCodeAdminService BBCodes => this.Resolve<IBBCodeAdminService>();

    [Test]
    public async Task Save_A_BBCode()
    {
        (await this.BBCodes.SaveAsync(this.Actors.Admin, Command(null, " "))).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_BBCODE_EDIT", Tag = "MSG_NAME" });
        (await this.BBCodes.SaveAsync(this.Actors.Admin, Command(null, "SPOILER") with { SearchRegEx = "(" })).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_REPLACEWORDS_EDIT", Tag = "MSG_REGEX_BAD" });

        (await this.BBCodes.SaveAsync(this.Actors.Admin, Command(null, " SPOILER "))).Succeeded.Should().BeTrue();

        var spoiler = this.BBCodes.ListPaged(this.Actors.Admin, 0, 100).Find(b => b.Name == "SPOILER");

        spoiler.Should().NotBeNull();
        this.BBCodes.IsBoardBBCode(this.Actors.Admin, spoiler.ID).Should().BeTrue();

        // an extension the forum needs keeps its name
        var attach = this.AddBBCode(TestDatabase.BoardId, "ATTACH");

        (await this.BBCodes.SaveAsync(this.Actors.Admin, Command(attach, "FILE"))).Succeeded.Should().BeTrue();
        this.BBCodes.Get(this.Actors.Admin, attach).Name.Should().Be("ATTACH");
    }

    [Test]
    public async Task Delete_And_Export_BBCodes()
    {
        var attach = this.AddBBCode(TestDatabase.BoardId, "ATTACH");
        var spoiler = this.AddBBCode(TestDatabase.BoardId, "SPOILER");
        var other = this.AddBBCode(2, "OTHER");

        (await this.BBCodes.DeleteAsync(this.Actors.Admin, attach)).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_BBCODE", Tag = "MSG_REQUIRED" });

        (await this.BBCodes.ExportAsync(this.Actors.Admin, [])).Error.Tag.Should().Be("MSG_NOTHING_SELECTED");

        // only bb codes of the board are exported
        var file = Encoding.UTF8.GetString((await this.BBCodes.ExportAsync(this.Actors.Admin, [spoiler, other])).Value);

        file.Should().Contain("<Name>SPOILER</Name>").And.NotContain("OTHER");

        (await this.BBCodes.DeleteAsync(this.Actors.Admin, other)).Succeeded.Should().BeTrue();
        (await this.BBCodes.DeleteAsync(this.Actors.Admin, spoiler)).Succeeded.Should().BeTrue();

        this.BBCodes.Get(this.Actors.Admin, other).Should().BeNull();
        this.BBCodes.IsBoardBBCode(this.Actors.Admin, spoiler).Should().BeFalse();

        using var db = this.Database.Open();

        db.Exists<BBCode>(b => b.ID == other).Should().BeTrue();
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<BBCodeAdminService>().As<IBBCodeAdminService>().InstancePerLifetimeScope();
    }

    private static SaveBBCodeCommand Command(int? id, string name)
    {
        return new SaveBBCodeCommand(id, name, "Description", null, null, null, null, "x", "y", null, false, true, null, 1);
    }

    private int AddBBCode(int boardId, string name)
    {
        using var db = this.Database.Open();

        return (int)db.Insert(new BBCode { BoardID = boardId, Name = name, ExecOrder = 1 }, true);
    }
}
