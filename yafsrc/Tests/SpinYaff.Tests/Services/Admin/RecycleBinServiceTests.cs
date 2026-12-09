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

namespace SpinYaff.Tests.Services.Admin;

using System;
using System.Linq;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Services.Admin;
using SpinYaff.Core.Services.Profiles;
using SpinYaff.Core.Services.Social;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// <see cref="IRecycleBinService"/> and the admin methods of <see cref="IAttachmentService"/> and
/// <see cref="IPrivateMessageService"/>.
/// </summary>
[TestFixture]
public class RecycleBinServiceTests : ServiceTestBase
{
    [Test]
    public async Task Restore_And_Erase_Deleted_Topics()
    {
        var bin = this.Resolve<IRecycleBinService>();

        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Deleted", t => t.Flags = 8);
        var message = this.Database.AddMessage(topic, this.Actors.MemberId, configure: m => m.Flags |= 8);

        bin.GetDeletedTopicsPaged(this.Actors.Admin, null, 0, 10).Should().Contain(t => t.TopicID == topic);

        (await bin.RestoreTopicAsync(this.Actors.Admin, 9999)).Should().BeFalse();
        (await bin.RestoreTopicAsync(this.Actors.Admin, topic)).Should().BeTrue();

        using (var db = this.Database.Open())
        {
            (db.SingleById<Topic>(topic).Flags & 8).Should().Be(0);
            (db.SingleById<Message>(message).Flags & 8).Should().Be(0);
        }

        (await bin.DeleteTopicAsync(this.Actors.Admin, topic)).Should().BeTrue();

        using (var db = this.Database.Open())
        {
            db.Exists<Topic>(t => t.ID == topic).Should().BeFalse();
        }
    }

    [Test]
    public async Task Topics_Of_Another_Board_Are_Not_Changed()
    {
        var bin = this.Resolve<IRecycleBinService>();

        int otherTopic;

        using (var db = this.Database.Open())
        {
            var category = (int)db.Insert(new Category { BoardID = 2, Name = "Other", SortOrder = 1, Flags = 1 }, true);
            var forum = this.Database.AddForum("Other forum", category);

            otherTopic = this.Database.AddTopic(forum, this.Actors.MemberId, "Other", t => t.Flags = 8);
        }

        var otherMessage = this.Database.AddMessage(otherTopic, this.Actors.MemberId, configure: m => m.Flags |= 8);

        (await bin.RestoreTopicAsync(this.Actors.Admin, otherTopic)).Should().BeFalse();
        (await bin.DeleteTopicAsync(this.Actors.Admin, otherTopic)).Should().BeFalse();
        (await bin.RestorePostAsync(this.Actors.Admin, otherMessage)).Should().BeFalse();
        (await bin.DeletePostAsync(this.Actors.Admin, otherMessage)).Should().BeFalse();

        await bin.DeleteEmptyTopicsAsync(this.Actors.Admin);
        await bin.DeleteAllTopicsAsync(this.Actors.Admin, null);

        using var db2 = this.Database.Open();

        db2.Exists<Topic>(t => t.ID == otherTopic).Should().BeTrue();
    }

    [Test]
    public async Task Attachments_And_Private_Messages_Of_The_Board()
    {
        var attachments = this.Resolve<IAttachmentService>();
        var messages = this.Resolve<IPrivateMessageService>();

        var otherUser = this.Database.AddUser("Other", u => u.BoardID = 2);

        int own, other;

        using (var db = this.Database.Open())
        {
            own = (int)db.Insert(
                new Attachment { UserID = this.Actors.MemberId, FileName = "a.txt", Bytes = 1, ContentType = "text/plain" },
                true);
            other = (int)db.Insert(
                new Attachment { UserID = otherUser, FileName = "b.txt", Bytes = 1, ContentType = "text/plain" },
                true);

            db.Insert(new PrivateMessage { FromUserId = this.Actors.MemberId, ToUserId = this.Actors.AdminId, Created = DateTime.UtcNow, Body = "Hi" });
            db.Insert(new PrivateMessage { FromUserId = otherUser, ToUserId = otherUser, Created = DateTime.UtcNow, Body = "Hi" });
        }

        var (list, count, _) = attachments.GetBoardAttachments(this.Actors.Admin, 0, 10);

        list.Select(x => x.Item2.ID).Should().Equal(own);
        count.Should().Be(1);

        (await attachments.DeleteAsync(this.Actors.Admin, other)).Should().BeFalse();

        messages.CountBoardMessages(this.Actors.Admin).Should().Be(1);
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<RecycleBinService>().As<IRecycleBinService>().InstancePerLifetimeScope();
        builder.RegisterType<AttachmentService>().As<IAttachmentService>().InstancePerLifetimeScope();
        builder.RegisterType<PrivateMessageService>().As<IPrivateMessageService>().InstancePerLifetimeScope();
    }
}
