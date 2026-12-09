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

using Autofac;


using SpinYaff.Core.Services.Social;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// <see cref="IUserNotificationService"/>.
/// </summary>
[TestFixture]
public class UserNotificationServiceTests : ServiceTestBase
{
    private IUserNotificationService Notifications => this.Resolve<IUserNotificationService>();

    [Test]
    public void Notifications_Of_Readable_Topics_And_Mark_As_Read()
    {
        var hidden = this.Database.AddForum("Hidden");
        var visibleTopic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId, "Visible");
        var hiddenTopic = this.Database.AddTopic(hidden, this.Actors.ModeratorId, "Hidden");
        var message = this.Database.AddMessage(visibleTopic, this.Actors.ModeratorId, "Hi @Member");

        using (var db = this.Database.Open())
        {
            db.Insert(this.Notification(visibleTopic, message));
            db.Insert(this.Notification(hiddenTopic, null));
        }

        this.Notifications.GetNotifications(this.Actors.Member).Select(n => n.Item3.TopicName).Should().Equal("Visible");

        this.Notifications.MarkRead(this.Actors.Member, message);

        using (var db = this.Database.Open())
        {
            db.Single<Activity>(a => a.TopicID == visibleTopic).Notification.Should().BeFalse();
        }

        this.Notifications.MarkAllRead(this.Actors.Member);

        using (var db = this.Database.Open())
        {
            db.Select<Activity>().Should().OnlyContain(a => !a.Notification);
        }

        this.Board.Events.OfType<UpdateUserEvent>().Should().Contain(e => e.UserId == this.Actors.MemberId);
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<UserNotificationService>().As<IUserNotificationService>().InstancePerLifetimeScope();
    }

    private Activity Notification(int topicId, int? messageId)
    {
        return new Activity
               {
                   UserID = this.Actors.MemberId,
                   FromUserID = this.Actors.ModeratorId,
                   TopicID = topicId,
                   MessageID = messageId,
                   Created = DateTime.UtcNow,
                   Flags = 2,
                   Notification = true
               };
    }
}
