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

namespace YAF.Core.Services.Social;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using ServiceStack.OrmLite;

using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The private messages (moved from the messages page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
public class PrivateMessageService : IPrivateMessageService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PrivateMessageService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public PrivateMessageService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<PrivateMessageConversations> GetConversationsAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var repository = this.GetRepository<PrivateMessage>();

        var users = await repository.GetUserListAsync(actor.UserId);

        // the unread messages to the user (that the user not deleted) by the sender
        var unreadMessages = await repository.GetAsync(
            p => p.ToUserId == actor.UserId && (p.Flags & 1) != 1 && (p.Flags & 4) != 4);

        var unreadCounts = unreadMessages.GroupBy(p => p.FromUserId).ToDictionary(g => g.Key, g => g.Count());

        var lastMessages = await this.GetLastMessagesAsync(actor.UserId);

        // the conversations with unread messages first, then the latest conversation first
        users =
        [
            .. users.OrderByDescending(x => unreadCounts.ContainsKey(x.ID))
                .ThenByDescending(x => lastMessages.TryGetValue(x.ID, out var message) ? message.ID : 0)
        ];

        return new PrivateMessageConversations(users, unreadCounts, lastMessages);
    }

    /// <inheritdoc />
    public async Task<User> GetConversationPartnerAsync(IForumActor actor, int userId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var user = await this.GetRepository<User>().GetByIdAsync(userId);

        // only a member of the board (no guest, not deleted or unapproved) can be selected, the page shows
        // the name, avatar and last visit of the user,
        // admins and users in the friend list of the user are excluded from the blocking
        if (user != null && user.ID != actor.UserId && user.BoardID == actor.BoardId && !user.UserFlags.IsGuest
            && user.UserFlags.IsApproved && !user.UserFlags.IsDeleted
            && (!user.Block.BlockPMs || actor.IsAdmin || await this.GetRepository<Buddy>().ExistsAsync(
                    b => b.FromUserID == user.ID && b.ToUserID == actor.UserId && b.Approved)))
        {
            return user;
        }

        return null;
    }

    /// <inheritdoc />
    public Task<User> GetLatestConversationUserAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<PrivateMessage>().GetLatestConversationUserAsync(actor.UserId);
    }

    /// <summary>
    /// Gets the last message of each conversation of the user.
    /// </summary>
    private async Task<Dictionary<int, PrivateMessage>> GetLastMessagesAsync(int userId)
    {
        var repository = this.GetRepository<PrivateMessage>();

        // the id of the last message by the user id of the other user
        var lastIds = await repository.DbAccess.ExecuteAsync(
            async db =>
            {
                var sent = await db.DictionaryAsync<int, int>(
                    db.From<PrivateMessage>().Where(p => p.FromUserId == userId && (p.Flags & 2) != 2)
                        .GroupBy(p => p.ToUserId).Select(p => new { p.ToUserId, Id = Sql.Max(p.ID) }));

                var received = await db.DictionaryAsync<int, int>(
                    db.From<PrivateMessage>().Where(p => p.ToUserId == userId && (p.Flags & 4) != 4)
                        .GroupBy(p => p.FromUserId).Select(p => new { p.FromUserId, Id = Sql.Max(p.ID) }));

                foreach (var (otherUserId, id) in received)
                {
                    if (!sent.TryGetValue(otherUserId, out var sentId) || sentId < id)
                    {
                        sent[otherUserId] = id;
                    }
                }

                return sent;
            });

        if (lastIds.Count == 0)
        {
            return [];
        }

        var ids = lastIds.Values.ToList();

        var messages = await repository.GetAsync(p => Sql.In(p.ID, ids));

        return messages.ToDictionary(p => p.FromUserId == userId ? p.ToUserId : p.FromUserId);
    }

    /// <inheritdoc />
    public long CountBoardMessages(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<PrivateMessage>().CountBoardMessages(admin.BoardId);
    }

    /// <inheritdoc />
    public Task<int> PruneAllAsync(IForumActor admin, int days)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<PrivateMessage>().PruneAllAsync(admin.BoardId, days);
    }
}
