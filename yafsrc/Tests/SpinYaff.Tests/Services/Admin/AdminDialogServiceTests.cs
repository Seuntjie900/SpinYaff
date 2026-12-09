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
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The saves of the admin dialogs (the modal controllers): medal awards, word lists, profile fields, bans, the
/// access of a role in a forum, and the forum select of <see cref="IForumQueryService"/>.
/// </summary>
[TestFixture]
public class AdminDialogServiceTests : ServiceTestBase
{
    private ISendNotification notification;

    [Test]
    public async Task Award_A_Medal_To_A_User()
    {
        var medals = this.Resolve<IMedalAdminService>();
        var medal = this.AddMedal(TestDatabase.BoardId);
        var otherUser = this.Database.AddUser("Other", u => u.BoardID = 2);

        this.Board.BoardSettings.EmailUserOnMedalAward = true;

        (await medals.SaveUserAwardAsync(this.Actors.Admin, Award(medal, 0))).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_EDITMEDAL", Tag = "MSG_VALID_USER" });
        (await medals.SaveUserAwardAsync(this.Actors.Admin, Award(medal, otherUser))).Failure
            .Should().Be(ServiceFailure.NotFound);

        (await medals.SaveUserAwardAsync(this.Actors.Admin, Award(medal, this.Actors.MemberId))).Succeeded
            .Should().BeTrue();

        // awarding it again updates the award (no second mail)
        (await medals.SaveUserAwardAsync(this.Actors.Admin, Award(medal, this.Actors.MemberId))).Succeeded
            .Should().BeTrue();

        await this.notification.Received(1).ToUserWithNewMedalAsync(this.Actors.MemberId, "Gold");

        using var db = this.Database.Open();

        db.Count<UserMedal>(m => m.UserID == this.Actors.MemberId && m.MedalID == medal).Should().Be(1);
    }

    [Test]
    public void Award_A_Medal_To_A_Role_Of_The_Board()
    {
        var medals = this.Resolve<IMedalAdminService>();
        var medal = this.AddMedal(TestDatabase.BoardId);

        int otherGroup;
        int group;

        using (var db = this.Database.Open())
        {
            otherGroup = (int)db.Insert(new Group { BoardID = 2, Name = "Other", Flags = 0 }, true);
            group = db.Select<Group>(g => g.BoardID == TestDatabase.BoardId).First().ID;
        }

        medals.SaveGroupAward(this.Actors.Admin, new GroupMedalEditModal { MedalId = medal, GroupId = otherGroup })
            .Failure.Should().Be(ServiceFailure.NotFound);
        medals.SaveGroupAward(this.Actors.Admin, new GroupMedalEditModal { MedalId = medal, GroupId = group })
            .Succeeded.Should().BeTrue();

        using var db2 = this.Database.Open();

        db2.Exists<GroupMedal>(m => m.GroupID == group && m.MedalID == medal).Should().BeTrue();
    }

    [Test]
    public async Task Save_Words_Once()
    {
        var words = this.Resolve<IWordListAdminService>();

        (await words.SaveSpamWordAsync(this.Actors.Admin, null, "casino")).Should().BeTrue();
        (await words.SaveSpamWordAsync(this.Actors.Admin, null, "casino")).Should().BeFalse();

        (await words.SaveReplaceWordAsync(this.Actors.Admin, null, "darn", "<b>dang</b>")).Should().BeTrue();

        (await words.GetReplaceWordsAsync(this.Actors.Admin)).Should().ContainSingle()
            .Which.GoodWord.Should().Be("dang");
    }

    [Test]
    public async Task Save_A_Profile_Field_Of_The_Board()
    {
        var definitions = this.Resolve<IProfileDefinitionAdminService>();

        int other;

        using (var db = this.Database.Open())
        {
            other = (int)db.Insert(
                new ProfileDefinition { BoardID = 2, Name = "Other", DataType = "Text", DefaultValue = string.Empty },
                true);
        }

        (await definitions.SaveAsync(this.Actors.Admin, new EditProfileDefinitionModal { Id = other, Name = "x" }))
            .Failure.Should().Be(ServiceFailure.NotFound);
        (await definitions.SaveAsync(this.Actors.Admin, new EditProfileDefinitionModal { Id = 0, Name = " " }))
            .Error.Should().BeEquivalentTo(new { Page = "ADMIN_EDIT_PROFILEDEFINITION", Tag = "NEED_NAME" });

        (await definitions.SaveAsync(
             this.Actors.Admin,
             new EditProfileDefinitionModal { Id = 0, Name = " Town ", DataType = "Unknown", Length = -1 }))
            .Succeeded.Should().BeTrue();

        using var db2 = this.Database.Open();

        db2.Single<ProfileDefinition>(p => p.Name == "Town")
            .Should().BeEquivalentTo(new { BoardID = TestDatabase.BoardId, DataType = "Text", Length = 0, DefaultValue = string.Empty });
    }

