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
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// <see cref="IAccessMaskAdminService"/>: the access masks of the board.
/// </summary>
[TestFixture]
public class AccessMaskAdminServiceTests : ServiceTestBase
{
    private IAccessMaskAdminService Masks => this.Resolve<IAccessMaskAdminService>();

    [Test]
    public async Task Only_Unused_Masks_Of_The_Board_Are_Deleted()
    {
        var unused = this.AddMask("Unused", TestDatabase.BoardId);
        var otherBoard = this.AddMask("Other board", 2);

        this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId);

        int used;

        using (var db = this.Database.Open())
        {
            used = db.Select<ForumAccess>().Last().AccessMaskID;
        }

        var list = await this.Masks.ListAsync(this.Actors.Admin);

        list.Masks.Should().Contain(m => m.ID == unused).And.NotContain(m => m.ID == otherBoard);
        list.Usage[unused].Should().Be((0, 0));
        list.Usage[used].Roles.Should().Be(1);

        this.Masks.IsBoardAccessMask(this.Actors.Admin, otherBoard).Should().BeFalse();
        (await this.Masks.GetAsync(this.Actors.Admin, otherBoard)).Should().BeNull();

        (await this.Masks.DeleteAsync(this.Actors.Admin, otherBoard)).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Masks.DeleteAsync(this.Actors.Admin, used)).Error.Should()
            .BeEquivalentTo(new { Page = "ADMIN_ACCESSMASKS", Tag = "MSG_NOT_DELETE" });
        (await this.Masks.DeleteAsync(this.Actors.Admin, unused)).Succeeded.Should().BeTrue();

        this.Masks.IsBoardAccessMask(this.Actors.Admin, unused).Should().BeFalse();
        this.Masks.IsBoardAccessMask(this.Actors.Admin, used).Should().BeTrue();
    }

    [Test]
    public async Task Save_A_Mask_Of_The_Board()
    {
        var sortOrder = await this.Masks.GetNextSortOrderAsync(this.Actors.Admin);

        var flags = new AccessFlags { ReadAccess = true, PollAccess = true };

        await this.Masks.SaveAsync(this.Actors.Admin, new SaveAccessMaskCommand(null, "Readers", flags, sortOrder));

        var saved = (await this.Masks.ListAsync(this.Actors.Admin)).Masks.Single(m => m.Name == "Readers");

        saved.SortOrder.Should().Be(sortOrder);
        saved.AccessFlags.PollAccess.Should().BeTrue();
        (await this.Masks.GetNextSortOrderAsync(this.Actors.Admin)).Should().Be((short)(sortOrder + 1));

        // a mask of another board is not changed
        var otherBoard = this.AddMask("Other", 2);

        await this.Masks.SaveAsync(this.Actors.Admin, new SaveAccessMaskCommand(otherBoard, "Changed", flags, 1));

        using var db = this.Database.Open();

        db.SingleById<AccessMask>(otherBoard).Name.Should().Be("Other");
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<AccessMaskAdminService>().As<IAccessMaskAdminService>().InstancePerLifetimeScope();
    }

    private int AddMask(string name, int boardId)
    {
        using var db = this.Database.Open();

        return (int)db.Insert(new AccessMask { BoardID = boardId, Name = name, Flags = 0, SortOrder = 5 }, true);
    }
}
