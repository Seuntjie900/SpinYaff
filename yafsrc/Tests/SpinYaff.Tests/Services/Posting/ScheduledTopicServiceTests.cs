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

namespace SpinYaff.Tests.Services.Posting;

using System;
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// Scheduled topics and timed sticky topics (upstream YAF.NET ScheduledTopicTests, on the service).
/// </summary>
[TestFixture]
public class ScheduledTopicServiceTests : ServiceTestBase
{
    private IScheduledTopicService Service => this.Resolve<IScheduledTopicService>();

    private IRepository<ScheduledTopic> Scheduled => this.Resolve<IRepository<ScheduledTopic>>();

    [SetUp]
    public void SetUpScheduled()
    {
        this.Board.BoardSettings.PostFloodDelay = 0;
        this.Board.BoardSettings.MaxPostSize = 1000;
    }

    [Test]
    [Description("Admins, moderators and members with the priority access schedule topics, other members and guests not; the time must be in the future")]
    public async Task Who_Schedules_Test()
    {
        (await this.Service.CanScheduleAsync(this.Actors.Moderator, this.Actors.ForumId)).Should().BeTrue();
        (await this.Service.CanScheduleAsync(this.Actors.Member, this.Actors.ForumId)).Should().BeFalse();
        (await this.Service.CanScheduleAsync(this.Actors.Guest, this.Actors.ForumId)).Should().BeFalse();

        var priorityMember = this.PriorityMember();

        (await this.Service.CanScheduleAsync(priorityMember, this.Actors.ForumId)).Should().BeTrue();

        (await this.Service.ScheduleAsync(this.Actors.Member, this.NewTopic(), DateTime.UtcNow.AddHours(1), null)).Failure
            .Should().Be(ServiceFailure.AccessDenied);

        var past = await this.Service.ScheduleAsync(priorityMember, this.NewTopic(), DateTime.UtcNow, null);

        past.Succeeded.Should().BeFalse();
        past.Error.Tag.Should().Be("PUBLISH_AT_PAST");

        (await this.Scheduled.GetAsync(s => true)).Should().BeEmpty();
    }

    [Test]
    [Description("A scheduled topic is listed for its author and deletes the draft of the new topic; it is published when it is due, in the name of the author")]
    public async Task Schedule_And_Publish_Test()
    {
        var author = this.PriorityMember();

        await this.Resolve<IDraftService>().SaveAsync(author, this.Actors.ForumId, null, new DraftData { Subject = "Draft", Message = "text" });

        var result = await this.Service.ScheduleAsync(author, this.NewTopic(priority: 1), DateTime.UtcNow.AddHours(2), DateTime.UtcNow.AddDays(3));

        result.Succeeded.Should().BeTrue();
        result.Value.PriorityEnd.Should().NotBeNull();

        (await this.Service.GetOwnScheduledAsync(author)).Select(s => s.Scheduled.Subject).Should().Equal("Later");
        (await this.Service.GetOwnScheduledAsync(this.Actors.Moderator)).Should().BeEmpty();
        (await this.Resolve<IDraftService>().GetOwnDraftsAsync(author)).Should().BeEmpty("the draft became the scheduled topic");

        (await this.Service.PublishDueAsync(DateTime.UtcNow)).Should().Be(0, "it is not due yet");
        (await this.Service.PublishDueAsync(DateTime.UtcNow.AddHours(3))).Should().Be(1);

        var topic = (await this.Resolve<IRepository<Topic>>().GetAsync(t => t.TopicName == "Later")).Single();
        var message = (await this.Resolve<IRepository<Message>>().GetAsync(m => m.TopicID == topic.ID)).Single();
        var user = await this.Resolve<IRepository<User>>().GetByIdAsync(author.UserId);

        topic.UserID.Should().Be(author.UserId);
        topic.Priority.Should().Be(1);
        topic.PriorityEnd.Should().NotBeNull();
        message.UserDisplayName.Should().Be(user.DisplayName, "the name of the author, not of the page user");
        message.MessageText.Should().Be("Published later");

        (await this.Scheduled.GetAsync(s => true)).Should().BeEmpty();
    }

    [Test]
    [Description("A topic whose author can't post in the forum anymore is not published")]
    public async Task Not_Published_Without_Access_Test()
    {
        var author = this.PriorityMember();

        await this.Service.ScheduleAsync(author, this.NewTopic(), DateTime.UtcNow.AddHours(1), null);

        await this.Resolve<IRepository<Forum>>().UpdateOnlyAsync(
            () => new Forum { Flags = (int)ForumFlags.Flags.IsLocked },
            f => f.ID == this.Actors.ForumId);

        (await this.Service.PublishDueAsync(DateTime.UtcNow.AddHours(2))).Should().Be(0);
        (await this.Resolve<IRepository<Topic>>().GetAsync(t => t.TopicName == "Later")).Should().BeEmpty();
        (await this.Scheduled.GetAsync(s => true)).Should().BeEmpty("it is dropped (and logged)");
    }

