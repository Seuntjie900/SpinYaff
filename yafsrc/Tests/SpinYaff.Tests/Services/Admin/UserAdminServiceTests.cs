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

using System.Collections.Generic;
using System.Threading.Tasks;

using Autofac;

using NSubstitute;


using SpinYaff.Core.Extensions;
using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// <see cref="IUserAdminService"/>: the user editor and its info, roles, points and suspension tabs.
/// </summary>
[TestFixture]
public class UserAdminServiceTests : ServiceTestBase
{
    private IAspNetUsersHelper users;

    private IAspNetRolesHelper roles;

    private ISendNotification notifications;

    private IUserAdminService Admin => this.Resolve<IUserAdminService>();

    [SetUp]
    public void SetUp()
    {
        this.users.ClearReceivedCalls();
        this.roles.ClearReceivedCalls();
        this.notifications.ClearReceivedCalls();

        this.users.GetBoardUserAsync(Arg.Any<int>(), Arg.Any<int?>(), Arg.Any<bool>())
            .Returns(c => this.BoardUser(c.ArgAt<int>(0)));
    }

    [Test]
    public async Task Only_Admins_Open_Users_And_Only_Host_Admins_Open_Host_Admins()
    {
        (await this.Admin.OpenUserAsync(this.Actors.Moderator, this.Actors.MemberId)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Admin.OpenUserAsync(this.Actors.Admin, 99999)).Failure.Should().Be(ServiceFailure.NotFound);
        (await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.HostAdminId)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);

        var opened = await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        opened.Value.Item1.ID.Should().Be(this.Actors.MemberId);

        // the tabs only change the users the admin opened
        this.Admin.GetOpenedUser(this.Actors.Admin, this.Actors.MemberId).Should().NotBeNull();
        this.Admin.GetOpenedUser(this.Actors.HostAdmin, this.Actors.MemberId).Should().BeNull();
        this.Admin.GetOpenedUser(this.Actors.Admin, this.Actors.ModeratorId).Should().BeNull();

