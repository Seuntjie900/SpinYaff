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

namespace SpinYaff.Tests.Data;

using System.Reflection;

using SpinYaff.Data.EF.Migrations;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Models;

/// <summary>
/// The data migration FriendshipsAndPollSetting (SQLite script): the friendships that only one member removed are
/// deleted, the value of the poll setting moves to its own registry name.
/// </summary>
[TestFixture]
public class FriendshipsAndPollSettingMigrationTests
{
    [Test]
    public void One_Sided_Friendships_Are_Deleted_And_The_Poll_Setting_Is_Renamed()
    {
        using var database = new TestDatabase();

        var alice = database.AddUser("Alice");
        var bob = database.AddUser("Bob");
        var carol = database.AddUser("Carol");

        using (var db = database.Open())
        {
            // a friendship of both members, a friendship only Carol still has, a request that is not approved yet
            db.Insert(new Buddy { FromUserID = alice, ToUserID = bob, Approved = true, Requested = DateTime.UtcNow });
            db.Insert(new Buddy { FromUserID = bob, ToUserID = alice, Approved = true, Requested = DateTime.UtcNow });
            db.Insert(new Buddy { FromUserID = carol, ToUserID = alice, Approved = true, Requested = DateTime.UtcNow });
            db.Insert(new Buddy { FromUserID = carol, ToUserID = bob, Approved = false, Requested = DateTime.UtcNow });

            // the old name of the setting; a board without the setting under the new name and one that has it
            db.Insert(new Registry { Name = "allowviewpollvotesifnopollacces", Value = "false", BoardID = TestDatabase.BoardId });
            db.Insert(new Registry { Name = "allowviewpollvotesifnopollacces", Value = "false", BoardID = null });
            db.Insert(new Registry { Name = "allowusershidepollresults", Value = "true", BoardID = null });

            var script = YafMigrationSql.Read(
                Assembly.Load("SpinYaff.Data.EF.Sqlite"),
                "FriendshipsAndPollSetting.sql").Replace(YafMigrationNames.Placeholder, TestDatabase.Qualifier);

            db.ExecuteSql(script);

            db.Select<Buddy>().Select(b => (b.FromUserID, b.ToUserID)).Should().BeEquivalentTo(
                [(alice, bob), (bob, alice), (carol, bob)]);

            db.Select<Registry>(r => r.Name == "allowviewpollvotesifnopollacces").Should().BeEmpty();

            db.Select<Registry>(r => r.Name == "allowusershidepollresults").Select(r => (r.BoardID, r.Value)).Should()
                .BeEquivalentTo([((int?)TestDatabase.BoardId, "false"), ((int?)null, "true")]);
        }
    }
}
