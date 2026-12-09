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

namespace SpinYaff.Tests.Services.Foundation;

using Autofac;

using Microsoft.AspNetCore.Http;

using SpinYaff.Core.Services;
using SpinYaff.Core.Services.Actors;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Services;

/// <summary>
/// <see cref="ForumActorFactory"/>, <see cref="CurrentForumUser"/> and <see cref="RequestInfo"/>.
/// </summary>
[TestFixture]
public class ForumActorTests : ServiceTestBase
{
    [Test]
    public void ForUser_Loads_The_Flags_Of_Each_Seeded_Actor()
    {
        var guest = this.Actors.Guest;
        var member = this.Actors.Member;
        var moderator = this.Actors.Moderator;
        var admin = this.Actors.Admin;
        var hostAdmin = this.Actors.HostAdmin;

        guest.Should().BeEquivalentTo(new { IsGuest = true, IsAdmin = false, IsHostAdmin = false, IsModeratorInAnyForum = false });
        member.Should().BeEquivalentTo(new { IsGuest = false, IsAdmin = false, IsHostAdmin = false, IsModeratorInAnyForum = false });
        moderator.Should().BeEquivalentTo(new { IsGuest = false, IsAdmin = false, IsHostAdmin = false, IsModeratorInAnyForum = true });
        admin.Should().BeEquivalentTo(new { IsGuest = false, IsAdmin = true, IsHostAdmin = false, IsModeratorInAnyForum = true });
        hostAdmin.Should().BeEquivalentTo(new { IsGuest = false, IsAdmin = true, IsHostAdmin = true, IsModeratorInAnyForum = false });
    }

    [Test]
    public void ForUser_Fills_The_User_Data()
    {
        var member = this.Actors.Member;

        member.UserId.Should().Be(this.Actors.MemberId);
        member.User.Name.Should().Be("Member");
        member.DisplayName.Should().Be("Member");
        member.BoardId.Should().Be(TestDatabase.BoardId);
        member.IpAddress.Should().BeNull();
    }

    [Test]
    public void ForUser_Uses_The_Given_Board()
    {
        this.Resolve<IForumActorFactory>().ForUser(this.Actors.MemberId, 7).BoardId.Should().Be(7);
    }

    [Test]
    public void ForUser_Returns_Null_For_An_Unknown_User()
    {
        this.Resolve<IForumActorFactory>().ForUser(99999).Should().BeNull();
    }

    [Test]
    public void System_Is_An_Admin_Acting_As_The_Guest_User()
    {
        var system = this.Resolve<IForumActorFactory>().System(TestDatabase.BoardId);

        system.UserId.Should().Be(this.Actors.GuestId);
        system.IsGuest.Should().BeFalse();
        system.IsAdmin.Should().BeTrue();
        system.IsHostAdmin.Should().BeFalse();
        system.IsModeratorInAnyForum.Should().BeTrue();
        system.IpAddress.Should().BeNull();
    }

    [Test]
    public void CurrentForumUser_Reads_The_Board_Context()
    {
        this.Board.LoginAs(this.Actors.ModeratorId);
        this.Board.PageLoad.IsModerator = true;

        var current = new CurrentForumUser(this.Resolve<IHttpContextAccessor>());

        current.UserId.Should().Be(this.Actors.ModeratorId);
        current.User.Name.Should().Be("Moderator");
        current.DisplayName.Should().Be("Moderator");
        current.IsGuest.Should().BeFalse();
        current.IsAdmin.Should().BeFalse();
        current.IsHostAdmin.Should().BeFalse();
        current.IsModeratorInAnyForum.Should().BeTrue();
        current.IpAddress.Should().Be("203.0.113.10");
        current.BoardId.Should().Be(this.Board.Current.PageBoardID);
    }

    [Test]
    public void CurrentForumUser_Is_Admin_Like_The_Board_Context()
    {
        this.Board.LoginAs(this.Actors.HostAdminId);

        var current = new CurrentForumUser(this.Resolve<IHttpContextAccessor>());

        current.IsHostAdmin.Should().BeTrue();
        current.IsAdmin.Should().Be(this.Board.Current.IsAdmin).And.BeTrue();
    }

    [Test]
    public void RequestInfo_Reads_The_Http_Request()
    {
        var context = this.Board.HttpContext;
        context.Request.Headers.UserAgent = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";
        context.Request.Headers.Referer = "https://example.com/start";

        var requestInfo = new RequestInfo(this.Resolve<IHttpContextAccessor>());

        requestInfo.IpAddress.Should().Be("203.0.113.10");
        requestInfo.UserAgent.Should().StartWith("Mozilla/5.0 (compatible; Googlebot");
        requestInfo.Referrer.Should().Be("https://example.com/start");
        requestInfo.IsCrawler.Should().BeTrue();
    }

    [Test]
    public void RequestInfo_Is_Empty_Outside_A_Request()
    {
        var requestInfo = new RequestInfo(new HttpContextAccessor());

        requestInfo.IpAddress.Should().BeNull();
        requestInfo.UserAgent.Should().BeNull();
        requestInfo.Referrer.Should().BeNull();
        requestInfo.IsCrawler.Should().BeFalse();

        NullRequestInfo.Instance.Should().BeEquivalentTo(new { IpAddress = (string)null, UserAgent = (string)null, IsCrawler = false });
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // only the infrastructure of the base class
    }
}
