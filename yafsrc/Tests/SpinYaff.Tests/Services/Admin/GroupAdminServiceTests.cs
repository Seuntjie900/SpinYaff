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

using NSubstitute;


using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// <see cref="IGroupAdminService"/>: the roles of the board.
/// </summary>
[TestFixture]
public class GroupAdminServiceTests : ServiceTestBase
{
    private IAspNetRolesHelper roles;

    private IAspNetRoleManager roleManager;

    private IGroupAdminService Groups => this.Resolve<IGroupAdminService>();

    [SetUp]
    public void SetUp()
    {
        this.roles.ClearReceivedCalls();
        this.roleManager.ClearReceivedCalls();
    }

    [Test]
    public async Task The_Guest_And_Admin_Roles_And_Roles_Of_Other_Boards_Are_Not_Deleted()
    {
        var admins = this.GroupWith(GroupFlags.Flags.IsAdmin);
        var guests = this.GroupWith(GroupFlags.Flags.IsGuest);
        var other = this.AddGroup("Other board", 2);

        (await this.Groups.DeleteAsync(this.Actors.Admin, admins)).Should().BeFalse();
        (await this.Groups.DeleteAsync(this.Actors.Admin, guests)).Should().BeFalse();
        (await this.Groups.DeleteAsync(this.Actors.Admin, other)).Should().BeFalse();

        var members = this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId);

        (await this.Groups.DeleteAsync(this.Actors.Admin, members)).Should().BeTrue();

        using var db = this.Database.Open();

        db.Exists<Group>(g => g.ID == members).Should().BeFalse();
        db.Exists<UserGroup>(g => g.GroupID == members).Should().BeFalse();
        db.Exists<ForumAccess>(g => g.GroupID == members).Should().BeFalse();
        db.Exists<Group>(g => g.ID == admins).Should().BeTrue();
    }

    [Test]
    public async Task The_Last_Admin_Role_Keeps_The_Flag_And_Names_Are_Unique()
    {
        var admins = this.GroupWith(GroupFlags.Flags.IsAdmin);
        var name = this.Groups.Get(this.Actors.Admin, admins).Name;

        (await this.Groups.SaveAsync(this.Actors.Admin, Command(admins, name, false))).Error.Should()
            .BeEquivalentTo(new { Page = "ADMIN_EDITGROUP", Tag = "MSG_LAST_ADMIN" });

        (await this.Groups.SaveAsync(this.Actors.Admin, Command(null, name, false))).Error.Tag.Should()
            .Be("MSG_GROUP_EXISTS");

        (await this.Groups.SaveAsync(this.Actors.Admin, Command(this.AddGroup("Elsewhere", 2), "X", false))).Failure
            .Should().Be(ServiceFailure.AccessDenied);
    }

    [Test]
    public async Task Save_A_Role_With_The_Access_To_The_Forums()
    {
        // a new role gets a provider role
        var created = await this.Groups.SaveAsync(this.Actors.Admin, Command(null, "Editors", false));

        created.Succeeded.Should().BeTrue();
        await this.roles.Received(1).CreateRoleAsync("Editors");

        var groupId = this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId);
        var oldName = this.Groups.Get(this.Actors.Admin, groupId).Name;
        var newMask = this.AddMask(TestDatabase.BoardId);
        var otherBoardMask = this.AddMask(2);

        this.roles.RoleNameExistsAsync(oldName).Returns(true);
        this.roles.RoleNameExistsAsync("Writers").Returns(false);

        var command = Command(groupId, "Writers", false) with
                      {
                          ForumAccessMasks = [(this.Actors.ForumId, otherBoardMask), (this.Actors.ForumId, newMask)]
                      };

        (await this.Groups.SaveAsync(this.Actors.Admin, command)).Value.Should().Be(groupId);

        // only masks of the board, the provider role is renamed
        this.Groups.GetForumAccess(this.Actors.Admin, groupId).Single().AccessMaskID.Should().Be(newMask);
        await this.roleManager.Received(1).RenameRoleAsync(Arg.Any<AspNetRoles>(), "Writers");
        this.Groups.Get(this.Actors.Admin, groupId).Name.Should().Be("Writers");

        var tree = this.Groups.GetForumAccessTree(this.Actors.Admin, this.Groups.GetForumAccess(this.Actors.Admin, groupId));

        tree.SelectMany(c => c.Forums).Should().ContainSingle(f => f.ForumID == this.Actors.ForumId && f.Depth == 0);
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // NUnit keeps the fixture instance between the tests
        this.roles = Substitute.For<IAspNetRolesHelper>();
        this.roleManager = Substitute.For<IAspNetRoleManager>();

        builder.RegisterInstance(this.roles).As<IAspNetRolesHelper>();
        builder.RegisterInstance(this.roleManager).As<IAspNetRoleManager>();
        builder.RegisterType<GroupAdminService>().As<IGroupAdminService>().InstancePerLifetimeScope();
    }

    private static SaveGroupCommand Command(int? id, string name, bool isAdmin)
    {
        return new SaveGroupCommand(id, name, isAdmin, false, false, false, false, 0, null, 1, null, 0, null, 0, 0, []);
    }

    private int GroupWith(GroupFlags.Flags flag)
    {
        using var db = this.Database.Open();

        return db.Select<Group>(g => g.BoardID == TestDatabase.BoardId).First(g => (g.Flags & (int)flag) == (int)flag).ID;
    }

    private int AddGroup(string name, int boardId)
    {
        using var db = this.Database.Open();

        return (int)db.Insert(new Group { BoardID = boardId, Name = name, Flags = 0, SortOrder = 1 }, true);
    }

    private int AddMask(int boardId)
    {
        using var db = this.Database.Open();

        return (int)db.Insert(new AccessMask { BoardID = boardId, Name = $"Mask {boardId}", Flags = 1, SortOrder = 1 }, true);
    }
}
