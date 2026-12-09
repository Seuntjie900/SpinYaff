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

using NSubstitute;


using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The service methods of the social controllers: polls (remove and vote), reactions, reputation and the user of
/// the friend requests.
/// </summary>
[TestFixture]
public class SocialControllerServiceTests : ServiceTestBase
{
    [Test]
    public void Remove_A_Poll()
    {
        var polls = this.Resolve<IPollService>();
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.AdminId);
        var (pollId, _) = this.AddPoll(topic, this.Actors.AdminId);

        polls.RemovePoll(this.Actors.Member, 9999).Failure.Should().Be(ServiceFailure.NotFound);

        // not the owner, no moderator
        polls.RemovePoll(this.Actors.Member, pollId).Failure.Should().Be(ServiceFailure.AccessDenied);

        var removed = polls.RemovePoll(this.Actors.Admin, pollId);

        removed.Value.ID.Should().Be(topic);

        using var db = this.Database.Open();

        db.Exists<Poll>(p => p.ID == pollId).Should().BeFalse();
    }

    [Test]
    public async Task Vote_Once()
    {
        var polls = this.Resolve<IPollService>();
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.AdminId);
        var (pollId, choice) = this.AddPoll(topic, this.Actors.AdminId);

        this.Board.GrantAccess(this.Actors.MemberId, this.Actors.ForumId);

        (await polls.VoteAsync(this.Actors.Member, choice, topic, pollId, 9999)).Failure
            .Should().Be(ServiceFailure.NotFound);

        var voted = await polls.VoteAsync(this.Actors.Member, choice, topic, pollId, this.Actors.ForumId);

        voted.Value.Should().BeEquivalentTo(new { WarningTag = (string)null });
        voted.Value.Topic.ID.Should().Be(topic);

        (await polls.VoteAsync(this.Actors.Member, choice, topic, pollId, this.Actors.ForumId)).Value.WarningTag
            .Should().Be("WARN_ALREADY_VOTED");
    }

    [Test]
    public async Task React_To_A_Message()
    {
        var reactions = this.Resolve<IReactions>();
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.AdminId);
        var message = this.Database.AddMessage(topic, this.Actors.AdminId);

        this.Board.GrantAccess(this.Actors.MemberId, this.Actors.ForumId);
        this.Board.GrantAccess(this.Actors.AdminId, this.Actors.ForumId);

        // not the own message
        (await reactions.ReactAsync(this.Actors.Admin, message, ReactionType.Love)).Should().BeFalse();

        (await reactions.ReactAsync(this.Actors.Member, message, ReactionType.Love)).Should().BeTrue();

        using (var db = this.Database.Open())
        {
            db.Count<Thanks>(t => t.MessageID == message).Should().Be(1);
        }

        // the same reaction again removes it
        (await reactions.ReactAsync(this.Actors.Member, message, ReactionType.Love)).Should().BeTrue();

        using var db2 = this.Database.Open();

        db2.Count<Thanks>(t => t.MessageID == message).Should().Be(0);
    }

    [Test]
    public async Task Vote_For_The_Reputation()
    {
        var reputation = this.Resolve<IReputation>();
        var source = new PagedMessage { UserID = this.Actors.AdminId, IsGuest = false };

        this.Board.BoardSettings.EnableUserReputation = false;
        (await reputation.CanVoteAsync(this.Actors.Member, source, false)).Should().BeFalse();

        this.Board.BoardSettings.EnableUserReputation = true;
        (await reputation.CanVoteAsync(this.Actors.Member, source, false)).Should().BeTrue();

        // not for the own messages
        (await reputation.CanVoteAsync(this.Actors.Admin, source, false)).Should().BeFalse();

        int before;

        using (var db0 = this.Database.Open())
        {
            before = db0.SingleById<User>(this.Actors.AdminId).Points;
        }

        await reputation.VoteUpAsync(this.Actors.Member, this.Actors.AdminId);

        using var db = this.Database.Open();

        db.SingleById<User>(this.Actors.AdminId).Points.Should().Be(before + 1);
    }

    [Test]
    public void Get_A_User()
    {
        var members = this.Resolve<IMemberQueryService>();

        members.GetUser(this.Actors.MemberId).ID.Should().Be(this.Actors.MemberId);
        members.GetUser(9999).Should().BeNull();
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<Reactions>().As<IReactions>().InstancePerLifetimeScope();
        builder.RegisterType<Reputation>().As<IReputation>().InstancePerLifetimeScope();
        builder.RegisterType<ActivityStream>().As<IActivityStream>().InstancePerLifetimeScope();
        builder.RegisterInstance(Substitute.For<IAchievementService>()).As<IAchievementService>();
    }

    private (int PollId, int ChoiceId) AddPoll(int topicId, int userId)
    {
        using var db = this.Database.Open();

        var pollId = (int)db.Insert(
            new Poll { Question = "Which one?", UserID = userId, Flags = new PollFlags().BitValue },
            true);

        var choiceId = (int)db.Insert(new Choice { PollID = pollId, ChoiceName = "A" }, true);

        db.UpdateOnly(() => new Topic { PollID = pollId }, t => t.ID == topicId);

        return (pollId, choiceId);
    }
}
