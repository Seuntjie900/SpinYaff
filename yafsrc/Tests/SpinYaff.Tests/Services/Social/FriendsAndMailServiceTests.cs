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

namespace SpinYaff.Tests.Services.Social;

using System.Threading.Tasks;

using Autofac;

using Microsoft.Extensions.Caching.Memory;

using NSubstitute;


using SpinYaff.Core.Services;
using SpinYaff.Core.Services.Social;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;

/// <summary>
/// The actor based <see cref="IFriends"/> methods and <see cref="IUserMailService"/>.
/// </summary>
[TestFixture]
public class FriendsAndMailServiceTests : ServiceTestBase
{
    private IAspNetUsersHelper users;

    private IFriends Friends => this.Resolve<IFriends>();

    private IUserMailService MailService => this.Resolve<IUserMailService>();

    [SetUp]
    public void SetUp()
    {
        this.users.GetMembershipUserByIdAsync(Arg.Any<int>())
            .Returns(c => new AspNetUsers { UserName = $"user{c.Arg<int>()}", Email = $"user{c.Arg<int>()}@example.com" });

        this.Board.BoardSettings.AllowEmailSending = true;
    }

    [Test]
    public void Request_Approve_And_Remove_A_Friend()
    {
        this.Friends.AddRequest(this.Actors.Member, this.Actors.ModeratorId).Should().BeFalse();

        this.Friends.GetSentRequests(this.Actors.Member).Select(b => b.UserID).Should().Equal(this.Actors.ModeratorId);
        this.Friends.GetReceivedRequests(this.Actors.Moderator).Select(b => b.UserID).Should().Equal(this.Actors.MemberId);

        // only an existing request can be approved
        this.Friends.ApproveRequest(this.Actors.Moderator, this.Actors.AdminId).Should().BeNull();
        this.Friends.ApproveRequest(this.Actors.Moderator, this.Actors.MemberId).Should().Be("Member");

        this.Friends.GetFriends(this.Actors.Member).Select(b => b.UserID).Should().Equal(this.Actors.ModeratorId);
        this.Friends.IsBuddy(this.Actors.Moderator, this.Actors.MemberId).Should().BeTrue();

        this.Friends.Remove(this.Actors.Member, this.Actors.ModeratorId);

        this.Friends.IsBuddy(this.Actors.Member, this.Actors.ModeratorId).Should().BeFalse();
    }

    [Test]
    public void Remove_A_Sent_Request()
    {
        this.Friends.AddRequest(this.Actors.Member, this.Actors.ModeratorId);
        this.Friends.AddRequest(this.Actors.Admin, this.Actors.ModeratorId);

        this.Friends.RemoveRequest(this.Actors.Member, this.Actors.ModeratorId);

        this.Friends.GetReceivedRequests(this.Actors.Moderator).Select(b => b.UserID).Should().Equal(this.Actors.AdminId);
    }

    [Test]
    public async Task Email_Recipients()
    {
        (await this.MailService.GetRecipientAsync(this.Actors.Member, this.Actors.ModeratorId))?.ID.Should()
            .Be(this.Actors.ModeratorId);

        // not to the own account, the guest or an unknown user
        (await this.MailService.GetRecipientAsync(this.Actors.Member, this.Actors.MemberId)).Should().BeNull();
        (await this.MailService.GetRecipientAsync(this.Actors.Member, this.Actors.GuestId)).Should().BeNull();
        (await this.MailService.GetRecipientAsync(this.Actors.Guest, this.Actors.ModeratorId)).Should().BeNull();

        using (var db = this.Database.Open())
        {
            db.Insert(new IgnoreUser { UserID = this.Actors.ModeratorId, IgnoredUserID = this.Actors.MemberId });
        }

        // the user ignores the actor (not for admins)
        (await this.MailService.GetRecipientAsync(this.Actors.Member, this.Actors.ModeratorId)).Should().BeNull();
        (await this.MailService.GetRecipientAsync(this.Actors.Admin, this.Actors.ModeratorId)).Should().NotBeNull();

        this.Board.BoardSettings.AllowEmailSending = false;

        (await this.MailService.GetRecipientAsync(this.Actors.Admin, this.Actors.ModeratorId)).Should().BeNull();
    }

    [Test]
    public async Task Blocked_Emails_Only_From_Friends()
    {
        using (var db = this.Database.Open())
        {
            db.UpdateOnly(() => new User { BlockFlags = 4 }, u => u.ID == this.Actors.ModeratorId);
        }

        (await this.MailService.GetRecipientAsync(this.Actors.Member, this.Actors.ModeratorId)).Should().BeNull();

        using (var db = this.Database.Open())
        {
            db.Insert(new Buddy { FromUserID = this.Actors.ModeratorId, ToUserID = this.Actors.MemberId, Approved = true, Requested = DateTime.UtcNow });
        }

        (await this.MailService.GetRecipientAsync(this.Actors.Member, this.Actors.ModeratorId)).Should().NotBeNull();
    }

    [Test]
    public async Task Send_An_Email_To_A_User()
    {
        (await this.MailService.SendToUserAsync(this.Actors.Member, this.Actors.ModeratorId, " ", "Hi")).Error.Should()
            .BeEquivalentTo(new { Page = "EMAILTOPIC", Tag = "NEED_SUBJECT" });
        (await this.MailService.SendToUserAsync(this.Actors.Member, this.Actors.MemberId, "Hello", "Hi")).Failure.Should()
            .Be(ServiceFailure.NotFound);

        (await this.MailService.SendToUserAsync(this.Actors.Member, this.Actors.ModeratorId, " Hello ", "Hi")).Succeeded
            .Should().BeTrue();

        this.Mail.Sent.Should().ContainSingle(m => m.Subject == "Hello");
        this.Mail.Recipients.Should().Equal($"user{this.Actors.ModeratorId}@example.com");
    }

    [Test]
    public async Task At_Most_Five_Emails_An_Hour()
    {
        for (var i = 0; i < 5; i++)
        {
            (await this.MailService.SendToUserAsync(this.Actors.Member, this.Actors.ModeratorId, "Hello", "Hi")).Succeeded
                .Should().BeTrue();
        }

        (await this.MailService.SendToUserAsync(this.Actors.Member, this.Actors.ModeratorId, "Hello", "Hi")).Error.Should()
            .BeEquivalentTo(new { Page = "EMAILTOPIC", Tag = "TOO_MANY" });
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // NUnit keeps the fixture instance between the tests
        this.users = Substitute.For<IAspNetUsersHelper>();

        var displayNames = Substitute.For<IUserDisplayName>();
        displayNames.GetNameById(Arg.Any<int>()).Returns("Name");

        builder.RegisterInstance(this.users).As<IAspNetUsersHelper>();
        builder.RegisterInstance(Substitute.For<IActivityStream>()).As<IActivityStream>();
        builder.RegisterInstance(displayNames).As<IUserDisplayName>();
        builder.RegisterInstance(new MemoryCache(new MemoryCacheOptions())).As<IMemoryCache>();
        builder.RegisterType<Friends>().As<IFriends>();
        builder.RegisterType<UserMailService>().As<IUserMailService>().InstancePerLifetimeScope();
    }
}
