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
/// 50-07 group A: the stores of the lookup lists give the same results, rows and events with EF as with OrmLite.
/// </summary>
[TestFixture]
[NonParallelizable]
public class LookupStoreParityTests
{
    private ParityForum parity;

    private int adminId;

    private int medalId;

    private static int BoardId => 1;

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.parity = await ParityForum.CreateAsync(
            "yaf_lookup",
            locator =>
            {
                var admin = locator.GetRepository<User>().GetSingle(u => u.Name == ForumApplication.AdminName);
                this.adminId = admin.ID;

                var medals = locator.GetRepository<Medal>();

                this.medalId = medals.Insert(
                    new Medal { BoardID = BoardId, Name = "Gold", Description = "First", Message = "Well done", Category = "A", MedalURL = "gold.png", Flags = 4 });
                var silver = medals.Insert(
                    new Medal { BoardID = BoardId, Name = "Silver", Description = "Second", Message = "Good", Category = "A", MedalURL = "silver.png", Flags = 0 });

                locator.GetRepository<UserMedal>().Insert(
                    new UserMedal { UserID = admin.ID, MedalID = this.medalId, Message = null, Hide = true, SortOrder = 2, DateAwarded = new DateTime(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc) },
                    false);

                foreach (var group in locator.GetRepository<UserGroup>().Get(g => g.UserID == admin.ID))
                {
                    locator.GetRepository<GroupMedal>().Insert(
                        new GroupMedal { GroupID = group.GroupID, MedalID = silver, Message = "For the group", Hide = false, SortOrder = 1 },
                        false);
                    locator.GetRepository<GroupMedal>().Insert(
                        new GroupMedal { GroupID = group.GroupID, MedalID = this.medalId, Message = null, Hide = false, SortOrder = 3 },
                        false);
                }

                var rank = locator.GetRepository<Rank>().GetById(admin.RankID);
                locator.GetRepository<Rank>().UpdateOnly(() => new Rank { Style = "color: red" }, r => r.ID == rank.ID);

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
    public async Task BBCodes()
    {
        (await this.parity.RunAsync(l => l.GetRepository<BBCode>().ListPaged(BoardId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BBCode>().ListPaged(BoardId, 1, 3))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BBCode>().ListPaged(BoardId, null, null))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<BBCode>().SaveAsync(null, "NEW", "new code", null, null, null, null, "x", "y", null, false, true, null, 5);
                 return true;
             },
             "BBCode")).ShouldBeTheSame();
    }

    [Test]
    public async Task Ranks()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Rank>().GetUserAndRankAsync(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Rank>().GetUserAndRankAsync(-1))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Rank>().GetRankStyleForUserAsync(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Rank>().GetRankStyleForUserAsync(-1))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<Rank>().SaveAsync(null, BoardId, "Starter", new RankFlags(1), null, null, 7, "the start", 10, null, 1, 2);
                 return true;
             },
             "Rank")).ShouldBeTheSame();
    }

    [Test]
    public async Task Medals()
    {
        // OrmLite reads the date of the user's own award as DateTime.MinValue, EF reads the stored date; no caller uses it
        (await this.parity.RunAsync(
             l => l.GetRepository<Medal>().ListUserMedals(this.adminId).OrderBy(m => m.MedalID)
                 .Select(m => (m.MedalID, m.Name, m.Message, m.MedalURL, m.SortOrder, m.Hide, m.Flags)).ToList()))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<Medal>().Save(this.medalId, "Platinum", "changed", null, "B", "p.png", 0);
                 l.GetRepository<Medal>().Save(0, "Bronze", "third", "ok", "B", "b.png", 2);
                 return true;
             },
             "Medal")).ShouldBeTheSame();
    }

    [Test]
    public async Task Registry()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Registry>().List(BoardId).OrderBy(r => r.ID).ToList())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Registry>().GetDbVersion())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Registry>().ValidateVersion(int.MaxValue))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<Registry>().UpdateMaxStats(BoardId);
                 l.GetRepository<Registry>().Save("parity", 42, BoardId);
                 l.GetRepository<Registry>().Save("Parity", "changed", BoardId);
                 l.GetRepository<Registry>().Save("globalparity", null);
                 l.GetRepository<Registry>().IncrementBannedUsers();
                 l.GetRepository<Registry>().DeleteLegacy();
                 return true;
             },
             "Registry")).ShouldBeTheSame();
    }

    [Test]
    public async Task Bans()
    {
        (await this.parity.RunAsync(
             l => (l.GetRepository<BannedEmail>().Save(null, "*@spam.test", "spam"),
                   l.GetRepository<BannedEmail>().Save(null, "*@spam.test", "again"),
                   l.GetRepository<BannedName>().Save(null, "spammer", null)),
             "BannedEmail",
             "BannedName")).ShouldBeTheSame("Since");
    }
}
