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
using SpinYaff.Core.Model;
using SpinYaff.Core.Services.Moderation;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// <see cref="IModerationService"/>: the approval queue, the reported posts and the forum access of users.
/// </summary>
[TestFixture]
public class ModerationServiceTests : ServiceTestBase
{
    private int topicId;

    private int unapprovedId;

    private IModerationService Moderation => this.Resolve<IModerationService>();

    [SetUp]
    public void SetUp()
    {
        this.topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Queue");
        this.Database.AddMessage(this.topicId, this.Actors.MemberId, "First");
        this.unapprovedId = this.Database.AddMessage(
            this.topicId,
            this.Actors.MemberId,
            "Waiting",
            configure: m => m.Flags &= ~(int)MessageFlags.Flags.IsApproved);
    }

    [Test]
    public async Task A_Moderator_Approves_Once()
    {
        (await this.Moderation.GetUnapprovedAsync(this.Actors.Moderator, this.Actors.ForumId))
            .Select(x => x.Item2.ID).Should().Equal(this.unapprovedId);

        var approved = await this.Moderation.ApproveMessageAsync(this.Actors.Moderator, this.Actors.ForumId, this.unapprovedId);

        approved.Value.Should().BeTrue();
        (await this.Messages.GetByIdAsync(this.unapprovedId)).MessageFlags.IsApproved.Should().BeTrue();
        await this.Board.Notifications.Received(1).ToWatchingUsersAsync(this.unapprovedId);
        this.Board.Events.OfType<MessageApprovedEvent>().Should()
            .ContainSingle(e => e.MessageId == this.unapprovedId && e.ModeratorId == this.Actors.ModeratorId);

        // the button sent twice
        (await this.Moderation.ApproveMessageAsync(this.Actors.Moderator, this.Actors.ForumId, this.unapprovedId)).Value
            .Should().BeFalse();
        await this.Board.Notifications.Received(1).ToWatchingUsersAsync(this.unapprovedId);
    }

    [Test]
    public async Task Others_Can_Not_Approve()
    {
        (await this.Moderation.GetUnapprovedAsync(this.Actors.Member, this.Actors.ForumId)).Should().BeEmpty();
        (await this.Moderation.ApproveMessageAsync(this.Actors.Member, this.Actors.ForumId, this.unapprovedId)).Failure
            .Should().Be(ServiceFailure.AccessDenied);

        // the message is not in the given forum
        var otherForum = this.Database.AddForum("Other");
        this.Database.AddForumAccess(this.Actors.ModeratorId, otherForum, AccessFlags.Flags.ReadAccess | AccessFlags.Flags.ModeratorAccess);

        (await this.Moderation.ApproveMessageAsync(this.Actors.Moderator, otherForum, this.unapprovedId)).Failure
            .Should().Be(ServiceFailure.AccessDenied);

        (await this.Messages.GetByIdAsync(this.unapprovedId)).MessageFlags.IsApproved.Should().BeFalse();
        this.Board.Events.OfType<MessageApprovedEvent>().Should().BeEmpty();
    }

    [Test]
    public async Task Admins_Moderate_Without_Moderator_Rights()
    {
        (await this.Moderation.ApproveMessageAsync(this.Actors.Admin, this.Actors.ForumId, this.unapprovedId)).Value
            .Should().BeTrue();
    }

    [Test]
    public async Task Rejecting_Erases_The_Post()
    {
        (await this.Moderation.RejectMessageAsync(this.Actors.Member, this.Actors.ForumId, this.unapprovedId)).Failure
            .Should().Be(ServiceFailure.AccessDenied);

        (await this.Moderation.RejectMessageAsync(this.Actors.Moderator, this.Actors.ForumId, this.unapprovedId))
            .Succeeded.Should().BeTrue();

        (await this.Messages.GetByIdAsync(this.unapprovedId)).Should().BeNull();
        this.Board.Events.OfType<MessageRejectedEvent>().Should().ContainSingle(e => e.MessageId == this.unapprovedId);
    }

