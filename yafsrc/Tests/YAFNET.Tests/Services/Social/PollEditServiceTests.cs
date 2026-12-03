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

namespace YAF.Tests.Services.Social;

using System.Collections.Generic;
using System.Threading.Tasks;

using Autofac;

using ServiceStack.OrmLite;

using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.InputModels;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// <see cref="IPollService"/> (the PollEdit page).
/// </summary>
[TestFixture]
public class PollEditServiceTests : ServiceTestBase
{
    private IPollService Polls => this.Resolve<IPollService>();

    [SetUp]
    public void SetUp()
    {
        this.Board.BoardSettings.AllowedPollChoiceNumber = 4;
        this.Board.BoardSettings.AllowUsersImagedPoll = false;
    }

    [Test]
    public async Task A_Member_Creates_The_Poll_Of_The_Own_Topic()
    {
        var topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);

        var form = await this.Polls.GetPollEditAsync(this.Actors.Member, topicId, null);

        form.Succeeded.Should().BeTrue();
        form.Value.Choices.Should().HaveCount(4);
        form.Value.Question.Should().BeEmpty();

        var input = new PollEditInputModel
                        {
                            Question = "<b>Coffee</b> or tea?",
                            QuestionObjectPath = "https://example.com/cup.png",
                            Choices = Choices("Coffee", "", "Tea", "Water", "Juice")
                        };

        (await this.Polls.SavePollAsync(this.Actors.Member, topicId, input)).Succeeded.Should().BeTrue();

        var pollId = this.Topic(topicId).PollID;
        pollId.Should().NotBeNull();

        using (var db = this.Database.Open())
        {
            var poll = db.SingleById<Poll>(pollId.Value);

            // without html, the image only with the setting
            poll.Question.Should().Be("Coffee or tea?");
            poll.ObjectPath.Should().BeNull();
            poll.UserID.Should().Be(this.Actors.MemberId);

            // only as many choices as allowed
            db.Select<Choice>(c => c.PollID == pollId.Value).Select(c => c.ChoiceName).Should()
                .BeEquivalentTo("Coffee", "Tea", "Water");
        }

        // the topic has a poll now
        (await this.Polls.GetPollEditAsync(this.Actors.Member, topicId, null)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);

        var edit = await this.Polls.GetPollEditAsync(this.Actors.Member, topicId, pollId);

        edit.Value.Question.Should().Be("Coffee or tea?");

        // as before: one choice less than allowed gets no empty field (the old count of the page)
        edit.Value.Choices.Should().HaveCount(3);
    }

    [Test]
    public async Task Only_The_Owner_Or_A_Moderator_Changes_A_Poll()
    {
        var topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);

        // a new poll only for an own topic
        (await this.Polls.GetPollEditAsync(this.Actors.Member, topicId, null)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Polls.SavePollAsync(this.Actors.Member, topicId, Input("Q", "A", "B"))).Failure.Should()
            .Be(ServiceFailure.AccessDenied);

        // a guest has no poll right
        (await this.Polls.GetPollEditAsync(this.Actors.Guest, topicId, null)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);

        (await this.Polls.SavePollAsync(this.Actors.Moderator, topicId, Input("Q", "A", "B"))).Succeeded.Should().BeTrue();

        var pollId = this.Topic(topicId).PollID.Value;

        // the poll of another user is not found
        (await this.Polls.GetPollEditAsync(this.Actors.Member, topicId, pollId)).Failure.Should()
            .Be(ServiceFailure.NotFound);
        (await this.Polls.SavePollAsync(this.Actors.Member, topicId, Input("Mine", "A", "B"))).Failure.Should()
            .Be(ServiceFailure.NotFound);

        // another poll than the one of the topic
        var otherTopicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);
        (await this.Polls.GetPollEditAsync(this.Actors.Moderator, otherTopicId, pollId)).Failure.Should()
            .Be(ServiceFailure.NotFound);

        // the admin changes the poll: renames, removes and adds choices
        var choices = this.ChoicesOf(pollId);

        var input = new PollEditInputModel
                        {
                            Question = "Changed",
                            Choices =
                            [
                                new Choice { ID = choices[0].ID, ChoiceName = "A2" },
                                new Choice { ID = choices[1].ID, ChoiceName = "" },
                                new Choice { ID = 0, ChoiceName = "C" },
                                new Choice { ID = 0, ChoiceName = "D" }
                            ]
                        };

        (await this.Polls.SavePollAsync(this.Actors.Admin, topicId, input)).Succeeded.Should().BeTrue();

        this.ChoicesOf(pollId).Select(c => c.ChoiceName).Should().BeEquivalentTo("A2", "C", "D");
    }

    [Test]
    public async Task A_Question_And_Two_Choices_Are_Needed()
    {
        var topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);

        var noQuestion = await this.Polls.SavePollAsync(this.Actors.Member, topicId, Input(" ", "A", "B"));
        noQuestion.Error.Tag.Should().Be("NEED_QUESTION");

        var oneChoice = await this.Polls.SavePollAsync(this.Actors.Member, topicId, Input("Q", "A", ""));
        oneChoice.Error.Tag.Should().Be("NEED_CHOICES");

        this.Topic(topicId).PollID.Should().BeNull();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<PollService>().AsSelf().As<IPollService>().InstancePerLifetimeScope();
    }

    private static List<Choice> Choices(params string[] names)
    {
        return [.. names.Select(n => new Choice { ID = 0, ChoiceName = n })];
    }

    private static PollEditInputModel Input(string question, params string[] choices)
    {
        return new PollEditInputModel { Question = question, Choices = Choices(choices) };
    }

    private Topic Topic(int topicId)
    {
        using var db = this.Database.Open();

        return db.SingleById<Topic>(topicId);
    }

    private List<Choice> ChoicesOf(int pollId)
    {
        using var db = this.Database.Open();

        return db.Select(db.From<Choice>().Where(c => c.PollID == pollId).OrderBy(c => c.ID));
    }
}