    [Test]
    public void Save_Bans_Once()
    {
        var bans = this.Resolve<IBanAdminService>();

        bans.Save<BannedIP>(this.Actors.Admin, null, "10.0.0.*", "Spam").Should().BeTrue();
        bans.Save<BannedIP>(this.Actors.Admin, null, "10.0.0.*", "Spam").Should().BeFalse();
        bans.Save<BannedCountry>(this.Actors.Admin, null, "XX", null).Should().BeTrue();

        using var db = this.Database.Open();

        db.Single<BannedIP>(b => b.Mask == "10.0.0.*").UserID.Should().Be(this.Actors.AdminId);
    }

    [Test]
    public async Task Set_The_Access_Of_A_Role_Of_The_Board()
    {
        var groups = this.Resolve<IGroupAdminService>();

        var group = this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId);

        int mask;
        int otherGroup;

        using (var db = this.Database.Open())
        {
            mask = db.Select<AccessMask>(m => m.BoardID == TestDatabase.BoardId).Last().ID;
            otherGroup = (int)db.Insert(new Group { BoardID = 2, Name = "Other", Flags = 0 }, true);
        }

        (await groups.SetForumAccessAsync(this.Actors.Admin, otherGroup, this.Actors.ForumId, mask)).Should().BeFalse();
        (await groups.SetForumAccessAsync(this.Actors.Admin, group, 9999, mask)).Should().BeFalse();
        (await groups.SetForumAccessAsync(this.Actors.Admin, group, this.Actors.ForumId, mask)).Should().BeTrue();

        using var db2 = this.Database.Open();

        db2.Single<ForumAccess>(a => a.GroupID == group && a.ForumID == this.Actors.ForumId).AccessMaskID
            .Should().Be(mask);
    }

    [Test]
    public void The_Forum_Select_Shows_The_Readable_Forums()
    {
        var forums = this.Resolve<IForumQueryService>();

        // the forums of the active access of the user
        this.Board.GrantAccess(this.Actors.MemberId, this.Actors.ForumId);

        var (page, total) = forums.GetForumSelectPage(this.Actors.Member, 0, 20);

        total.Should().BeGreaterThan(0);
        page.SelectMany(g => g.children).Should().Contain(o => o.id == this.Actors.ForumId.ToString());

        forums.SearchForumSelect(this.Actors.Member, "no such forum").Should().BeEmpty();
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        this.notification = Substitute.For<ISendNotification>();

        builder.RegisterInstance(this.notification).As<ISendNotification>();
        builder.RegisterInstance(Substitute.For<IAspNetRolesHelper>()).As<IAspNetRolesHelper>();
        builder.RegisterType<MedalAdminService>().As<IMedalAdminService>().InstancePerLifetimeScope();
        builder.RegisterType<WordListAdminService>().As<IWordListAdminService>().InstancePerLifetimeScope();
        builder.RegisterType<ProfileDefinitionAdminService>().As<IProfileDefinitionAdminService>().InstancePerLifetimeScope();
        builder.RegisterType<BanAdminService>().As<IBanAdminService>().InstancePerLifetimeScope();
        builder.RegisterType<GroupAdminService>().As<IGroupAdminService>().InstancePerLifetimeScope();
    }

    private static UserMedalEditModal Award(int medalId, int userId)
    {
        return new UserMedalEditModal { MedalId = medalId, UserID = userId, MedalName = "Gold" };
    }

    private int AddMedal(int boardId)
    {
        using var db = this.Database.Open();

        return (int)db.Insert(
            new Medal { BoardID = boardId, Name = "Gold", Description = "Gold", Message = "Gold", MedalURL = "gold.png", Flags = 0 },
            true);
    }
}