    [Test]
    public async Task Report_Copy_Over_And_Resolve()
    {
        var message = await this.Messages.GetByIdAsync(this.unapprovedId);

        await this.Board.Current.GetRepository<MessageReported>().ReportAsync(message, this.Actors.MemberId, DateTime.UtcNow, "spam");
        await this.Messages.UpdateOnlyAsync(() => new Message { MessageText = "Edited" }, m => m.ID == this.unapprovedId);

        (await this.Moderation.GetReportedAsync(this.Actors.Member, this.Actors.ForumId)).Should().BeEmpty();
        (await this.Moderation.GetReportedAsync(this.Actors.Moderator, this.Actors.ForumId)).Should().ContainSingle();
        (await this.Moderation.GetMessageTopicAsync(this.Actors.Moderator, this.Actors.ForumId, this.unapprovedId))
            .TopicName.Should().Be("Queue");

        (await this.Moderation.CopyOverReportedAsync(this.Actors.Moderator, this.Actors.ForumId, this.unapprovedId))
            .Succeeded.Should().BeTrue();
        (await this.Board.Current.GetRepository<MessageReported>().GetByIdAsync(this.unapprovedId)).Message.Should()
            .Be("Edited");

        (await this.Moderation.ResolveReportAsync(this.Actors.Member, this.Actors.ForumId, this.unapprovedId)).Failure
            .Should().Be(ServiceFailure.AccessDenied);
        (await this.Moderation.ResolveReportAsync(this.Actors.Moderator, this.Actors.ForumId, this.unapprovedId))
            .Succeeded.Should().BeTrue();

        var report = await this.Board.Current.GetRepository<MessageReported>().GetByIdAsync(this.unapprovedId);

        report.Resolved.Should().BeTrue();
        report.ResolvedBy.Should().Be(this.Actors.ModeratorId);
    }

    [Test]
    public async Task Overview_Of_The_Moderated_Forums()
    {
        (await this.Moderation.GetOverviewAsync(this.Actors.Member)).Forums.Should().BeEmpty();

        var (categories, forums) = await this.Moderation.GetOverviewAsync(this.Actors.Moderator);

        categories.Should().NotBeEmpty();
        forums.Should().Contain(f => f.ForumID == this.Actors.ForumId);
    }

    [Test]
    public async Task Forum_Topics_And_Selection()
    {
        (await this.Moderation.GetForumTopicsAsync(this.Actors.Member, this.Actors.ForumId, 0, 10)).Should().BeEmpty();
        (await this.Moderation.GetForumTopicsAsync(this.Actors.Moderator, this.Actors.ForumId, 0, 10)).Select(t => t.TopicID)
            .Should().Contain(this.topicId);

        (await this.Moderation.IsTopicInForumAsync(this.Actors.ForumId, this.topicId)).Should().BeTrue();
        (await this.Moderation.IsTopicInForumAsync(this.Actors.ForumId + 1000, this.topicId)).Should().BeFalse();
    }

    [Test]
    public async Task Admins_Set_And_Remove_The_Forum_Access_Of_Users()
    {
        var maskId = this.Board.Current.GetRepository<AccessMask>().Insert(
            new AccessMask { BoardID = this.Board.Current.PageBoardID, Name = "Special", Flags = 1, SortOrder = 9 });

        (await this.Moderation.SetUserForumAccessAsync(this.Actors.Moderator, this.Actors.ForumId, this.Actors.MemberId, maskId))
            .Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Moderation.SetUserForumAccessAsync(this.Actors.Admin, this.Actors.ForumId, this.Actors.MemberId, 99999))
            .Failure.Should().Be(ServiceFailure.NotFound);

        (await this.Moderation.SetUserForumAccessAsync(this.Actors.Admin, this.Actors.ForumId, this.Actors.MemberId, maskId))
            .Succeeded.Should().BeTrue();

