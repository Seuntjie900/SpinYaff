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

namespace SpinYaff.Tests.Services.Queries;

using System;
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// The service methods that the views call instead of the repositories (20-14).
/// </summary>
[TestFixture]
public class ViewQueryServiceTests : ServiceTestBase
{
    [Test]
    public async Task The_Member_Counts_Of_The_Profile_And_The_Albums()
    {
        var members = this.Resolve<IMemberQueryService>();

        using (var db = this.Database.Open())
        {
            db.Insert(new UserAlbum { UserID = this.Actors.MemberId, Title = "One", Updated = DateTime.UtcNow });
            db.Insert(new UserAlbum { UserID = this.Actors.MemberId, Title = "Two", Updated = DateTime.UtcNow });
            db.Insert(new UserAlbum { UserID = this.Actors.ModeratorId, Title = "Other", Updated = DateTime.UtcNow });
        }

        members.CountAlbums(this.Actors.MemberId).Should().Be(2);
        members.CountAlbums(this.Actors.AdminId).Should().Be(0);
        members.GetThanksFromUser(this.Actors.MemberId).Should().Be(0);
        members.GetForumActiveUsers(this.Actors.ForumId).Should().BeEmpty();
        members.GetTopicActiveUsers(9999).Should().BeEmpty();
        (await members.GetUserAsync(this.Actors.MemberId)).ID.Should().Be(this.Actors.MemberId);
    }

    [Test]
    public void The_Latest_Posts_And_The_Active_Discussions()
    {
        var topics = this.Resolve<ITopicQueryService>();

        this.Board.GrantAccess(this.Actors.MemberId, this.Actors.ForumId);
        this.Board.GrantAccess(this.Actors.GuestId, this.Actors.ForumId);

        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "Active");
        this.Database.AddMessage(topic, this.Actors.ModeratorId, "First");
        this.Database.AddMessage(topic, this.Actors.MemberId, "Second");

        topics.GetLatestPosts(topic).Select(p => p.Item1.MessageText).Should().BeEquivalentTo("First", "Second");
        topics.GetLatestPosts(9999).Should().BeEmpty();

        topics.GetActiveDiscussions(this.Actors.Member, 0).Should().Contain(t => t.TopicID == topic);

        // the guests share a cached list per category
        var guestList = topics.GetActiveDiscussions(this.Actors.Guest, 0);
        topics.GetActiveDiscussions(this.Actors.Guest, 0).Should().BeSameAs(guestList);
    }

    [Test]
    public async Task The_Access_Masks_A_Moderator_And_An_Admin_Can_Give()
    {
        var moderation = this.Resolve<IModerationService>();

        var all = await moderation.GetAssignableAccessMasksAsync(this.Actors.Admin);
        var withoutModeration = await moderation.GetAssignableAccessMasksAsync(this.Actors.Moderator);

        all.Should().Contain(m => m.AccessFlags.ModeratorAccess).And.OnlyContain(m => m.BoardID == TestDatabase.BoardId);
        withoutModeration.Should().NotBeEmpty().And.OnlyContain(m => !m.AccessFlags.ModeratorAccess);
        withoutModeration.Count.Should().BeLessThan(all.Count);

        (await moderation.GetReportersAsync(9999)).Should().BeEmpty();
    }

    [Test]
    public void A_Topic_Without_A_Poll_Has_No_Votes()
    {
        var polls = this.Resolve<IPollService>();

        polls.GetPollAndChoices(9999).Should().BeEmpty();
        polls.GetVotes(this.Actors.Member, 9999).Should().BeEmpty();
        polls.GetVoters(9999).Should().BeEmpty();
    }

    [Test]
    public async Task The_Admin_Counts_And_The_Banned_Ip_Masks()
    {
        using (var db = this.Database.Open())
        {
            db.Insert(new BannedIP { BoardID = TestDatabase.BoardId, Mask = " 192.0.2.1 ", Since = DateTime.UtcNow });
        }

        this.Resolve<IAdminDashboardService>().GetBannedIpMasks(this.Actors.Admin).Should().Equal("192.0.2.1");

        (await this.Resolve<IBBCodeAdminService>().CountAsync(this.Actors.Admin)).Should().BeGreaterThanOrEqualTo(0);

        var users = this.Resolve<IUserAdminService>();

        (await users.CountAttachmentsAsync(this.Actors.Admin, this.Actors.MemberId)).Should().Be(0);
        (await users.CountAttachmentsAsync(this.Actors.Member, this.Actors.MemberId)).Should().Be(0);
    }

    [Test]
    public async Task The_Board_Statistics()
    {
        var statistics = this.Resolve<IBoardStatisticsService>();

        (await statistics.GetMemberCountAsync(this.Actors.Member)).Should().BeGreaterThan(0);
        (await statistics.GetLatestUsersAsync(this.Actors.Member)).Should().OnlyContain(u => u.BoardID == TestDatabase.BoardId);
        (await statistics.GetPostStatsAsync(this.Actors.Member)).Should().NotBeNull();
        statistics.GetActiveStats(this.Actors.Member).ActiveUsers.Should().BeGreaterThanOrEqualTo(0);
        (await statistics.GetRecentVisitorsAsync()).Should().NotBeNull();
        (await statistics.GetMostActiveUsersAsync(this.Actors.Member)).Should().NotBeNull();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context; the most active users leave out the guest
        var users = Substitute.For<IAspNetUsersHelper>();
        users.GuestUser(Arg.Any<int>()).Returns(new User { ID = 0 });

        builder.RegisterInstance(users).As<IAspNetUsersHelper>();
    }
}
