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

namespace SpinYaff.Tests.Services.Access;

using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Services;
using SpinYaff.Core.Services.Actors;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// <see cref="IForumAccessService"/>: the rights of any user in any forum.
/// </summary>
[TestFixture]
public class ForumAccessServiceTests : ServiceTestBase
{
    private IForumAccessService Service => this.Resolve<IForumAccessService>();

    [Test]
    public async Task Rights_Of_A_Member_Follow_The_Access_Mask()
    {
        var rights = await this.Service.GetRightsAsync(this.Actors.Member, this.Actors.ForumId);

        rights.Should().BeEquivalentTo(
            new
            {
                ForumId = this.Actors.ForumId,
                Read = true,
                Post = true,
                Reply = true,
                Priority = false,
                Poll = true,
                Vote = true,
                Moderate = false,
                Edit = false,
                Delete = false,
                Upload = false,
                Download = false,
                IsForumModerator = false
            });
    }

    [Test]
    public async Task Rights_Of_A_Guest_Are_Read_Only()
    {
        var rights = await this.Service.GetRightsAsync(this.Actors.Guest, this.Actors.ForumId);

        rights.Read.Should().BeTrue();
        rights.Post.Should().BeFalse();
        rights.Reply.Should().BeFalse();
        rights.Moderate.Should().BeFalse();
    }

    [Test]
    public async Task Rights_Of_A_Moderator_Include_Moderate_Edit_Delete()
    {
        var rights = await this.Service.GetRightsAsync(this.Actors.Moderator, this.Actors.ForumId);

        rights.Moderate.Should().BeTrue();
        rights.Edit.Should().BeTrue();
        rights.Delete.Should().BeTrue();
    }

    [Test]
    public async Task No_Rights_In_A_Forum_Without_Access_Or_An_Unknown_Forum()
    {
        var hidden = this.Database.AddForum("Hidden");

        (await this.Service.GetRightsAsync(this.Actors.Member, hidden)).Read.Should().BeFalse();
        (await this.Service.GetRightsAsync(this.Actors.Member, 99999)).Should().Be(Types.Objects.ForumRights.None(99999));
    }

    [Test]
    public async Task Rights_Of_Two_Groups_Are_Combined()
    {
        var userId = this.Database.AddUser("TwoGroups");
        this.Database.AddForumAccess(userId, this.Actors.ForumId, AccessFlags.Flags.ReadAccess);
        this.Database.AddForumAccess(
            userId,
            this.Actors.ForumId,
            AccessFlags.Flags.PriorityAccess,
            GroupFlags.Flags.AllowUpload | GroupFlags.Flags.AllowDownload);

        var actor = new ForumActor { UserId = userId };

        var rights = await this.Service.GetRightsAsync(actor, this.Actors.ForumId);

        rights.Read.Should().BeTrue();
        rights.Priority.Should().BeTrue();
        rights.Post.Should().BeFalse();
        rights.Upload.Should().BeTrue();
        rights.Download.Should().BeTrue();
    }

    [Test]
    public async Task Per_User_Forum_Mask_Grants_Rights()
    {
        var userId = this.Database.AddUser("Invited");
        var hidden = this.Database.AddForum("Hidden");

        // every user is in a group (the access view joins the groups of the user)
        this.Database.AddForumAccess(userId, this.Actors.ForumId, AccessFlags.Flags.None);

        using (var db = this.Database.Open())
        {
            var maskId = (int)db.Insert(
                new AccessMask
                {
                    BoardID = TestDatabase.BoardId,
                    Name = "User mask",
                    Flags = (int)(AccessFlags.Flags.ReadAccess | AccessFlags.Flags.ReplyAccess),
                    SortOrder = 1
                },
                selectIdentity: true);

            db.Insert(
                new UserForum
                {
                    UserID = userId, ForumID = hidden, AccessMaskID = maskId, Invited = DateTime.UtcNow, Accepted = true
                });
        }

        var rights = await this.Service.GetRightsAsync(new ForumActor { UserId = userId }, hidden);

        rights.Read.Should().BeTrue();
        rights.Reply.Should().BeTrue();
        rights.Post.Should().BeFalse();
    }

    [Test]
    public async Task Current_User_On_The_Page_Forum_Uses_The_Page_Load_Values()
    {
        // the page load values differ from the database on purpose: they must win
        this.Board.LoginAs(this.Actors.MemberId);
        this.Board.SetPage(this.Actors.ForumId);
        this.Board.PageLoad.ReadAccess = true;
        this.Board.PageLoad.ModeratorAccess = true;

        var current = this.Resolve<ICurrentForumUser>();

        var rights = await this.Service.GetRightsAsync(current, this.Actors.ForumId);

        rights.Moderate.Should().BeTrue();
        rights.Should().Be(current.PageForumRights);
    }

    [Test]
    public async Task Current_User_On_Another_Forum_Reads_The_Database()
    {
        this.Board.LoginAs(this.Actors.MemberId);
        this.Board.SetPage(this.Actors.ForumId);
        this.Board.PageLoad.ModeratorAccess = true;

        var other = this.Database.AddForum("Other");
        this.Database.AddForumAccess(this.Actors.MemberId, other, AccessFlags.Flags.ReadAccess);

        var rights = await this.Service.GetRightsAsync(this.Resolve<ICurrentForumUser>(), other);

        rights.Read.Should().BeTrue();
        rights.Moderate.Should().BeFalse();
    }

