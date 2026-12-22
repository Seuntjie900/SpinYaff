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

namespace SpinYaff.Tests.Services;

using System.Threading.Tasks;

using NSubstitute;

using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The experts of the forums (<see cref="IForumExpertsService"/>, upstream YAF.NET d5bdb7e518): accepted answers and
/// reactions of other members in the last year make the score, the best members above the minimum score are the
/// experts, a profile lists only readable forums.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ForumExpertsTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private int asker;

    private int helper;

    private int other;

    private int forum;

    private int otherForum;

    private IForumExpertsService Experts => this.board.Resolve<IForumExpertsService>();

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.db = this.board.Database;

        this.asker = this.db.AddUser("Asker");
        this.helper = this.db.AddUser("Helper");
        this.other = this.db.AddUser("Other");

        var category = this.db.AddCategory();

        this.forum = this.db.AddForum("Questions", category);
        this.otherForum = this.db.AddForum("Chat", category);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("Accepted answers of other members than the starter and the reactions of other members count, the own answer and the own reaction do not, old ones do not")]
    public void Compute_Test()
    {
        // two accepted answers of the helper, one accepted answer of the starter (doesn't count)
        this.Answered(this.forum, this.asker, this.helper);
        this.Answered(this.forum, this.asker, this.helper);
        this.Answered(this.forum, this.asker, this.asker);

        // an accepted answer older than a year (doesn't count)
        this.Answered(this.forum, this.asker, this.helper, DateTime.UtcNow.AddDays(-400));

        // reactions: two of other members, an own reaction (doesn't count), an old one (doesn't count)
        var reply = this.Reply(this.forum, this.asker, this.helper);

        this.React(reply, this.asker, this.helper);
        this.React(reply, this.other, this.helper);
        this.React(reply, this.helper, this.helper);
        this.React(reply, this.other, this.helper, DateTime.UtcNow.AddDays(-400));

        // a reaction in the other forum
        this.React(this.Reply(this.otherForum, this.asker, this.helper), this.asker, this.helper);

        var result = this.Experts.Compute(DateTime.UtcNow);

        var expertise = result.Single(e => e.UserID == this.helper && e.ForumID == this.forum);

        expertise.Answers.Should().Be(2);
        expertise.Reactions.Should().Be(2);
        expertise.Score.Should().Be(2 * ForumExpertise.AnswerWeight + 2);

        result.Single(e => e.UserID == this.helper && e.ForumID == this.otherForum).Score.Should().Be(1);
        result.Should().NotContain(e => e.UserID == this.asker);
        result.Should().NotContain(e => e.UserID == this.other);
    }

    [Test]
    [Description("The posts of a deleted topic and of deleted members don't count")]
    public void Compute_Skips_Deleted_Test()
    {
        this.Answered(this.forum, this.asker, this.other);
        this.Answered(this.forum, this.asker, this.other);

        using (var connection = this.db.Open())
        {
            connection.UpdateOnly(() => new User { Flags = 32 }, u => u.ID == this.other);
        }

        this.Experts.Compute(DateTime.UtcNow).Should().BeEmpty();
    }

    [Test]
    [Description("The experts of a forum need the minimum score, the best is first")]
    public void GetExperts_Test()
    {
        this.Answered(this.forum, this.asker, this.helper);
        this.Answered(this.forum, this.asker, this.helper);
        this.Answered(this.forum, this.asker, this.other);

        // the other member has one answer (score 5): below the minimum
        this.Experts.GetExperts(this.forum).Select(e => e.UserID).Should().Equal(this.helper);
        this.Experts.GetExpert(this.forum, this.helper).Should().NotBeNull();
        this.Experts.GetExpert(this.forum, this.other).Should().BeNull();
        this.Experts.GetExperts(this.otherForum).Should().BeEmpty();
        this.Experts.GetExpertMembers(this.forum).Should().ContainSingle().Which.User.Name.Should().Be("Helper");
    }

    [Test]
    [Description("The experts are cached until an answer is accepted or removed (Reset)")]
    public void Reset_Test()
    {
        this.Answered(this.forum, this.asker, this.helper);

        this.Experts.GetExperts(this.forum).Should().BeEmpty();

        this.Answered(this.forum, this.asker, this.helper);

        this.Experts.GetExperts(this.forum).Should().BeEmpty("the experts are cached");

        this.Experts.Reset();

        this.Experts.GetExperts(this.forum).Should().ContainSingle();
    }

    [Test]
    [Description("A profile lists only the forums the reader can read")]
    public async Task GetKnownFor_Test()
    {
        this.Answered(this.forum, this.asker, this.helper);
        this.Answered(this.forum, this.asker, this.helper);
        this.Answered(this.otherForum, this.asker, this.helper);
        this.Answered(this.otherForum, this.asker, this.helper);

        this.board.GrantAccess(this.other, this.forum);

        var reader = Substitute.For<IForumActor>();

        reader.BoardId.Returns(TestDatabase.BoardId);
        reader.UserId.Returns(this.other);

        var known = await this.Experts.GetKnownForAsync(reader, this.helper);

        known.Select(k => k.Forum.ID).Should().Equal(this.forum);
        known[0].IsExpert.Should().BeTrue();
        known[0].Expertise.Answers.Should().Be(2);
    }

    /// <summary>
    /// A topic of the starter with a reply of the helper.
    /// </summary>
    private int Reply(int forumId, int starter, int helperId, DateTime? posted = null)
    {
        var topic = this.db.AddTopic(forumId, starter);

        this.db.AddMessage(topic, starter, posted: posted);

        return this.db.AddMessage(topic, helperId, posted: posted);
    }

    /// <summary>
    /// A topic of the starter with a reply of the helper accepted as the answer (like the topic page does it: the
    /// answer of the topic and the answer flag of the post).
    /// </summary>
    private void Answered(int forumId, int starter, int helperId, DateTime? posted = null)
    {
        var reply = this.Reply(forumId, starter, helperId, posted);

        using var connection = this.db.Open();

        var message = connection.SingleById<Message>(reply);

        connection.UpdateOnly(() => new Topic { AnswerMessageId = reply }, t => t.ID == message.TopicID);
        connection.UpdateOnly(() => new Message { Flags = message.Flags | 1024 }, m => m.ID == reply);
    }

    /// <summary>
    /// A reaction to a post.
    /// </summary>
    private void React(int messageId, int from, int to, DateTime? date = null)
    {
        using var connection = this.db.Open();

        connection.Insert(
            new Thanks { MessageID = messageId, ThanksFromUserID = from, ThanksToUserID = to, ThanksDate = date ?? DateTime.UtcNow });
    }
}