        (await this.Admin.SetPointsAsync(this.Actors.Admin, this.Actors.ModeratorId, 5, PointsOperation.Set)).Failure
            .Should().Be(ServiceFailure.NotFound);
    }

    [Test]
    public async Task Points_Of_An_Opened_User()
    {
        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        (await this.Admin.SetPointsAsync(this.Actors.Admin, this.Actors.MemberId, 50, PointsOperation.Set)).Succeeded
            .Should().BeTrue();
        await this.Admin.SetPointsAsync(this.Actors.Admin, this.Actors.MemberId, 5, PointsOperation.Add);
        await this.Admin.SetPointsAsync(this.Actors.Admin, this.Actors.MemberId, 10, PointsOperation.Remove);

        this.User(this.Actors.MemberId).Points.Should().Be(45);
    }

    [Test]
    public async Task Suspend_And_Unsuspend()
    {
        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.AdminId);
        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        var admin = await this.Admin.SuspendAsync(this.Actors.Admin, this.Actors.AdminId, 1, SuspendUnit.Days, "No");
        admin.Error.Tag.Should().Be("ERROR_ADMINISTRATORS");
        admin.Severity.Should().Be(MessageTypes.danger);

        var result = await this.Admin.SuspendAsync(this.Actors.Admin, this.Actors.MemberId, 2, SuspendUnit.Hours, "Spam");

        result.Value.Should().BeCloseTo(DateTime.UtcNow.AddHours(2), TimeSpan.FromMinutes(1));

        var user = this.User(this.Actors.MemberId);
        user.Suspended.Should().NotBeNull();
        user.SuspendedReason.Should().Be("Spam");
        user.SuspendedBy.Should().Be(this.Actors.AdminId);

        await this.notifications.Received(1).SendUserSuspensionNotificationAsync(
            Arg.Any<DateTime>(),
            "Spam",
            Arg.Is<User>(u => u.ID == this.Actors.MemberId));

        (await this.Admin.UnsuspendAsync(this.Actors.Admin, this.Actors.MemberId)).Succeeded.Should().BeTrue();

        this.User(this.Actors.MemberId).Suspended.Should().BeNull();
        await this.notifications.Received(1).SendUserSuspensionEndedNotificationAsync(Arg.Any<User>());
        this.Board.Events.OfType<UpdateUserEvent>().Should().Contain(e => e.UserId == this.Actors.MemberId);
    }

    [Test]
    public async Task Info_Of_An_Opened_User()
    {
        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        // a rank of another board is not used, only a host admin sets the host admin flag
        var result = await this.Admin.UpdateInfoAsync(
            this.Actors.Admin,
            this.Actors.MemberId,
            new UpdateUserInfoCommand(true, true, true, 99999));

        result.Succeeded.Should().BeTrue();

        var user = this.User(this.Actors.MemberId);
        user.RankID.Should().Be(TestDatabase.RankId);
        user.UserFlags.IsHostAdmin.Should().BeFalse();
        user.UserFlags.IsActiveExcluded.Should().BeTrue();
        user.UserFlags.Moderated.Should().BeTrue();
    }

    [Test]
    public async Task Roles_Of_An_Opened_User()
    {
        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        var roles = this.Admin.GetRoles(this.Actors.Admin, this.Actors.MemberId);
        roles.Should().Contain(r => r.Selected);

        var other = roles.First(r => !r.Selected);
        var current = roles.First(r => r.Selected);

        (await this.Admin.SetRolesAsync(this.Actors.Admin, this.Actors.MemberId, [], true)).Error.Tag.Should()
            .Be("BULK_LAST_ROLE");

        // the account is in the current role only
        this.users.IsUserInRoleAsync(Arg.Any<AspNetUsers>(), current.Name).Returns(true);

        (await this.Admin.SetRolesAsync(this.Actors.Admin, this.Actors.MemberId, [other.GroupID], true)).Succeeded
            .Should().BeTrue();

        this.Admin.GetRoles(this.Actors.Admin, this.Actors.MemberId).Where(r => r.Selected).Select(r => r.GroupID)
            .Should().Equal(other.GroupID);

        this.roles.Received(1).AddUserToRole(Arg.Any<AspNetUsers>(), other.Name);
        await this.users.Received(1).RemoveUserFromRoleAsync(Arg.Any<AspNetUsers>(), current.Name);

        this.Board.Events.OfType<UserRolesChangedEvent>().Should().ContainSingle(
            e => e.UserId == this.Actors.MemberId && e.Added.Contains(other.Name) && e.Removed.Contains(current.Name));

        await this.notifications.Received(1).SendRoleAssignmentNotificationAsync(
            Arg.Any<User>(),
            Arg.Is<List<string>>(l => l.Contains(other.Name)));
    }

    [Test]
    public async Task Attachments_Of_An_Opened_User()
    {
        int own, other;

        using (var db = this.Database.Open())
        {
            own = (int)db.Insert(new Attachment { UserID = this.Actors.MemberId, FileName = "a.png", ContentType = "image/png", Bytes = 3 }, true);
            other = (int)db.Insert(new Attachment { UserID = this.Actors.ModeratorId, FileName = "b.png", ContentType = "image/png", Bytes = 3 }, true);
        }

        this.Admin.GetAttachments(this.Actors.Admin, this.Actors.MemberId, 0, 10).Select(a => a.ID).Should().Equal(own);
        this.Admin.GetAttachments(this.Actors.Moderator, this.Actors.MemberId, 0, 10).Should().BeEmpty();

        (await this.Admin.DeleteAttachmentsAsync(this.Actors.Admin, this.Actors.MemberId, [own])).Failure.Should()
            .Be(ServiceFailure.NotFound);

        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        // only the attachments of the user
        (await this.Admin.DeleteAttachmentsAsync(this.Actors.Admin, this.Actors.MemberId, [own, other])).Value.Should().Be(1);

        using (var db = this.Database.Open())
        {
            db.Select<Attachment>().Select(a => a.ID).Should().Equal(other);
        }
    }

    [Test]
    public async Task Kill_A_Spammer()
    {
        var topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);
        this.Database.AddMessage(topicId, this.Actors.ModeratorId);
        this.Database.AddMessage(topicId, this.Actors.MemberId, "Spam");

        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.AdminId);
        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        var noBans = new KillUserCommand(false, false, false, false, KillUserAction.None);

        // not the own account and not an admin
        (await this.Admin.KillAsync(this.Actors.Admin, this.Actors.AdminId, noBans)).Error.Tag.Should()
            .Be("MSG_SELF_DELETE");

        var (count, addresses) = this.Admin.GetPostsAndAddresses(this.Actors.Admin, this.Actors.MemberId);

        count.Should().Be(1);
        addresses.Should().Equal("127.0.0.1");

        var result = await this.Admin.KillAsync(
            this.Actors.Admin,
            this.Actors.MemberId,
            new KillUserCommand(true, false, true, false, KillUserAction.Suspend));

        result.Value.Should().BeFalse();

        using var db = this.Database.Open();

        db.Count<Message>(m => m.UserID == this.Actors.MemberId).Should().Be(0);
        db.Count<BannedName>().Should().Be(1);
        db.SingleById<User>(this.Actors.MemberId).Suspended.Should().BeAfter(DateTime.UtcNow.AddYears(4));
    }

    [Test]
    public async Task Delete_A_User_Of_The_List()
    {
        (await this.Admin.DeleteUserAsync(this.Actors.Admin, this.Actors.AdminId)).Error.Should()
            .BeEquivalentTo(new { Page = "ADMIN_USERS", Tag = "MSG_SELF_DELETE" });
        (await this.Admin.DeleteUserAsync(this.Actors.Admin, this.Actors.HostAdminId)).Error.Tag.Should()
            .Be("MSG_DELETE_ADMIN");
        (await this.Admin.DeleteUserAsync(this.Actors.Admin, 99999)).Failure.Should().Be(ServiceFailure.NotFound);
        await this.users.DidNotReceive().DeleteUserAsync(Arg.Any<int>());

        var result = await this.Admin.DeleteUserAsync(this.Actors.Admin, this.Actors.MemberId);

        result.Value.Should().Be(this.User(this.Actors.MemberId).DisplayOrUserName());
        await this.users.Received(1).DeleteUserAsync(this.Actors.MemberId);
    }

    [Test]
    public async Task Bulk_Actions_Skip_The_Own_User_And_Admins()
    {
        var selected = new[] { this.Actors.AdminId, this.Actors.HostAdminId, this.Actors.MemberId, this.Actors.ModeratorId, 99999 };

        var suspended = await this.Admin.BulkSuspendAsync(this.Actors.Admin, selected, 0, SuspendUnit.Hours, " Spam ");

        suspended.Should().Be(new BulkOutcome(2, 3));
        this.User(this.Actors.MemberId).SuspendedReason.Should().Be("Spam");
        this.User(this.Actors.MemberId).Suspended.Should().BeCloseTo(DateTime.UtcNow.AddHours(1), TimeSpan.FromMinutes(1));

        (await this.Admin.BulkUnsuspendAsync(this.Actors.Admin, selected)).Should().Be(new BulkOutcome(2, 3));
        this.User(this.Actors.MemberId).Suspended.Should().BeNull();

        (await this.Admin.BulkSetRoleAsync(this.Actors.Admin, selected, 99999, true)).Error.Should()
            .BeEquivalentTo(new { Page = "ADMIN_USERS", Tag = "BULK_NO_ROLE" });

        this.users.DeleteUserAsync(Arg.Any<int>()).Returns(true);

        (await this.Admin.BulkDeleteAsync(this.Actors.Admin, selected)).Should().Be(new BulkOutcome(2, 3));
    }

    [Test]
    public async Task The_List_Filter_And_The_Locking_Of_Inactive_Accounts()
    {
        // a "since" value that is not a number is 9999 days back (the "show all" option)
        this.Admin.GetUsersPaged(
            this.Actors.Admin,
            new UserListQuery("a", null, "x", null, true, 0, TestDatabase.RankId, 2, 20));

        this.users.Received(1).GetUsersPaged(
            TestDatabase.BoardId,
            2,
            20,
            "a",
            null,
            Arg.Is<DateTime?>(d => d < DateTime.UtcNow.AddDays(-9998)),
            true,
            null,
            TestDatabase.RankId,
            true,
            true);

        var lastVisit = DateTime.UtcNow.AddDays(-3);

        this.Admin.GetUsersPaged(this.Actors.Admin, new UserListQuery(null, null, "0", lastVisit, false, 0, 0, 0, 10));

        this.users.Received(1).GetUsersPaged(
            TestDatabase.BoardId,
            0,
            10,
            null,
            null,
            lastVisit,
            false,
            null,
            null,
            true,
            true);

        this.users.LockInactiveAccountsAsync(Arg.Any<DateTime>()).Returns(4);

        (await this.Admin.LockInactiveAccountsAsync(this.Actors.Admin, 0)).Should().Be(4);
        await this.users.Received(1).LockInactiveAccountsAsync(
            Arg.Is<DateTime>(d => d > DateTime.UtcNow.AddYears(-1).AddMinutes(-1) && d < DateTime.UtcNow.AddYears(-1).AddMinutes(1)));
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // NUnit keeps the fixture instance between the tests
        this.users = Substitute.For<IAspNetUsersHelper>();
        this.roles = Substitute.For<IAspNetRolesHelper>();
        this.notifications = Substitute.For<ISendNotification>();

        var dateTime = Substitute.For<IDateTimeService>();
        dateTime.GetUserDateTime(Arg.Any<DateTime>(), Arg.Any<TimeZoneInfo>()).Returns(c => c.ArgAt<DateTime>(0));

        builder.RegisterInstance(this.users).As<IAspNetUsersHelper>();
        builder.RegisterInstance(this.roles).As<IAspNetRolesHelper>();
        builder.RegisterInstance(this.notifications).As<ISendNotification>();
        builder.RegisterInstance(dateTime).As<IDateTimeService>();
        builder.RegisterType<UserAdminService>().As<IUserAdminService>().InstancePerLifetimeScope();
    }

    private Tuple<User, AspNetUsers, Rank, VAccess> BoardUser(int userId)
    {
        var user = this.User(userId);

        if (user is null)
        {
            return null;
        }

        var isAdmin = userId == this.Actors.AdminId || userId == this.Actors.HostAdminId ? 1 : 0;

        return Tuple.Create(user, new AspNetUsers { Id = $"key-{userId}" }, new Rank(), new VAccess { IsAdmin = isAdmin });
    }

    private User User(int userId)
    {
        using var db = this.Database.Open();

        return db.SingleById<User>(userId);
    }
}
