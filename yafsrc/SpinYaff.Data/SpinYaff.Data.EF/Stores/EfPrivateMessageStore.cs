/* Yet Another Forum.NET
*Copyright (C) 2003-2005 Bjørnar Henden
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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF implementation of <see cref="IPrivateMessageStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfPrivateMessageStore(IRepository<PrivateMessage> repository, IYafDbContextFactory factory) : IPrivateMessageStore
{
    /// <inheritdoc />
    public async Task<List<PrivateMessage>> GetConversationAsync(int userId, int toUserId)
    {
        // clear lazy data.
        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        await using var context = factory.CreateDbContext();

        // Mark all to messages as read
        await context.Set<PrivateMessage>().Where(x => x.FromUserId == toUserId && x.ToUserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Flags, x => x.Flags | 1));

        // the conversation from the user to the other user, and from the other user to the user
        var list = await context.Set<PrivateMessage>()
                       .Where(p => p.FromUserId == userId && p.ToUserId == toUserId && (p.Flags & 2) != 2)
                       .Concat(
                           context.Set<PrivateMessage>().Where(
                               p => p.ToUserId == userId && p.FromUserId == toUserId && (p.Flags & 4) != 4))
                       .ToListAsync();

        return [.. list.OrderBy(x => x.ID)];
    }

    /// <inheritdoc />
    public async Task DeleteConversationAsync(int userId, int toUserId)
    {
        // Delete From UserId
        await using (var context = factory.CreateDbContext())
        {
            await context.Set<PrivateMessage>().Where(x => x.FromUserId == userId && x.ToUserId == toUserId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Flags, x => x.Flags | 2));
        }

        await repository.DeleteAsync(
            x => x.FromUserId == userId && x.ToUserId == toUserId && (x.Flags & 4) == 4 && (x.Flags & 2) == 2);

        // Delete to UserId
        await using (var context = factory.CreateDbContext())
        {
            await context.Set<PrivateMessage>().Where(x => x.ToUserId == userId && x.FromUserId == toUserId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Flags, x => x.Flags | 4));
        }

        await repository.DeleteAsync(
            x => x.ToUserId == userId && x.FromUserId == toUserId && (x.Flags & 4) == 4 && (x.Flags & 2) == 2);
    }

    /// <inheritdoc />
    public async Task<List<User>> GetUserListAsync(int userId)
    {
        await using var context = factory.CreateDbContext();

        // the users the user wrote to, and the users who wrote to the user
        var list = await (from m in context.Set<PrivateMessage>()
                          join u in context.Set<User>() on m.ToUserId equals u.ID
                          where m.FromUserId == userId && (m.Flags & 2) != 2 && u.ID != userId
                          select u)
                       .Concat(
                           from m in context.Set<PrivateMessage>()
                           join u in context.Set<User>() on m.FromUserId equals u.ID
                           where m.ToUserId == userId && (m.Flags & 4) != 4 && u.ID != userId
                           select u)
                       .ToListAsync();

        return [.. list.DistinctBy(x => x.ID).OrderBy(x => x.Name)];
    }

    /// <inheritdoc />
    public async Task<User> GetLatestConversationUserAsync(int userId)
    {
        await using var context = factory.CreateDbContext();

        // the sender of the newest unread message (the last row of the unordered query was used)
        return await (from m in context.Set<PrivateMessage>()
                      join u in context.Set<User>() on m.FromUserId equals u.ID
                      where m.ToUserId == userId && (m.Flags & 4) != 4 && (m.Flags & 1) != 1
                      orderby m.Created descending, m.ID descending
                      select u).FirstOrDefaultAsync();
    }

    /// <inheritdoc />
    public async Task<int> PruneAllAsync(int boardId, int days)
    {
        days = Math.Max(days, 1);

        // OrmLite: the whole days since the message was sent (the days of the interval on PostgreSQL) are more than days
        var created = DateTime.UtcNow.AddDays(-(days + 1));

        await using var context = factory.CreateDbContext();

        // only the messages of this board
        var boardUsers = context.Set<User>().Where(u => u.BoardID == boardId).Select(u => u.ID);

        return await context.Set<PrivateMessage>().Where(m => m.Created <= created && boardUsers.Contains(m.FromUserId))
                   .ExecuteDeleteAsync();
    }

    /// <inheritdoc />
    public long CountBoardMessages(int boardId)
    {
        using var context = factory.CreateDbContext();

        var boardUsers = context.Set<User>().Where(u => u.BoardID == boardId).Select(u => u.ID);

        return context.Set<PrivateMessage>()
            .LongCount(m => ((m.Flags & 2) != 2 || (m.Flags & 4) != 4) && boardUsers.Contains(m.FromUserId));
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> GetLastConversationIdsAsync(int userId)
    {
        await using var context = factory.CreateDbContext();

        var sent = await context.Set<PrivateMessage>().Where(p => p.FromUserId == userId && (p.Flags & 2) != 2)
                       .GroupBy(p => p.ToUserId).Select(g => new { g.Key, Id = g.Max(p => p.ID) })
                       .ToDictionaryAsync(x => x.Key, x => x.Id);

        var received = await context.Set<PrivateMessage>().Where(p => p.ToUserId == userId && (p.Flags & 4) != 4)
                           .GroupBy(p => p.FromUserId).Select(g => new { g.Key, Id = g.Max(p => p.ID) })
                           .ToDictionaryAsync(x => x.Key, x => x.Id);

        return MergeLastIds(sent, received);
    }

    /// <inheritdoc />
    public async Task MarkAllReadAsync(int toUserId)
    {
        await using var context = factory.CreateDbContext();

        await context.Set<PrivateMessage>().Where(p => p.ToUserId == toUserId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Flags, p => p.Flags | 1));
    }

    /// <summary>
    /// Keeps the higher id of the sent and the received messages of each conversation.
    /// </summary>
    /// <param name="sent">The last sent message id by the receiving user id.</param>
    /// <param name="received">The last received message id by the sending user id.</param>
    /// <returns>The merged ids (in <paramref name="sent"/>).</returns>
    private static Dictionary<int, int> MergeLastIds(Dictionary<int, int> sent, Dictionary<int, int> received)
    {
        foreach (var (otherUserId, id) in received)
        {
            if (!sent.TryGetValue(otherUserId, out var sentId) || sentId < id)
            {
                sent[otherUserId] = id;
            }
        }

        return sent;
    }
}
