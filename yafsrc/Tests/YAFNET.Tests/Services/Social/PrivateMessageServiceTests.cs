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

using System.Threading.Tasks;

using Autofac;

using ServiceStack.OrmLite;

using YAF.Core.Services.Social;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// <see cref="IPrivateMessageService"/>.
/// </summary>
[TestFixture]
public class PrivateMessageServiceTests : ServiceTestBase
{
    private IPrivateMessageService Messages => this.Resolve<IPrivateMessageService>();

    [Test]
    public async Task Conversations_With_Unread_Messages_Come_First()
    {
        // the member wrote to the moderator, then the admin wrote to the member (read), then the moderator
        // answered (unread)
        this.AddMessage(this.Actors.MemberId, this.Actors.ModeratorId, "Hello", 1);
        this.AddMessage(this.Actors.AdminId, this.Actors.MemberId, "Hi", 1);
        var unread = this.AddMessage(this.Actors.ModeratorId, this.Actors.MemberId, "Answer", 0);
        var latest = this.AddMessage(this.Actors.MemberId, this.Actors.AdminId, "Latest", 1);

        var conversations = await this.Messages.GetConversationsAsync(this.Actors.Member);

        conversations.Users.Select(u => u.ID).Should().Equal(this.Actors.ModeratorId, this.Actors.AdminId);
        conversations.UnreadCounts.Should().BeEquivalentTo(new Dictionary<int, int> { [this.Actors.ModeratorId] = 1 });
        conversations.LastMessages[this.Actors.ModeratorId].ID.Should().Be(unread);
        conversations.LastMessages[this.Actors.AdminId].ID.Should().Be(latest);

        (await this.Messages.GetLatestConversationUserAsync(this.Actors.Member))?.ID.Should().Be(this.Actors.ModeratorId);
    }

    [Test]
    public async Task Conversation_Partners()
    {
        (await this.Messages.GetConversationPartnerAsync(this.Actors.Member, this.Actors.ModeratorId))?.ID.Should()
            .Be(this.Actors.ModeratorId);

        (await this.Messages.GetConversationPartnerAsync(this.Actors.Member, this.Actors.MemberId)).Should().BeNull();
        (await this.Messages.GetConversationPartnerAsync(this.Actors.Member, this.Actors.GuestId)).Should().BeNull();
        (await this.Messages.GetConversationPartnerAsync(this.Actors.Member, 99999)).Should().BeNull();

        using (var db = this.Database.Open())
        {
            // the moderator blocks private messages
            db.UpdateOnly(() => new User { BlockFlags = 1 }, u => u.ID == this.Actors.ModeratorId);
        }

        (await this.Messages.GetConversationPartnerAsync(this.Actors.Member, this.Actors.ModeratorId)).Should().BeNull();
        (await this.Messages.GetConversationPartnerAsync(this.Actors.Admin, this.Actors.ModeratorId)).Should().NotBeNull();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<PrivateMessageService>().As<IPrivateMessageService>().InstancePerLifetimeScope();
    }

    private int AddMessage(int fromUserId, int toUserId, string body, int flags)
    {
        using var db = this.Database.Open();

        return (int)db.Insert(
            new PrivateMessage { FromUserId = fromUserId, ToUserId = toUserId, Body = body, Flags = flags, Created = DateTime.UtcNow },
            true);
    }
}