    [Test]
    public async Task HasRight_Checks_One_Right()
    {
        (await this.Service.HasRightAsync(this.Actors.Member, this.Actors.ForumId, ForumRight.Reply)).Should().BeTrue();
        (await this.Service.HasRightAsync(this.Actors.Member, this.Actors.ForumId, ForumRight.Moderate)).Should().BeFalse();
    }

    [Test]
    public async Task Forum_Ids_With_A_Right()
    {
        var second = this.Database.AddForum("Second");
        this.Database.AddForumAccess(this.Actors.ModeratorId, second, AccessFlags.Flags.ReadAccess);

        (await this.Service.GetForumIdsWithRightAsync(this.Actors.Moderator, ForumRight.Read)).Should()
            .BeEquivalentTo([this.Actors.ForumId, second]);
        (await this.Service.GetForumIdsWithRightAsync(this.Actors.Moderator, ForumRight.Moderate)).Should()
            .Equal(this.Actors.ForumId);
    }

    [Test]
    public void Upload_And_Download_Are_No_Forum_Rights_For_Lists()
    {
        FluentActions.Awaiting(() => this.Service.GetForumIdsWithRightAsync(this.Actors.Member, ForumRight.Upload))
            .Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task User_Ids_With_A_Right()
    {
        (await this.Service.GetUserIdsWithRightAsync(this.Actors.ForumId, ForumRight.Read)).Should().BeEquivalentTo(
            [this.Actors.GuestId, this.Actors.MemberId, this.Actors.ModeratorId, this.Actors.AdminId, this.Actors.HostAdminId]);
        (await this.Service.GetUserIdsWithRightAsync(this.Actors.ForumId, ForumRight.Post)).Should()
            .NotContain(this.Actors.GuestId);
    }

    [Test]
    public async Task Users_With_Moderate_Are_The_Moderator_List()
    {
        var moderators = await this.Service.GetUsersWithRightAsync(this.Actors.ForumId, ForumRight.Moderate);

        moderators.Select(u => u.ID).Should().BeEquivalentTo([this.Actors.ModeratorId, this.Actors.AdminId]);
    }

    [Test]
    public async Task Users_With_Reply()
    {
        var users = await this.Service.GetUsersWithRightAsync(this.Actors.ForumId, ForumRight.Reply);

        users.Select(u => u.ID).Should().BeEquivalentTo(
            [this.Actors.MemberId, this.Actors.ModeratorId, this.Actors.AdminId, this.Actors.HostAdminId]);
    }

    [Test]
    public async Task CanReadTopic_Hides_Deleted_Topics_From_Non_Moderators()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);
        var deleted = this.Database.AddTopic(
            this.Actors.ForumId,
            this.Actors.MemberId,
            configure: t => t.Flags |= (int)TopicFlags.Flags.IsDeleted);

        (await this.Service.CanReadTopicAsync(this.Actors.Guest, topic)).Should().BeTrue();
        (await this.Service.CanReadTopicAsync(this.Actors.Member, deleted)).Should().BeFalse();
        (await this.Service.CanReadTopicAsync(this.Actors.Moderator, deleted)).Should().BeTrue();
        (await this.Service.CanReadTopicAsync(this.Actors.Member, 99999)).Should().BeFalse();
    }

    [Test]
    public async Task CanReadMessage_Follows_MessageAccessHelper()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);
        var approved = this.Database.AddMessage(topic, this.Actors.MemberId);
        var unapproved = this.Database.AddMessage(
            topic,
            this.Actors.MemberId,
            configure: m => m.Flags &= ~(int)MessageFlags.Flags.IsApproved);

        (await this.Service.CanReadMessageAsync(this.Actors.Guest, approved)).Should().BeTrue();

        // not approved: the author and moderators only
        (await this.Service.CanReadMessageAsync(this.Actors.Member, unapproved)).Should().BeTrue();
        (await this.Service.CanReadMessageAsync(this.Actors.Guest, unapproved)).Should().BeFalse();
        (await this.Service.CanReadMessageAsync(this.Actors.Moderator, unapproved)).Should().BeTrue();

        (await this.Service.CanReadMessageAsync(this.Actors.Member, 99999)).Should().BeFalse();
    }

    [Test]
    public async Task CanReadMessage_Needs_Read_Access_To_The_Forum()
    {
        var hidden = this.Database.AddForum("Hidden");
        var topic = this.Database.AddTopic(hidden, this.Actors.ModeratorId);
        var message = this.Database.AddMessage(topic, this.Actors.ModeratorId);

        (await this.Service.CanReadMessageAsync(this.Actors.Member, message)).Should().BeFalse();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.Register(c => new SpinYaff.Core.Services.DataBroker(c.Resolve<SpinYaff.Types.Interfaces.Data.Stores.IPageLoadStore>())).AsSelf();
    }
}