    [Test]
    [Description("Publish now, edit as a draft again and delete: only the own scheduled topics")]
    public async Task Publish_Now_Edit_Delete_Test()
    {
        var author = this.PriorityMember();

        var first = (await this.Service.ScheduleAsync(author, this.NewTopic("First"), DateTime.UtcNow.AddDays(1), null)).Value;
        var second = (await this.Service.ScheduleAsync(author, this.NewTopic("Second"), DateTime.UtcNow.AddDays(2), null)).Value;
        var third = (await this.Service.ScheduleAsync(author, this.NewTopic("Third"), DateTime.UtcNow.AddDays(3), null)).Value;

        (await this.Service.PublishNowAsync(this.Actors.Moderator, first.ID)).Failure.Should().Be(ServiceFailure.NotFound);
        (await this.Service.PublishNowAsync(author, first.ID)).Value.TopicName.Should().Be("First");

        (await this.Service.EditAsDraftAsync(author, second.ID)).Value.Should().Be(this.Actors.ForumId);
        (await this.Resolve<IDraftService>().GetOwnDraftsAsync(author)).Single().Draft.Subject.Should().Be("Second");

        (await this.Service.DeleteOwnAsync(this.Actors.Moderator, third.ID)).Should().BeFalse();
        (await this.Service.DeleteOwnAsync(author, third.ID)).Should().BeTrue();

        (await this.Service.GetOwnScheduledAsync(author)).Should().BeEmpty();
    }

    [Test]
    [Description("A sticky topic or announcement becomes a normal topic when its time ended; the end needs the priority access")]
    public async Task Priority_End_Test()
    {
        var starter = this.PriorityMember();
        var other = this.PriorityMember();

        var sticky = this.Database.AddTopic(this.Actors.ForumId, starter.UserId, "Sticky", t => t.Priority = 1);
        var normal = this.Database.AddTopic(this.Actors.ForumId, starter.UserId, "Normal");

        (await this.Service.SetPriorityEndAsync(this.Actors.Member, sticky, DateTime.UtcNow.AddHours(-1))).Failure
            .Should().Be(ServiceFailure.AccessDenied, "no priority access");
        (await this.Service.SetPriorityEndAsync(other, sticky, DateTime.UtcNow.AddHours(-1))).Failure
            .Should().Be(ServiceFailure.AccessDenied, "not the own topic");

        (await this.Service.SetPriorityEndAsync(starter, sticky, DateTime.UtcNow.AddHours(-1))).Succeeded.Should().BeTrue();
        (await this.Service.SetPriorityEndAsync(starter, normal, DateTime.UtcNow.AddHours(-1))).Succeeded.Should().BeTrue();

        var topics = this.Resolve<IRepository<Topic>>();

        (await topics.GetByIdAsync(normal)).PriorityEnd.Should().BeNull("a normal topic has no end");

        (await this.Service.EndPrioritiesAsync(DateTime.UtcNow)).Should().Be(1);

        var topic = await topics.GetByIdAsync(sticky);

        topic.Priority.Should().Be(0);
        topic.PriorityEnd.Should().BeNull();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the posting service of the board context publishes the topics
        builder.RegisterInstance(Substitute.For<ISpamCheck>()).As<ISpamCheck>();
        builder.RegisterInstance(Substitute.For<IAspNetUsersHelper>()).As<IAspNetUsersHelper>();
        builder.RegisterInstance(Substitute.For<IActivityStream>()).As<IActivityStream>();
        builder.RegisterInstance(Substitute.For<IUserDisplayName>()).As<IUserDisplayName>();
    }

    private NewTopicCommand NewTopic(string subject = "Later", int priority = 0)
    {
        return new NewTopicCommand(this.Actors.ForumId, subject, "Description", null, "Published later", priority, false, false, null);
    }

    private IForumActor PriorityMember()
    {
        var userId = this.Database.AddUser($"Priority {Guid.NewGuid():N}"[..20]);

        this.Database.AddForumAccess(userId, this.Actors.ForumId, TestDatabase.MemberAccess | AccessFlags.Flags.PriorityAccess);

        return this.Resolve<IForumActorFactory>().ForUser(userId);
    }
}
