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

namespace SpinYaff.Tests.Services.Moderation;

using System;
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Core.Services.Moderation;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// The warnings of members (upstream YAF.NET UserWarningRepositoryTests, on the service).
/// </summary>
[TestFixture]
public class UserWarningServiceTests : ServiceTestBase
{
    private int topic;

    private int post;

    private IUserWarningService Service => this.Resolve<IUserWarningService>();

    [SetUp]
    public void SetUpWarnings()
    {
        this.topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);
        this.post = this.Database.AddMessage(this.topic, this.Actors.MemberId, "first post");
    }

    [Test]
    [Description("A warning returns the active points; the reason is trimmed and cut to 255 characters, negative points are 0")]
    public async Task Warn_Test()
    {
        var result = await this.Service.WarnAsync(this.Actors.Moderator, this.post, $"  {new string('r', 300)}  ", 3, 30, false);

        result.Succeeded.Should().BeTrue();
        result.Value.ActivePoints.Should().Be(3);
        result.Value.SuspendedUntil.Should().BeNull();

        (await this.Service.WarnAsync(this.Actors.Moderator, this.post, "again", -5, 0, false)).Value.ActivePoints.Should().Be(3);

        var (warnings, points) = await this.Service.GetWarningsAsync(this.Actors.Moderator, this.post);

        points.Should().Be(3);
        warnings.Should().HaveCount(2);
        warnings.Should().OnlyContain(w => w.Moderator.ID == this.Actors.ModeratorId && w.Warning.MessageID == this.post);

        var first = warnings.Single(w => w.Warning.Points == 3).Warning;

        first.Reason.Should().Be(new string('r', 255));
        first.Expires.Should().BeCloseTo(DateTime.UtcNow.AddDays(30), TimeSpan.FromMinutes(1));
        warnings.Single(w => w.Warning.Points == 0).Warning.Expires.Should().BeNull("0 days: the points always count");
    }

    [Test]
    [Description("A warning needs a reason")]
    public async Task Warn_Without_Reason_Test()
    {
        (await this.Service.WarnAsync(this.Actors.Moderator, this.post, "   ", 1, 0, false)).Succeeded.Should().BeFalse();

        (await this.Service.GetWarningsAsync(this.Actors.Moderator, this.post)).Warnings.Should().BeEmpty();
    }

    [Test]
    [Description("Expired warnings are listed, but their points do not count")]
    public async Task Expired_Warnings_Do_Not_Count_Test()
    {
        await this.Service.WarnAsync(this.Actors.Moderator, this.post, "old", 5, 1, false);
        await this.Service.WarnAsync(this.Actors.Moderator, this.post, "new", 2, 0, false);

        await this.Resolve<IRepository<UserWarning>>().UpdateOnlyAsync(
            () => new UserWarning { Expires = DateTime.UtcNow.AddDays(-1) },
            w => w.Reason == "old");

        var (warnings, points) = await this.Service.GetWarningsAsync(this.Actors.Moderator, this.post);

        warnings.Should().HaveCount(2);
        points.Should().Be(2);
    }

    [Test]
    [Description("Only the warning that reaches the limit suspends, a limit of 0 never suspends")]
    public void Reaches_Suspension_Test()
    {
        UserWarningService.ReachesSuspension(5, 10, 10).Should().BeTrue();
        UserWarningService.ReachesSuspension(10, 12, 10).Should().BeFalse("the member already reached the limit");
        UserWarningService.ReachesSuspension(5, 9, 10).Should().BeFalse();
        UserWarningService.ReachesSuspension(0, 100, 0).Should().BeFalse();
    }

    [Test]
    [Description("Who can warn: moderators of the forum warn members, not themselves, admins or (unless admin) moderators")]
    public async Task Who_Can_Warn_Test()
    {
        (await this.Service.GetWarnableAuthorAsync(this.Actors.Moderator, this.post)).ID.Should().Be(this.Actors.MemberId);
        (await this.Service.GetWarnableAuthorAsync(this.Actors.Member, this.post)).Should().BeNull("members do not warn");
        (await this.Service.GetWarnableAuthorAsync(this.Actors.Guest, this.post)).Should().BeNull();

        var own = this.Database.AddMessage(this.topic, this.Actors.ModeratorId, "moderator post");
        var admins = this.Database.AddMessage(this.topic, this.Actors.AdminId, "admin post");

        (await this.Service.GetWarnableAuthorAsync(this.Actors.Moderator, own)).Should().BeNull("not the own post");
        (await this.Service.GetWarnableAuthorAsync(this.Actors.Moderator, admins)).Should().BeNull("admins are not warned");
        (await this.Service.GetWarnableAuthorAsync(this.Actors.Admin, own)).ID.Should().Be(this.Actors.ModeratorId, "admins warn moderators");

        (await this.Service.WarnAsync(this.Actors.Member, this.post, "no", 1, 0, false)).Succeeded.Should().BeFalse();
        (await this.Service.WarnAsync(this.Actors.Moderator, admins, "no", 1, 0, false)).Succeeded.Should().BeFalse();
    }

    [Test]
    [Description("A warning is removed only for the author of the post")]
    public async Task Remove_Test()
    {
        await this.Service.WarnAsync(this.Actors.Moderator, this.post, "remove me", 4, 0, false);

        var warning = (await this.Service.GetWarningsAsync(this.Actors.Moderator, this.post)).Warnings.Single().Warning;

        var other = this.Database.AddMessage(this.topic, this.Actors.HostAdminId, "other");

        (await this.Service.RemoveAsync(this.Actors.Member, this.post, warning.ID)).Succeeded.Should().BeFalse();
        (await this.Service.RemoveAsync(this.Actors.Moderator, other, warning.ID)).Succeeded.Should().BeFalse();
        (await this.Service.RemoveAsync(this.Actors.Moderator, this.post, warning.ID)).Succeeded.Should().BeTrue();

        (await this.Service.GetWarningsAsync(this.Actors.Moderator, this.post)).ActivePoints.Should().Be(0);
    }

    [Test]
    [Description("The warnings of a topic by post: moderators see all, the author the own warnings, other members none")]
    public async Task Topic_Warnings_Test()
    {
        var second = this.Database.AddMessage(this.topic, this.Actors.MemberId, "second post");
        var otherTopic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);
        var elsewhere = this.Database.AddMessage(otherTopic, this.Actors.MemberId, "elsewhere");

        await this.Service.WarnAsync(this.Actors.Moderator, this.post, "one", 1, 0, false);
        await this.Service.WarnAsync(this.Actors.Moderator, this.post, "two", 1, 0, false);
        await this.Service.WarnAsync(this.Actors.Moderator, second, "three", 1, 0, false);
        await this.Service.WarnAsync(this.Actors.Moderator, elsewhere, "four", 1, 0, false);

        var forModerator = await this.Service.GetTopicWarningsAsync(this.Actors.Moderator, this.topic);

        forModerator.Keys.Should().BeEquivalentTo([this.post, second]);
        forModerator[this.post].Select(w => w.Reason).Should().Equal("one", "two");

        (await this.Service.GetTopicWarningsAsync(this.Actors.Member, this.topic)).Keys.Should().BeEquivalentTo([this.post, second]);
        (await this.Service.GetTopicWarningsAsync(this.Actors.HostAdmin, this.topic)).Should().BeEmpty("not a moderator, not the author");
        (await this.Service.GetTopicWarningsAsync(this.Actors.Guest, this.topic)).Should().BeEmpty();
    }

    [Test]
    [Description("Erasing the post keeps the warning (its points count) without the post")]
    public async Task Erase_Message_Keeps_Warning_Test()
    {
        var second = this.Database.AddMessage(this.topic, this.Actors.MemberId, "second post");

        await this.Service.WarnAsync(this.Actors.Moderator, second, "erased", 2, 0, false);

        var messages = this.Resolve<IRepository<Message>>();

        await messages.DeleteAsync(this.Actors.ForumId, this.topic, await messages.GetByIdAsync(second), true, string.Empty, false, true);

        var warning = (await this.Resolve<IRepository<UserWarning>>().GetAsync(w => w.UserID == this.Actors.MemberId)).Single();

        warning.MessageID.Should().BeNull();

        (await this.Service.GetWarningsAsync(this.Actors.Moderator, this.post)).ActivePoints.Should().Be(2);
    }

    [Test]
    [Description("Deleting a user removes the warnings of the user")]
    public async Task Delete_User_Deletes_Warnings_Test()
    {
        await this.Service.WarnAsync(this.Actors.Moderator, this.post, "gone", 2, 0, false);

        var users = this.Resolve<IRepository<User>>();

        await users.DeleteAsync(await users.GetByIdAsync(this.Actors.MemberId));

        (await this.Resolve<IRepository<UserWarning>>().GetAsync(w => w.UserID == this.Actors.MemberId)).Should().BeEmpty();
    }

    [Test]
    [Description("The warning that reaches the points of the board suspends the author; the author gets a private message")]
    public async Task Suspend_And_Message_Test()
    {
        this.Board.BoardSettings.WarningSuspendPoints = 5;
        this.Board.BoardSettings.WarningSuspendDays = 3;

        (await this.Service.WarnAsync(this.Actors.Moderator, this.post, "first", 3, 0, true)).Value.SuspendedUntil.Should().BeNull();

        var result = await this.Service.WarnAsync(this.Actors.Moderator, this.post, "second", 2, 0, true);

        result.Value.ActivePoints.Should().Be(5);
        result.Value.SuspendedUntil.Should().BeCloseTo(DateTime.UtcNow.AddDays(3), TimeSpan.FromMinutes(1));

        var member = await this.Resolve<IRepository<User>>().GetByIdAsync(this.Actors.MemberId);

        member.Suspended.Should().BeCloseTo(DateTime.UtcNow.AddDays(3), TimeSpan.FromMinutes(1));
        member.SuspendedBy.Should().Be(this.Actors.ModeratorId);

        (await this.Resolve<IRepository<PrivateMessage>>().GetAsync(m => m.ToUserId == this.Actors.MemberId)).Should().HaveCount(2);

        (await this.Service.WarnAsync(this.Actors.Moderator, this.post, "third", 2, 0, false)).Value.SuspendedUntil.Should()
            .BeNull("only the warning that reaches the limit suspends");
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context; the suspension notice is not sent here
        builder.RegisterInstance(Substitute.For<IDateTimeService>()).As<IDateTimeService>();
        builder.RegisterInstance(Substitute.For<ISendNotification>()).As<ISendNotification>();
    }
}
