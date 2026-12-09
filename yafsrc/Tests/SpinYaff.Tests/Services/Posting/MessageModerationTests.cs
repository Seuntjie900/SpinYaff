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

using System.Globalization;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Deleting, restoring and moving messages (<see cref="IPostingService"/>) and the topic operations
/// (<see cref="ITopicService"/>).
/// </summary>
[TestFixture]
public class MessageModerationTests : ServiceTestBase
{
    private int topicId;

    private int firstId;

    private int replyId;

    private IPostingService Posting => this.Resolve<IPostingService>();

    private ITopicService Topics => this.Resolve<ITopicService>();

    [SetUp]
    public void SetUp()
    {
        this.topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Topic");
        this.firstId = this.Database.AddMessage(this.topicId, this.Actors.MemberId, "First");
        this.replyId = this.Database.AddMessage(this.topicId, this.Actors.MemberId, "Reply");

        // members can delete their own posts in this forum
        this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId, AccessFlags.Flags.DeleteAccess);
    }

    [Test]
    public async Task Own_Message_Can_Be_Deleted_And_Restored()
    {
        (await this.Posting.CanDeleteAsync(this.Actors.Member, this.replyId)).Should().BeTrue();

        var deleted = await this.Posting.DeleteMessageAsync(this.Actors.Member, this.replyId, "<b>why</b>", false, false);

        deleted.Succeeded.Should().BeTrue();
        deleted.Value.ID.Should().Be(this.topicId);

        var message = await this.Board.Current.GetRepository<Message>().GetByIdAsync(this.replyId);
        message.MessageFlags.IsDeleted.Should().BeTrue();
        message.DeleteReason.Should().Be("&lt;b&gt;why&lt;/b&gt;");

        (await this.Posting.CanRestoreAsync(this.Actors.Member, this.replyId)).Should().BeTrue();
        (await this.Posting.RestoreMessageAsync(this.Actors.Member, this.replyId)).Succeeded.Should().BeTrue();

        (await this.Board.Current.GetRepository<Message>().GetByIdAsync(this.replyId)).MessageFlags.IsDeleted.Should()
            .BeFalse();
    }

    [Test]
    public async Task Message_Of_Another_User_Only_Moderators_Delete()
    {
        var adminPost = this.Database.AddMessage(this.topicId, this.Actors.AdminId, "Admin");

        (await this.Posting.DeleteMessageAsync(this.Actors.Member, adminPost, null, false, false)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Posting.DeleteMessageAsync(this.Actors.Moderator, adminPost, null, false, false)).Succeeded.Should()
            .BeTrue();
    }

    [Test]
    public async Task Message_Deleted_By_A_Moderator_Only_Moderators_Restore()
    {
        await this.Posting.DeleteMessageAsync(this.Actors.Moderator, this.replyId, "spam", false, false);

        (await this.Posting.CanRestoreAsync(this.Actors.Member, this.replyId)).Should().BeFalse();
        (await this.Posting.RestoreMessageAsync(this.Actors.Member, this.replyId)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Posting.RestoreMessageAsync(this.Actors.Moderator, this.replyId)).Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Locked_Message_Cannot_Be_Deleted_By_The_Author()
    {
        this.Board.BoardSettings.LockPosts = 1;

        using (var db = this.Database.Open())
        {
            db.UpdateOnly(() => new Message { Posted = DateTime.UtcNow.AddDays(-2) }, m => m.ID == this.replyId);
        }

        (await this.Posting.CanDeleteAsync(this.Actors.Member, this.replyId)).Should().BeFalse();
        (await this.Posting.CanDeleteAsync(this.Actors.Moderator, this.replyId)).Should().BeTrue();
    }

    [Test]
    public async Task Erase_Only_For_Admins()
    {
        await this.Posting.DeleteMessageAsync(this.Actors.Member, this.replyId, null, false, true);

        // the member's erase option is ignored: the post is only marked deleted
        (await this.Board.Current.GetRepository<Message>().GetByIdAsync(this.replyId)).Should().NotBeNull();
    }

    [Test]
    public async Task Unknown_Message_Is_Not_Found()
    {
        (await this.Posting.DeleteMessageAsync(this.Actors.Moderator, 99999, null, false, false)).Failure.Should()
            .Be(ServiceFailure.NotFound);
        (await this.Posting.CanDeleteAsync(this.Actors.Moderator, 99999)).Should().BeFalse();
    }

    [Test]
    public async Task RestoreHistory_Restores_The_Old_Text()
    {
        var edited = new DateTime(2024, 5, 1, 10, 11, 12, 345, DateTimeKind.Utc);

        using (var db = this.Database.Open())
        {
            db.Insert(
                new MessageHistory
                {
                    MessageID = this.replyId,
                    Message = "Old text",
                    IP = "127.0.0.1",
                    Edited = edited,
                    EditedBy = this.Actors.MemberId,
                    EditReason = "old reason"
                });
        }

        var stamp = edited.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);

        (await this.Posting.RestoreHistoryAsync(this.Actors.Member, this.replyId, stamp)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Posting.RestoreHistoryAsync(this.Actors.Moderator, this.replyId, string.Empty)).Failure.Should()
            .Be(ServiceFailure.NotFound);
        (await this.Posting.RestoreHistoryAsync(this.Actors.Moderator, this.replyId, "2000-01-01 00:00:00.000"))
            .Failure.Should().Be(ServiceFailure.NotFound);

        (await this.Posting.RestoreHistoryAsync(this.Actors.Moderator, this.replyId, stamp)).Succeeded.Should().BeTrue();

        (await this.Board.Current.GetRepository<Message>().GetByIdAsync(this.replyId)).MessageText.Should()
            .Be("Old text");
    }

    [Test]
    public async Task Move_Message_To_Another_Topic()
    {
        var target = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Target");
        this.Database.AddMessage(target, this.Actors.MemberId, "Target post");

        (await this.Posting.MoveMessageAsync(this.Actors.Member, this.replyId, target)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Posting.MoveMessageAsync(this.Actors.Moderator, this.replyId, this.topicId)).Error.Should()
            .BeEquivalentTo(new { Page = "MOVEMESSAGE", Tag = "NO_TOPIC" });

        var result = await this.Posting.MoveMessageAsync(this.Actors.Moderator, this.replyId, target);

        result.Value.ID.Should().Be(target);
        (await this.Board.Current.GetRepository<Message>().GetByIdAsync(this.replyId)).TopicID.Should().Be(target);
    }

    [Test]
    public async Task Move_Message_Only_Into_A_Moderated_Forum()
    {
        var otherForum = this.Database.AddForum("Other");
        var target = this.Database.AddTopic(otherForum, this.Actors.MemberId, "Elsewhere");

        (await this.Posting.MoveMessageAsync(this.Actors.Moderator, this.replyId, target)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
    }

    [Test]
    public async Task Split_Message_To_A_New_Topic()
    {
        (await this.Posting.SplitToNewTopicAsync(this.Actors.Moderator, this.replyId, this.Actors.ForumId, string.Empty))
            .Error.Should().BeEquivalentTo(new { Page = "MOVEMESSAGE", Tag = "EMPTY_TOPIC" });

        var result = await this.Posting.SplitToNewTopicAsync(
                         this.Actors.Moderator,
                         this.replyId,
                         this.Actors.ForumId,
                         "Split topic");

        result.Succeeded.Should().BeTrue();
        (await this.Board.Current.GetRepository<Topic>().GetByIdAsync(result.Value)).TopicName.Should()
            .Be("Split topic");
        (await this.Board.Current.GetRepository<Message>().GetByIdAsync(this.replyId)).TopicID.Should()
            .Be(result.Value);
    }

    [Test]
    public async Task Lock_And_Unlock_A_Topic()
    {
        (await this.Topics.SetLockedAsync(this.Actors.Member, this.topicId, true)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);

        (await this.Topics.SetLockedAsync(this.Actors.Moderator, this.topicId, true)).Value.Should().BeTrue();
        (await this.Topics.SetLockedAsync(this.Actors.Moderator, this.topicId, true)).Value.Should().BeFalse();
        (await this.Board.Current.GetRepository<Topic>().GetByIdAsync(this.topicId)).TopicFlags.IsLocked.Should()
            .BeTrue();

        // board admins too (the moderation page of a forum is open for them)
        (await this.Topics.SetLockedAsync(this.Actors.HostAdmin, this.topicId, false)).Value.Should().BeTrue();
    }

    [Test]
    public async Task Delete_A_Topic()
    {
        (await this.Topics.DeleteTopicAsync(this.Actors.Member, this.topicId, false)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);

        (await this.Topics.DeleteTopicAsync(this.Actors.Moderator, this.topicId, false)).Succeeded.Should().BeTrue();
        (await this.Board.Current.GetRepository<Topic>().GetByIdAsync(this.topicId)).TopicFlags.IsDeleted.Should()
            .BeTrue();

        (await this.Topics.DeleteTopicAsync(this.Actors.Moderator, this.topicId, true)).Succeeded.Should().BeTrue();
        (await this.Board.Current.GetRepository<Topic>().GetByIdAsync(this.topicId)).Should().BeNull();
    }

    [Test]
    public async Task Move_A_Topic()
    {
        var target = this.Database.AddForum("Target");

        (await this.Topics.MoveTopicAsync(this.Actors.Moderator, this.topicId, this.Actors.ForumId, false, 0)).Error
            .Should().BeEquivalentTo(new { Page = "MODERATE", Tag = "MOVE_TO_DIFFERENT" });
        this.Database.AddForumAccess(this.Actors.ModeratorId, target, TestActors.ModeratorAccess);

        (await this.Topics.MoveTopicAsync(this.Actors.Moderator, this.topicId, target, false, 0)).Succeeded.Should()
            .BeTrue();
        (await this.Board.Current.GetRepository<Topic>().GetByIdAsync(this.topicId)).ForumID.Should().Be(target);
    }

    [Test]
    public async Task Move_A_Topic_Only_Into_A_Moderated_Forum()
    {
        var target = this.Database.AddForum("Target");

        (await this.Topics.MoveTopicAsync(this.Actors.Moderator, this.topicId, target, false, 0)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
    }

    [Test]
    public async Task Watch_A_Topic()
    {
        (await this.Topics.SetWatchAsync(this.Actors.Guest, this.topicId, true)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Topics.IsWatchingAsync(this.Actors.Guest, this.topicId)).Should().BeFalse();

        await this.Topics.SetWatchAsync(this.Actors.Member, this.topicId, true);
        await this.Topics.SetWatchAsync(this.Actors.Member, this.topicId, true);

        (await this.Board.Current.GetRepository<WatchTopic>().CountAsync(w => w.TopicID == this.topicId)).Should().Be(1);
        (await this.Topics.IsWatchingAsync(this.Actors.Member, this.topicId)).Should().BeTrue();

        await this.Topics.SetWatchAsync(this.Actors.Member, this.topicId, false);

        (await this.Topics.IsWatchingAsync(this.Actors.Member, this.topicId)).Should().BeFalse();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the posting and topic services are registered by the test board context
    }
}
