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

namespace SpinYaff.Tests.Services.Profiles;

using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Services.Profiles;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// <see cref="ISubscriptionService"/>, <see cref="IAttachmentService"/> and <see cref="IMemberQueryService"/>.
/// </summary>
[TestFixture]
public class SubscriptionAndMemberServiceTests : ServiceTestBase
{
    private ISubscriptionService Subscriptions => this.Resolve<ISubscriptionService>();

    private IAttachmentService Attachments => this.Resolve<IAttachmentService>();

    private IMemberQueryService Members => this.Resolve<IMemberQueryService>();

    [Test]
    public async Task Watched_Forums_And_Topics_Are_Paged()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);

        using (var db = this.Database.Open())
        {
            db.Insert(new WatchForum { ForumID = this.Actors.ForumId, UserID = this.Actors.MemberId, Created = DateTime.UtcNow });
            db.Insert(new WatchTopic { TopicID = topic, UserID = this.Actors.MemberId, Created = DateTime.UtcNow });
            db.Insert(new WatchTopic { TopicID = topic, UserID = this.Actors.ModeratorId, Created = DateTime.UtcNow });
        }

        var (forums, forumCount) = await this.Subscriptions.GetWatchedForumsAsync(this.Actors.Member, 0, 10);
        var (topics, topicCount) = await this.Subscriptions.GetWatchedTopicsAsync(this.Actors.Member, 0, 10);

        forums.Select(f => f.ForumID).Should().Equal(this.Actors.ForumId);
        forumCount.Should().Be(1);
        topics.Should().ContainSingle();
        topicCount.Should().Be(1);
    }

    [Test]
    public async Task Only_Own_Watches_Are_Removed()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);

        int own, other;

        using (var db = this.Database.Open())
        {
            own = (int)db.Insert(new WatchTopic { TopicID = topic, UserID = this.Actors.MemberId, Created = DateTime.UtcNow }, true);
            other = (int)db.Insert(new WatchTopic { TopicID = topic, UserID = this.Actors.ModeratorId, Created = DateTime.UtcNow }, true);
        }

        (await this.Subscriptions.UnwatchTopicsAsync(this.Actors.Member, [own, other])).Value.Should().Be(1);

        using (var db = this.Database.Open())
        {
            db.Select<WatchTopic>().Select(w => w.ID).Should().Equal(other);
        }

        (await this.Subscriptions.UnwatchForumsAsync(this.Actors.Member, [12345])).Value.Should().Be(0);
    }

    [Test]
    public async Task Notification_Settings()
    {
        this.Board.BoardSettings.AllowDigestEmail = false;

        using (var db = this.Database.Open())
        {
            db.UpdateOnly(() => new User { DailyDigest = true }, u => u.ID == this.Actors.MemberId);
        }

        (await this.Subscriptions.UpdateNotificationSettingsAsync(
             this.Actors.Member,
             UserNotificationSetting.TopicsIPostToOrSubscribeTo,
             false)).Succeeded.Should().BeTrue();

        using (var db = this.Database.Open())
        {
            var user = db.SingleById<User>(this.Actors.MemberId);

            // the digest is turned off: the user keeps the value
            user.DailyDigest.Should().BeTrue();
            user.AutoWatchTopics.Should().BeTrue();
            user.NotificationType.Should().Be((int)UserNotificationSetting.TopicsIPostToOrSubscribeTo);
        }

        this.Board.Events.OfType<UpdateUserEvent>().Should().ContainSingle(e => e.UserId == this.Actors.MemberId);

        (await this.Subscriptions.UpdateNotificationSettingsAsync(this.Actors.Guest, UserNotificationSetting.NoNotification, false))
            .Failure.Should().Be(ServiceFailure.AccessDenied);
    }

    [Test]
    public async Task Only_Own_Attachments_Are_Listed_And_Deleted()
    {
        int own, other;

        using (var db = this.Database.Open())
        {
            own = (int)db.Insert(new Attachment { UserID = this.Actors.MemberId, FileName = "a.png", ContentType = "image/png", Bytes = 3 }, true);
            other = (int)db.Insert(new Attachment { UserID = this.Actors.ModeratorId, FileName = "b.png", ContentType = "image/png", Bytes = 3 }, true);
        }

        var (list, count, usages) = await this.Attachments.GetUserAttachmentsAsync(this.Actors.Member, 0, 10);

        list.Select(a => a.ID).Should().Equal(own);
        count.Should().Be(1);
        usages.Should().NotBeNull();

        (await this.Attachments.DeleteOwnAsync(this.Actors.Member, [own, other])).Value.Should().Be(1);

        using (var db = this.Database.Open())
        {
            db.Select<Attachment>().Select(a => a.ID).Should().Equal(other);
        }
    }

    [Test]
    public void Friends()
    {
        using (var db = this.Database.Open())
        {
            db.Insert(new Buddy { FromUserID = this.Actors.MemberId, ToUserID = this.Actors.ModeratorId, Approved = true, Requested = DateTime.UtcNow });
            db.Insert(new Buddy { FromUserID = this.Actors.MemberId, ToUserID = this.Actors.AdminId, Approved = false, Requested = DateTime.UtcNow });
        }

        this.Members.HasFriend(this.Actors.MemberId, this.Actors.ModeratorId).Should().BeTrue();

        // a request is not a friend
        this.Members.HasFriend(this.Actors.MemberId, this.Actors.AdminId).Should().BeFalse();
        this.Members.HasFriend(this.Actors.ModeratorId, this.Actors.MemberId).Should().BeFalse();
    }

    [Test]
    public async Task Readable_Forum_Of_The_Team_Page()
    {
        var hidden = this.Database.AddForum("Hidden");

        (await this.Members.GetReadableForumAsync(this.Actors.Member, this.Actors.ForumId))?.ID.Should().Be(this.Actors.ForumId);
        (await this.Members.GetReadableForumAsync(this.Actors.Member, hidden)).Should().BeNull();
        (await this.Members.GetReadableForumAsync(this.Actors.Member, 99999)).Should().BeNull();
    }

    [Test]
    public void Last_Posts_Only_From_Readable_Forums()
    {
        var hidden = this.Database.AddForum("Hidden");

        this.Database.AddMessage(this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId), this.Actors.ModeratorId, "Visible");
        this.Database.AddMessage(this.Database.AddTopic(hidden, this.Actors.ModeratorId), this.Actors.ModeratorId, "Hidden");

        this.Members.GetLastPosts(this.Actors.Member, this.Actors.ModeratorId, 10).Select(p => p.Item1.MessageText).Should()
            .Equal("Visible");
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<SubscriptionService>().As<ISubscriptionService>().InstancePerLifetimeScope();
        builder.RegisterType<AttachmentService>().As<IAttachmentService>().InstancePerLifetimeScope();
        builder.RegisterType<MemberQueryService>().As<IMemberQueryService>().InstancePerLifetimeScope();
    }
}
