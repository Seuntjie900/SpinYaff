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


namespace SpinYaff.Tests.EfParity;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.EfParity.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models;

/// <summary>
/// 50-07 group E: the stores of the data next to the posts give the same results, rows and events with EF as with
/// OrmLite.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ContentStoreParityTests
{
    private ParityForum parity;

    private int adminId;

    private int friendId;

    private int otherId;

    private int forumId;

    private int topicId;

    private int messageId;

    private int pollId;

    private int attachmentId;

    private static int BoardId => 1;

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.parity = await ParityForum.CreateAsync(
            "yaf_content",
            locator =>
            {
                var admin = ParitySeed.Admin(locator);
                this.adminId = admin.ID;
                this.friendId = ParitySeed.AddUser(locator, "friend");
                this.otherId = ParitySeed.AddUser(locator, "other");

                this.forumId = locator.GetRepository<Forum>().GetAll().OrderBy(f => f.ID).First().ID;

                var now = DateTime.UtcNow.AddHours(-1);
                var old = DateTime.UtcNow.AddDays(-40);

                this.topicId = locator.GetRepository<Topic>().Insert(
                    new Topic { ForumID = this.forumId, UserID = this.adminId, Posted = now, TopicName = "Topic", Flags = 0 });

                var messages = locator.GetRepository<Message>();
                this.attachmentId = locator.GetRepository<Attachment>().Insert(
                    new Attachment { UserID = this.adminId, FileName = "a.txt", Bytes = 3, ContentType = "text/plain", MessageID = 0 });
                this.messageId = messages.Insert(
                    new Message
                    {
                        TopicID = this.topicId, UserID = this.adminId, Posted = now, IP = "127.0.0.1", Flags = 128, Position = 0,
                        MessageText = $"see [ATTACH]{this.attachmentId}[/attach]", UserName = null, Edited = now.AddMinutes(5)
                    });
                messages.Insert(
                    new Message
                    {
                        TopicID = this.topicId, UserID = this.friendId, Posted = now.AddMinutes(1), IP = "127.0.0.2", Flags = 0, Position = 1,
                        MessageText = "no attachment", UserName = "Guest name"
                    });
                locator.GetRepository<Attachment>().UpdateOnly(() => new Attachment { MessageID = this.messageId }, a => a.ID == this.attachmentId);
                locator.GetRepository<Attachment>().Insert(
                    new Attachment { UserID = this.friendId, FileName = "b.txt", Bytes = 4, ContentType = "text/plain", MessageID = 0 });

                locator.GetRepository<MessageHistory>().Insert(
                    new MessageHistory { MessageID = this.messageId, Message = "first", IP = "127.0.0.1", Edited = now, EditedBy = this.adminId, Flags = 0, EditReason = "typo" },
                    false);
                locator.GetRepository<MessageHistory>().Insert(
                    new MessageHistory { MessageID = this.messageId, Message = "older", IP = "127.0.0.1", Edited = now.AddMinutes(-1), EditedBy = -1, Flags = 0 },
                    false);
                locator.GetRepository<MessageHistory>().Insert(
                    new MessageHistory { MessageID = this.messageId, Message = "ancient", IP = "127.0.0.1", Edited = old, EditedBy = this.adminId, Flags = 0 },
                    false);

                locator.GetRepository<MessageReported>().Insert(new MessageReported { ID = this.messageId, Message = "reported text", Resolved = false }, false);
                locator.GetRepository<MessageReportedAudit>().Insert(
                    new MessageReportedAudit { MessageID = this.messageId, UserID = this.friendId, Reported = now, ReportedNumber = 1, ReportText = "spam" });
                locator.GetRepository<MessageReportedAudit>().Insert(
                    new MessageReportedAudit { MessageID = this.messageId, UserID = this.otherId, Reported = now, ReportedNumber = 1, ReportText = "spam too" });

                this.pollId = locator.GetRepository<Poll>().Insert(new Poll { UserID = this.adminId, Question = "Why?" });
                var choice = locator.GetRepository<Choice>().Insert(new Choice { PollID = this.pollId, ChoiceName = "Because", Votes = 1 });
                locator.GetRepository<Choice>().Insert(new Choice { PollID = this.pollId, ChoiceName = "Why not", Votes = 0 });
                locator.GetRepository<PollVote>().Insert(new PollVote { PollID = this.pollId, UserID = this.friendId, ChoiceID = choice });

                var tags = locator.GetRepository<Tag>();
                var red = tags.Insert(new Tag { BoardID = BoardId, TagName = "red" });
                var blue = tags.Insert(new Tag { BoardID = BoardId, TagName = "blue" });
                locator.GetRepository<TopicTag>().Insert(new TopicTag { TopicID = this.topicId, TagID = red }, false);
                locator.GetRepository<TopicTag>().Insert(new TopicTag { TopicID = this.topicId, TagID = blue }, false);

                var pms = locator.GetRepository<PrivateMessage>();
                pms.Insert(new PrivateMessage { FromUserId = this.adminId, ToUserId = this.friendId, Created = now, Flags = 0, Body = "1" });
                pms.Insert(new PrivateMessage { FromUserId = this.friendId, ToUserId = this.adminId, Created = now.AddMinutes(1), Flags = 0, Body = "2" });
                pms.Insert(new PrivateMessage { FromUserId = this.otherId, ToUserId = this.adminId, Created = old, Flags = 0, Body = "3" });
                pms.Insert(new PrivateMessage { FromUserId = this.adminId, ToUserId = this.otherId, Created = now, Flags = 6, Body = "4" });

                return Task.CompletedTask;
            });
    }

    [OneTimeTearDown]
    public async Task DisposeAsync()
    {
        if (this.parity != null)
        {
            await this.parity.DisposeAsync();
        }
    }

    [Test]
    public async Task Attachments()
    {
        (await this.parity.RunAsync(
             l =>
             {
                 var repository = l.GetRepository<Attachment>();
                 var list = repository.GetByBoardPaged(out var count, BoardId);
                 var page = repository.GetByBoardPaged(out _, BoardId, 1, 1);
                 return (list, count, page);
             })).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Attachment>().GetMessageAttachments())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Attachment>().GetUsages([this.attachmentId, this.attachmentId + 1, 999]))).ShouldBeTheSame().Ef.Result[this.attachmentId].Should().ContainSingle();
        (await this.parity.RunAsync(l => l.GetRepository<Attachment>().GetUsages([]))).ShouldBeTheSame();
    }

    [Test]
    public async Task Polls()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Poll>().GetPollAndChoices(this.pollId).OrderBy(p => p.Item2.ID).ToList())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<PollVote>().Voters(this.pollId))).ShouldBeTheSame();
    }

    [Test]
    public async Task MessageHistory()
    {
        (await this.parity.RunAsync(l => l.GetRepository<MessageHistory>().List(this.messageId, 30), "MessageHistory")).ShouldBeTheSame().Ef.Result.Should().HaveCount(3);
    }

    [Test]
    public async Task ReportedMessages()
    {
        (await this.parity.RunAsync(l => l.GetRepository<MessageReported>().ListReportedAsync(this.forumId))).ShouldBeTheSame().Ef.Result.Should().ContainSingle().Which.NumberOfReports.Should().Be(2);
        (await this.parity.RunAsync(l => l.GetRepository<MessageReported>().ListReportedAsync(-1))).ShouldBeTheSame();
    }

    [Test]
    public async Task TopicTags()
    {
        (await this.parity.RunAsync(l => l.GetRepository<TopicTag>().List(this.topicId).OrderBy(t => t.Item2.ID).ToList())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<TopicTag>().ListAll())).ShouldBeTheSame();
    }

    [Test]
    public async Task Categories()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Category>().GetHighestSortOrder())).ShouldBeTheSame();
    }

    [Test]
    public async Task PrivateMessages()
    {
        (await this.parity.RunAsync(l => l.GetRepository<PrivateMessage>().GetUserListAsync(this.adminId))).ShouldBeTheSame().Ef.Result.Should().HaveCount(2);
        (await this.parity.RunAsync(l => l.GetRepository<PrivateMessage>().GetLatestConversationUserAsync(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<PrivateMessage>().CountBoardMessages(BoardId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<PrivateMessage>().GetConversationAsync(this.adminId, this.friendId), "PrivateMessage"))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<PrivateMessage>().DeleteConversationAsync(this.adminId, this.otherId);
                 await l.GetRepository<PrivateMessage>().DeleteConversationAsync(this.friendId, this.adminId);
                 return true;
             },
             "PrivateMessage")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<PrivateMessage>().PruneAllAsync(BoardId, 30), "PrivateMessage")).ShouldBeTheSame();
    }
}
