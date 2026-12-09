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

using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Services.Moderation;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// <see cref="MessageReportService"/> (the ReportPost page).
/// </summary>
[TestFixture]
public class MessageReportServiceTests : ServiceTestBase
{
    private int topicId;

    private int messageId;

    private IMessageReportService Service => this.Resolve<IMessageReportService>();

    [SetUp]
    public void SetUp()
    {
        this.topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "Reported topic");
        this.messageId = this.Database.AddMessage(this.topicId, this.Actors.ModeratorId, "Reported text");
    }

    [Test]
    public async Task Report_Stores_The_Report_And_Notifies_The_Moderators()
    {
        var result = await this.Service.ReportAsync(this.Actors.Member, this.messageId, "spam");

        result.Succeeded.Should().BeTrue();

        var reported = await this.Board.Current.GetRepository<MessageReported>().GetByIdAsync(this.messageId);
        reported.Message.Should().Be("Reported text");

        var audit = await this.Board.Current.GetRepository<MessageReportedAudit>()
                        .GetSingleAsync(a => a.MessageID == this.messageId && a.UserID == this.Actors.MemberId);
        audit.ReportedNumber.Should().Be(1);
        audit.ReportText.Should().EndWith("??spam");

        await this.Board.Notifications.Received(1).ToModeratorsThatMessageWasReportedAsync(
            this.Actors.ForumId,
            this.messageId,
            this.Actors.MemberId,
            "spam");
    }

    [Test]
    public async Task Reporting_Again_Counts_The_Report_But_Notifies_Only_Once()
    {
        await this.Service.ReportAsync(this.Actors.Member, this.messageId, "first");
        var result = await this.Service.ReportAsync(this.Actors.Member, this.messageId, "second");

        result.Succeeded.Should().BeTrue();

        var audit = await this.Board.Current.GetRepository<MessageReportedAudit>()
                        .GetSingleAsync(a => a.MessageID == this.messageId && a.UserID == this.Actors.MemberId);
        audit.ReportedNumber.Should().Be(2);

        await this.Board.Notifications.ReceivedWithAnyArgs(1)
            .ToModeratorsThatMessageWasReportedAsync(0, 0, 0, null);
    }

    [Test]
    public async Task Report_Does_Not_Notify_When_The_Board_Setting_Is_Off()
    {
        this.Board.BoardSettings.EmailModeratorsOnReportedPost = false;

        var result = await this.Service.ReportAsync(this.Actors.Member, this.messageId, "spam");

        result.Succeeded.Should().BeTrue();
        await this.Board.Notifications.DidNotReceiveWithAnyArgs()
            .ToModeratorsThatMessageWasReportedAsync(0, 0, 0, null);
    }

    [Test]
    public async Task Report_Accepts_An_Empty_Text()
    {
        var result = await this.Service.ReportAsync(this.Actors.Member, this.messageId, null);

        result.Succeeded.Should().BeTrue();
        await this.Board.Notifications.Received(1).ToModeratorsThatMessageWasReportedAsync(
            this.Actors.ForumId,
            this.messageId,
            this.Actors.MemberId,
            string.Empty);
    }

    [Test]
    public async Task Report_Fails_When_The_Text_Is_Too_Long()
    {
        this.Board.BoardSettings.MaxReportPostChars = 5;

        var result = await this.Service.ReportAsync(this.Actors.Member, this.messageId, "too long");

        result.Failure.Should().Be(ServiceFailure.Validation);
        result.Severity.Should().Be(MessageTypes.danger);
        result.Error.Should().BeEquivalentTo(
            new { Page = "REPORTPOST", Tag = "REPORTTEXT_TOOLONG", Args = new object[] { 5 }, Field = "Report" });

        (await this.Board.Current.GetRepository<MessageReported>().ExistsAsync(m => m.ID == this.messageId))
            .Should().BeFalse();
        await this.Board.Notifications.DidNotReceiveWithAnyArgs()
            .ToModeratorsThatMessageWasReportedAsync(0, 0, 0, null);
    }

    [Test]
    public async Task Report_Of_An_Unknown_Message_Is_Not_Found()
    {
        var result = await this.Service.ReportAsync(this.Actors.Member, 99999, "spam");

        result.Failure.Should().Be(ServiceFailure.NotFound);
    }

    [Test]
    public async Task Report_In_A_Forum_The_User_Cannot_Read_Is_Not_Found()
    {
        var hiddenForum = this.Database.AddForum("Hidden");
        var hiddenTopic = this.Database.AddTopic(hiddenForum, this.Actors.ModeratorId);
        var hiddenMessage = this.Database.AddMessage(hiddenTopic, this.Actors.ModeratorId);

        var result = await this.Service.ReportAsync(this.Actors.Member, hiddenMessage, "spam");

        result.Failure.Should().Be(ServiceFailure.NotFound);
        await this.Board.Notifications.DidNotReceiveWithAnyArgs()
            .ToModeratorsThatMessageWasReportedAsync(0, 0, 0, null);
    }

    [Test]
    public async Task Deleted_Message_Can_Only_Be_Reported_By_A_Moderator()
    {
        var deleted = this.Database.AddMessage(
            this.topicId,
            this.Actors.ModeratorId,
            configure: m => m.Flags |= (int)MessageFlags.Flags.IsDeleted);

        (await this.Service.ReportAsync(this.Actors.Member, deleted, "x")).Failure.Should()
            .Be(ServiceFailure.NotFound);
        (await this.Service.ReportAsync(this.Actors.Moderator, deleted, "x")).Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Guest_Cannot_Report_When_Only_Registered_Users_May()
    {
        this.Board.BoardSettings.ReportPostPermissions = (int)ViewPermissions.RegisteredUsers;

        var result = await this.Service.ReportAsync(this.Actors.Guest, this.messageId, "spam");

        result.Failure.Should().Be(ServiceFailure.AccessDenied);
    }

    [Test]
    public async Task Guest_Can_Report_When_Everyone_May()
    {
        this.Board.BoardSettings.ReportPostPermissions = (int)ViewPermissions.Everyone;

        var result = await this.Service.ReportAsync(this.Actors.Guest, this.messageId, "spam");

        result.Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Only_Admins_Can_Report_When_Nobody_May()
    {
        this.Board.BoardSettings.ReportPostPermissions = (int)ViewPermissions.Nobody;

        (await this.Service.ReportAsync(this.Actors.Member, this.messageId, "x")).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Service.ReportAsync(this.Actors.Admin, this.messageId, "x")).Succeeded.Should().BeTrue();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<MessageReportService>().As<IMessageReportService>().InstancePerLifetimeScope();
    }
}
