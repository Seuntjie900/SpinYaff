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


namespace SpinYaff.Tests.EfParity;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.EfParity.TestInfrastructure;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models;

/// <summary>
/// 50-07 group D: the access stores give the same results, rows and events with EF as with OrmLite.
/// </summary>
[TestFixture]
[NonParallelizable]
public class AccessStoreParityTests
{
    private ParityForum parity;

    private int adminId;

    private int memberId;

    private int forumId;

    private int groupId;

    private int maskId;

    private int medalId;

    private static int BoardId => 1;

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.parity = await ParityForum.CreateAsync(
            "yaf_access",
            locator =>
            {
                this.adminId = ParitySeed.Admin(locator).ID;
                this.memberId = ParitySeed.AddUser(locator, "member");

                this.forumId = locator.GetRepository<Forum>().GetAll().OrderBy(f => f.ID).First().ID;
                this.maskId = locator.GetRepository<AccessMask>().GetAll().OrderBy(m => m.ID).First().ID;
                this.groupId = locator.GetRepository<UserGroup>().Get(g => g.UserID == this.adminId).Min(g => g.GroupID);

                locator.GetRepository<Group>().UpdateOnly(() => new Group { Style = "font-weight: bold" }, g => g.ID == this.groupId);
                locator.GetRepository<UserForum>().Insert(
                    new UserForum { UserID = this.memberId, ForumID = this.forumId, AccessMaskID = this.maskId, Accepted = true, Invited = new DateTime(2026, 6, 7, 8, 9, 10, DateTimeKind.Utc) },
                    false);

                this.medalId = locator.GetRepository<Medal>().Insert(
                    new Medal { BoardID = BoardId, Name = "Team", Description = "Team medal", Message = "Go team", Category = "B", MedalURL = "team.png", Flags = 0 });
                foreach (var group in locator.GetRepository<Group>().Get(g => g.BoardID == BoardId))
                {
                    locator.GetRepository<GroupMedal>().Insert(
                        new GroupMedal { GroupID = group.ID, MedalID = this.medalId, Message = group.Name, Hide = false, SortOrder = (byte)(group.ID % 3) },
                        false);
                }

                var now = DateTime.UtcNow;
                var access = locator.GetRepository<ActiveAccess>();
                access.Insert(new ActiveAccess { BoardID = BoardId, UserID = this.adminId, ForumID = this.forumId, ReadAccess = true, LastActive = now.AddMinutes(-30) });
                access.Insert(new ActiveAccess { BoardID = BoardId, UserID = this.memberId, ForumID = this.forumId, ReadAccess = true, LastActive = now.AddMinutes(-2) });
                access.Insert(new ActiveAccess { BoardID = BoardId, UserID = this.memberId + 1, ForumID = this.forumId, IsGuestX = true, LastActive = now.AddMinutes(-30) });

                return Task.CompletedTask;
            });
    }

    [OneTimeTearDown]
    public async Task DisposeAsync()
    {
        if (this.parity != null)
        {
            await this.parity.DisposeAsync();
        }
    }

    [Test]
    public async Task ForumAccess()
    {
        (await this.parity.RunAsync(l => l.GetRepository<ForumAccess>().ListByGroups(this.groupId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<ForumAccess>().GetForumAccessList(this.forumId).OrderBy(a => a.Item1.GroupID).ToList()))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 var newGroup = l.GetRepository<Group>().Insert(new Group { BoardID = BoardId, Name = "Fresh", Flags = 0 });
                 await l.GetRepository<ForumAccess>().InitialAssignGroupAsync(newGroup, this.maskId);
                 return newGroup;
             },
             "ForumAccess",
             "Group")).ShouldBeTheSame();
    }

    [Test]
    public async Task UserForums()
    {
        (await this.parity.RunAsync(l => l.GetRepository<UserForum>().List(null, this.forumId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserForum>().List(this.memberId, this.forumId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserForum>().List(this.adminId, this.forumId))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l => (l.GetRepository<UserForum>().Delete(this.memberId, this.forumId), l.GetRepository<UserForum>().Delete(this.adminId, this.forumId)),
             "UserForum")).ShouldBeTheSame();
    }

    [Test]
    public async Task UserGroups()
    {
        (await this.parity.RunAsync(l => l.GetRepository<UserGroup>().List(this.adminId).OrderBy(g => g.ID).ToList())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserGroup>().GetGroupStyleForUserAsync(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserGroup>().GetGroupStyleForUserAsync(this.memberId))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<UserGroup>().SetRole(BoardId, this.memberId, "New Role");
                 l.GetRepository<UserGroup>().SetRole(BoardId, this.adminId, "New Role");
                 return true;
             },
             "UserGroup",
             "Group",
             "ForumAccess")).ShouldBeTheSame();
    }

    [Test]
    public async Task Groups()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Group>().Member(BoardId, this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Group>().Member(BoardId, this.memberId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<GroupMedal>().List(null, this.medalId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<GroupMedal>().List(this.groupId, this.medalId))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l => await l.GetRepository<Group>().SaveAsync(null, BoardId, "Saved", new GroupFlags(), this.maskId, null, 4, "a group", 0, null, 0, 0),
             "Group",
             "ForumAccess")).ShouldBeTheSame();
    }

    [Test]
    public async Task ActiveAccess()
    {
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<ActiveAccess>().Delete(15);
                 return true;
             },
             "ActiveAccess")).ShouldBeTheSame();
    }

    [Test]
    public async Task PageAccess()
    {
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<GroupPageAccess>().Save(this.groupId, "admin_boards");
                 l.GetRepository<AdminPageUserAccess>().Save(this.memberId, "admin_users");
                 return (l.GetRepository<GroupPageAccess>().ListForUser(this.adminId), l.GetRepository<GroupPageAccess>().HasAccess(this.adminId, "admin_boards"),
                         l.GetRepository<AdminPageUserAccess>().ListGranted(this.memberId).Count);
             },
             "GroupPageAccess",
             "AdminPageUserAccess")).ShouldBeTheSame();
    }
}