        (await this.Moderation.GetForumUsersAsync(this.Actors.Admin, this.Actors.ForumId, this.Actors.MemberId))
            .Should().ContainSingle(x => x.Item2.AccessMaskID == maskId);

        (await this.Moderation.RemoveUserForumAccessAsync(this.Actors.Moderator, this.Actors.ForumId, this.Actors.MemberId))
            .Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Moderation.RemoveUserForumAccessAsync(this.Actors.Admin, this.Actors.ForumId, this.Actors.MemberId))
            .Succeeded.Should().BeTrue();

        (await this.Moderation.GetForumUsersAsync(this.Actors.Admin, this.Actors.ForumId, this.Actors.MemberId)).Should().BeEmpty();
    }

    [Test]
    [Description("The selected posts that wait for the approval are approved at once; approved, unknown and other posts are left out")]
    public async Task Approve_Selected_Test()
    {
        var second = this.Database.AddMessage(
            this.topicId,
            this.Actors.MemberId,
            "Waiting too",
            configure: m => m.Flags &= ~(int)MessageFlags.Flags.IsApproved);
        var approvedPost = (await this.Messages.GetAsync(m => m.TopicID == this.topicId && m.MessageText == "First")).Single().ID;

        var result = await this.Moderation.ApproveMessagesAsync(
                         this.Actors.Moderator,
                         this.Actors.ForumId,
                         [this.unapprovedId, second, second, approvedPost, 999999]);

        result.Succeeded.Should().BeTrue();
        result.Value.Should().Be(2);
        (await this.Messages.GetByIdAsync(second)).MessageFlags.IsApproved.Should().BeTrue();
        this.Board.Events.OfType<MessageApprovedEvent>().Should().HaveCount(2);

        // nothing left to approve
        (await this.Moderation.ApproveMessagesAsync(this.Actors.Moderator, this.Actors.ForumId, [this.unapprovedId])).Succeeded
            .Should().BeFalse();
        (await this.Moderation.ApproveMessagesAsync(this.Actors.Moderator, this.Actors.ForumId, null)).Succeeded.Should().BeFalse();
    }

    [Test]
    [Description("The selected posts that wait for the approval are deleted at once; members delete nothing")]
    public async Task Delete_Selected_Test()
    {
        var second = this.Database.AddMessage(
            this.topicId,
            this.Actors.MemberId,
            "Waiting too",
            configure: m => m.Flags &= ~(int)MessageFlags.Flags.IsApproved);

        (await this.Moderation.RejectMessagesAsync(this.Actors.Member, this.Actors.ForumId, [this.unapprovedId, second])).Succeeded
            .Should().BeFalse();

        var result = await this.Moderation.RejectMessagesAsync(this.Actors.Moderator, this.Actors.ForumId, [this.unapprovedId, second]);

        result.Value.Should().Be(2);
        (await this.Messages.GetByIdAsync(this.unapprovedId)).Should().BeNull();
        (await this.Messages.GetByIdAsync(second)).Should().BeNull();
        this.Board.Events.OfType<MessageRejectedEvent>().Should().HaveCount(2);
    }

    [Test]
    [Description("The authors of the queue: only for moderators of the forum")]
    public async Task Authors_Test()
    {
        (await this.Moderation.GetAuthorsAsync(this.Actors.Moderator, this.Actors.ForumId, [this.Actors.MemberId, this.Actors.MemberId]))
            .Keys.Should().Equal(this.Actors.MemberId);
        (await this.Moderation.GetAuthorsAsync(this.Actors.Member, this.Actors.ForumId, [this.Actors.MemberId])).Should().BeEmpty();
    }

    private IRepository<Message> Messages => this.Board.Current.GetRepository<Message>();

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<ModerationService>().As<IModerationService>().InstancePerLifetimeScope();
        builder.RegisterInstance(Substitute.For<IActivityStream>()).As<IActivityStream>();
    }
}
