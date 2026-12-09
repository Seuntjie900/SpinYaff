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

namespace SpinYaff.Tests.Notifications;

using System.Linq;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The notifications of the forum through the notification pipeline (40-07): the same rows, mails and push
/// notifications as before, and the settings of the user.
/// </summary>
[TestFixture]
[NonParallelizable]
public class BuiltinNotificationTests : ServiceTestBase
{
    private IActivityStream Stream => this.Resolve<IActivityStream>();

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<ActivityStream>().As<IActivityStream>();
    }

    [Test]
    [Description("Mention, quote and thanks: an unread row with the flags of before and the type key, the badge event; the friends row is read, without an event")]
    public void Stream_Rows_Test()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);
        var message = this.Database.AddMessage(topic, this.Actors.ModeratorId);

        this.Stream.AddMentionToStream(this.Actors.MemberId, topic, message, this.Actors.ModeratorId);
        this.Stream.AddQuotingToStream(this.Actors.MemberId, topic, message, this.Actors.ModeratorId);
        this.Stream.AddThanksReceivedToStream(this.Actors.MemberId, topic, message, this.Actors.ModeratorId);
        this.Stream.AddBecomeFriendsToStream(this.Actors.MemberId, this.Actors.ModeratorId);

        using var db = this.Database.Open();

        var rows = db.Select<Activity>(a => a.UserID == this.Actors.MemberId).OrderBy(a => a.ID).ToList();

        rows.Select(a => (a.Flags, a.TypeKey, a.Notification, a.FromUserID, a.TopicID, a.MessageID)).Should().Equal(
            (512, NotificationTypeKeys.Mention, true, this.Actors.ModeratorId, topic, message),
            (4096, NotificationTypeKeys.Quote, true, this.Actors.ModeratorId, topic, message),
            (1024, NotificationTypeKeys.ThanksReceived, true, this.Actors.ModeratorId, topic, message),
            (32768, NotificationTypeKeys.BecameFriends, false, this.Actors.ModeratorId, (int?)null, (int?)null));

        this.Board.Events.OfType<ActivityNotificationEvent>().Should().HaveCount(3);
    }

    [Test]
    [Description("A user who switched the notification list off for mentions gets no row")]
    public async Task Mention_Switched_Off_Test()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);
        var message = this.Database.AddMessage(topic, this.Actors.ModeratorId);

        (await this.Resolve<ISubscriptionService>().SetPreferenceAsync(
             this.Actors.Member,
             NotificationTypeKeys.Mention,
             NotificationChannels.None)).Succeeded.Should().BeTrue();

        this.Stream.AddMentionToStream(this.Actors.MemberId, topic, message, this.Actors.ModeratorId);

        using var db = this.Database.Open();

        db.Count<Activity>(a => a.UserID == this.Actors.MemberId).Should().Be(0);
    }

    [Test]
    [Description("An unlocked achievement: an unread row with the achievement")]
    public void Achievement_Test()
    {
        using (var db = this.Database.Open())
        {
            this.Stream.AddAchievementToStream(db.SingleById<User>(this.Actors.MemberId), 7);
        }

        using var check = this.Database.Open();

        var row = check.Single<Activity>(a => a.UserID == this.Actors.MemberId);

        (row.Flags, row.TypeKey, row.Notification, row.AchievementID).Should()
            .Be((65536, NotificationTypeKeys.AchievementUnlocked, true, (int?)7));
    }
}
