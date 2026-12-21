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

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The moderation log and the appeals (upstream YAF.NET ModerationLogTests, on the service).
/// </summary>
[TestFixture]
public class ModerationLogServiceTests : ServiceTestBase
{
    private IModerationLog Service => this.Resolve<IModerationLog>();

    [Test]
    [Description("An action on the post of another member is logged with the topic and the member gets a notification, an action on the own post is no moderation")]
    public async Task AddAsync_Logs_And_Notifies_Test()
    {
        var (topic, message) = this.AddPost(this.Actors.MemberId);

        var entry = await this.Service.AddAsync(
                        this.Actors.Moderator,
                        ModerationActionType.DeletePost,
                        this.Actors.MemberId,
                        topic,
                        message,
                        "  spam  ");

        entry.Should().NotBeNull();
        entry.ForumID.Should().Be(this.Actors.ForumId);
        entry.TopicID.Should().Be(topic.ID);
        entry.Subject.Should().Be(topic.TopicName);
        entry.Reason.Should().Be("spam");
        entry.ModeratorID.Should().Be(this.Actors.ModeratorId);

        var notifications = await this.Resolve<IRepository<Activity>>().GetAsync(
                                a => a.UserID == this.Actors.MemberId && a.TypeKey == NotificationTypeKeys.ModerationAction);

        notifications.Should().ContainSingle().Which.EntityKey.Should().Be(entry.ID.ToString());

        (await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.DeletePost, this.Actors.ModeratorId, topic))
            .Should().BeNull("the own post");
    }

    [Test]
    [Description("Only the member can appeal, once, against an appealable action within the days of the board setting")]
    public async Task Appeal_Rules_Test()
    {
        var (topic, message) = this.AddPost(this.Actors.MemberId);

        var entry = await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.DeletePost, this.Actors.MemberId, topic, message);
        var restore = await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.RestorePost, this.Actors.MemberId, topic, message);

        this.Service.CanAppeal(entry, this.Actors.MemberId).Should().BeTrue();
        this.Service.CanAppeal(entry, this.Actors.AdminId).Should().BeFalse("not the member");
        this.Service.CanAppeal(restore, this.Actors.MemberId).Should().BeFalse("a restore is no decision against the member");

        (await this.Service.AppealAsync(this.Actors.Admin, entry.ID, "why")).Succeeded.Should().BeFalse();
        (await this.Service.AppealAsync(this.Actors.Member, entry.ID, "   ")).Error.Tag.Should().Be("APPEAL_EMPTY");
        (await this.Service.AppealAsync(this.Actors.Member, entry.ID, "it was no spam")).Succeeded.Should().BeTrue();
        (await this.Service.AppealAsync(this.Actors.Member, entry.ID, "again")).Error.Tag.Should().Be("APPEAL_CLOSED", "once");

        var saved = await this.Resolve<IRepository<ModerationAction>>().GetByIdAsync(entry.ID);

        saved.AppealStatus.Should().Be((int)AppealStatus.Open);
        saved.AppealText.Should().Be("it was no spam");

        this.Board.BoardSettings.AppealDays = 0;

        var later = await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.LockTopic, this.Actors.MemberId, topic);

        this.Service.CanAppeal(later, this.Actors.MemberId).Should().BeFalse("no appeals on the board");
    }

    [Test]
    [Description("Another moderator of the forum decides an appeal, not the moderator who made the decision or the member; a suspension only an administrator")]
    public async Task CanDecide_Test()
    {
        var (topic, message) = this.AddPost(this.Actors.MemberId);
        var other = this.AddModerator("Other Moderator");

        var entry = await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.DeletePost, this.Actors.MemberId, topic, message);
        var suspend = await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.Suspend, this.Actors.MemberId);

        await this.Service.AppealAsync(this.Actors.Member, entry.ID, "please");
        await this.Service.AppealAsync(this.Actors.Member, suspend.ID, "please");

        entry = await this.Resolve<IRepository<ModerationAction>>().GetByIdAsync(entry.ID);
        suspend = await this.Resolve<IRepository<ModerationAction>>().GetByIdAsync(suspend.ID);

        (await this.Service.CanDecideAsync(this.Actors.Moderator, entry)).Should().BeFalse("the own decision");
        (await this.Service.CanDecideAsync(this.Actors.Member, entry)).Should().BeFalse("the member");
        (await this.Service.CanDecideAsync(other, entry)).Should().BeTrue();
        (await this.Service.CanDecideAsync(this.Actors.Admin, entry)).Should().BeTrue();

        (await this.Service.CanDecideAsync(other, suspend)).Should().BeFalse("a suspension only an administrator");
        (await this.Service.CanDecideAsync(this.Actors.Admin, suspend)).Should().BeTrue();

        var appeals = await this.Service.GetDecidableAppealsAsync(other);

        appeals.Actions.Select(a => a.ID).Should().Equal(entry.ID);
        appeals.Total.Should().Be(2, "the open appeals of the board");
    }

    [Test]
    [Description("An accepted appeal restores the post, unlocks the topic, removes the warning and ends the suspension, the member gets a notification; a decided appeal is not decided again")]
    public async Task Decide_Accept_Undoes_Test()
    {
        var (topic, message) = this.AddPost(this.Actors.MemberId, 2);
        var messages = this.Resolve<IRepository<Message>>();
        var topics = this.Resolve<IRepository<Topic>>();
        var users = this.Resolve<IRepository<User>>();

        // a deleted reply
        var reply = messages.Get(m => m.TopicID == topic.ID && m.Position == 1).Single();
        var deleted = reply.MessageFlags;

        deleted.IsDeleted = true;

        await messages.UpdateOnlyAsync(() => new Message { Flags = deleted.BitValue }, m => m.ID == reply.ID);

        // a locked topic
        var locked = topic.TopicFlags;

        locked.IsLocked = true;

        topics.Lock(topic.ID, locked.BitValue);

        // a warning and a suspension
        var warningId = await this.Resolve<IRepository<UserWarning>>().InsertAsync(
                            new UserWarning
                                {
                                    UserID = this.Actors.MemberId,
                                    MessageID = message,
                                    WarnedBy = this.Actors.ModeratorId,
                                    Reason = "rude",
                                    Points = 5,
                                    Created = DateTime.UtcNow
                                });

        await users.SuspendAsync(this.Actors.MemberId, DateTime.UtcNow.AddDays(3), "warned", this.Actors.ModeratorId);

        var entries = new[]
                          {
                              await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.DeletePost, this.Actors.MemberId, topic, reply.ID),
                              await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.LockTopic, this.Actors.MemberId, topic),
                              await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.Warn, this.Actors.MemberId, topic, message, "rude", "5", warningId),
                              await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.Suspend, this.Actors.MemberId)
                          };

        foreach (var entry in entries)
        {
            (await this.Service.AppealAsync(this.Actors.Member, entry.ID, "please")).Succeeded.Should().BeTrue();
            (await this.Service.DecideAsync(this.Actors.Admin, entry.ID, true, null)).Succeeded.Should().BeTrue("an accepted appeal needs no answer");
        }

        messages.GetById(reply.ID).MessageFlags.IsDeleted.Should().BeFalse();
        topics.GetById(topic.ID).TopicFlags.IsLocked.Should().BeFalse();
        (await this.Resolve<IRepository<UserWarning>>().GetByIdAsync(warningId)).Should().BeNull();
        (await users.GetByIdAsync(this.Actors.MemberId)).Suspended.Should().BeNull();

        (await this.Resolve<IRepository<Activity>>().GetAsync(
             a => a.UserID == this.Actors.MemberId && a.TypeKey == NotificationTypeKeys.AppealDecided)).Should().HaveCount(4);

        (await this.Service.DecideAsync(this.Actors.Admin, entries[0].ID, false, "no")).Succeeded.Should().BeFalse("decided already");
    }

    [Test]
    [Description("A rejected appeal keeps the decision and saves the answer; a rejection needs an answer")]
    public async Task Decide_Reject_Test()
    {
        var (topic, _) = this.AddPost(this.Actors.MemberId);
        var locked = topic.TopicFlags;

        locked.IsLocked = true;

        this.Resolve<IRepository<Topic>>().Lock(topic.ID, locked.BitValue);

        var entry = await this.Service.AddAsync(this.Actors.Moderator, ModerationActionType.LockTopic, this.Actors.MemberId, topic);

        await this.Service.AppealAsync(this.Actors.Member, entry.ID, "please");

        (await this.Service.DecideAsync(this.Actors.Admin, entry.ID, false, "  ")).Error.Tag.Should().Be("ANSWER_MISSING");
        (await this.Service.DecideAsync(this.Actors.Admin, entry.ID, false, "the topic was off-topic")).Succeeded.Should().BeTrue();

        var saved = await this.Resolve<IRepository<ModerationAction>>().GetByIdAsync(entry.ID);

        saved.AppealStatus.Should().Be((int)AppealStatus.Rejected);
        saved.Answer.Should().Be("the topic was off-topic");
        saved.DecidedBy.Should().Be(this.Actors.AdminId);
        this.Resolve<IRepository<Topic>>().GetById(topic.ID).TopicFlags.IsLocked.Should().BeTrue();
    }

    [Test]
    [Description("The log shows the actions in the readable forums, the warnings only to the member and the moderators; the own entries and the open appeals can be filtered")]
    public async Task GetLogAsync_Visibility_Test()
    {
        var (topic, message) = this.AddPost(this.Actors.ModeratorId);
        var reader = this.AddMember("Reader");

        var delete = await this.Service.AddAsync(this.Actors.Admin, ModerationActionType.DeletePost, this.Actors.ModeratorId, topic, message);
        var warn = await this.Service.AddAsync(this.Actors.Admin, ModerationActionType.Warn, this.Actors.MemberId, topic, message, "rude", "5");

        await this.Service.AppealAsync(this.Actors.Member, warn.ID, "please");

        (await this.Service.GetLogAsync(this.Actors.Admin, false, false, 0, 25)).Actions.Select(a => a.ID)
            .Should().BeEquivalentTo([delete.ID, warn.ID]);

        (await this.Service.GetLogAsync(reader, false, false, 0, 25)).Actions.Select(a => a.ID)
            .Should().Equal([delete.ID], "the warning of another member is personal");

        (await this.Service.GetLogAsync(this.Actors.Member, true, false, 0, 25)).Actions.Select(a => a.ID)
            .Should().Equal(warn.ID);

        var open = await this.Service.GetLogAsync(this.Actors.Moderator, false, true, 0, 25);

        open.Actions.Select(a => a.ID).Should().Equal(warn.ID);
        open.Users.Keys.Should().Contain([this.Actors.AdminId, this.Actors.MemberId]);
        open.Topics.Keys.Should().Contain(topic.ID);

        var paged = await this.Service.GetLogAsync(this.Actors.Admin, false, false, 1, 1);

        paged.Total.Should().Be(2);
        paged.Actions.Should().ContainSingle();
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context
    }

    private (Topic Topic, int Message) AddPost(int userId, int posts = 1)
    {
        var topicId = this.Database.AddTopic(this.Actors.ForumId, userId, "A Topic");
        var first = 0;

        for (var i = 0; i < posts; i++)
        {
            var id = this.Database.AddMessage(topicId, userId, $"post {i}", DateTime.UtcNow.AddMinutes(i - posts));

            if (i == 0)
            {
                first = id;
            }

            if (i > 0)
            {
                this.Resolve<IRepository<Message>>().UpdateOnly(() => new Message { Position = i }, m => m.ID == id);
            }
        }

        return (this.Resolve<IRepository<Topic>>().GetById(topicId), first);
    }

    private IForumActor AddModerator(string name)
    {
        var id = this.Database.AddUser(name);

        this.Database.AddForumAccess(id, this.Actors.ForumId, TestActors.ModeratorAccess);

        return this.Resolve<IForumActorFactory>().ForUser(id);
    }

    private IForumActor AddMember(string name)
    {
        var id = this.Database.AddUser(name);

        this.Database.AddForumAccess(id, this.Actors.ForumId);

        return this.Resolve<IForumActorFactory>().ForUser(id);
    }
}
