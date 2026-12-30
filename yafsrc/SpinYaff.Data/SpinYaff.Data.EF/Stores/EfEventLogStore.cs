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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The EF implementation of <see cref="IEventLogStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfEventLogStore(IRepository<EventLog> repository, IYafDbContextFactory factory) : IEventLogStore
{
    /// <summary>
    /// The event types of the spam log.
    /// </summary>
    private readonly static int[] SpamTypes = [1003, 1004, 1005, 2000, 2001, 2002, 2003];

    /// <inheritdoc />
    public List<PagedEventLog> ListPaged(int? boardId, int maxRows, int maxDays, int pageIndex, int pageSize, DateTime sinceDate, DateTime toDate, int? eventType, bool spamOnly = false)
    {
        repository.DeleteOld(maxRows, maxDays);

        using var context = factory.CreateDbContext();

        var guestUserId = BoardContext.Current.GuestUserID;

        var board = boardId ?? repository.BoardID;

        // the entries of the board, entries without a board (older versions, background tasks) by
        // the board of their user, without a user they are listed for every board
        var query = from a in context.Set<EventLog>()
                    join u in context.Set<User>() on a.UserID ?? guestUserId equals u.ID into users

                    // an entry can be written after its user was deleted (e.g. by the spam check), it is listed without a user
                    from b in users.DefaultIfEmpty()
                    where (a.BoardID == board || (a.BoardID == null && b.BoardID == board))
                          && a.EventTime >= sinceDate && a.EventTime <= toDate
                    select new { Log = a, User = b };

        if (eventType.HasValue)
        {
            query = query.Where(x => x.Log.Type == eventType);
        }

        if (spamOnly)
        {
            query = query.Where(
                x => x.Log.Type == 1003 || x.Log.Type == 1004 || x.Log.Type == 1005 || x.Log.Type == 2000 ||
                     x.Log.Type == 2001 || x.Log.Type == 2002 || x.Log.Type == 2003);
        }

        // -- count total
        var totalRows = query.Count();

        return
        [
            .. query.OrderByDescending(x => x.Log.ID).OrmLitePage(pageIndex, pageSize).Select(
                x => new PagedEventLog
                {
                    UserID = x.User == null ? 0 : x.Log.UserID ?? 0,
                    ID = x.Log.ID,
                    EventTime = x.Log.EventTime,
                    Source = x.Log.Source,
                    Description = x.Log.Description,
                    Type = x.Log.Type,
                    Name = x.User.Name,
                    DisplayName = x.User.DisplayName,
                    Suspended = x.User.Suspended,
                    UserStyle = x.User.UserStyle,
                    Flags = x.User == null ? 0 : x.User.Flags,
                    TotalRows = totalRows
                })
        ];
    }

    /// <inheritdoc />
    public Dictionary<int, int> CountByType(int boardId, DateTime sinceDate, DateTime toDate)
    {
        using var context = factory.CreateDbContext();

        var guestUserId = BoardContext.Current.GuestUserID;

        return (from a in context.Set<EventLog>()
                join u in context.Set<User>() on a.UserID ?? guestUserId equals u.ID into users
                from b in users.DefaultIfEmpty()
                where (a.BoardID == boardId || (a.BoardID == null && b.BoardID == boardId))
                      && a.EventTime >= sinceDate && a.EventTime <= toDate
                group a by a.Type into g
                select new { g.Key, Count = g.Count() }).ToDictionary(x => x.Key, x => x.Count);
    }

    /// <inheritdoc />
    public async Task<int> DeleteBoardEntriesAsync(int boardId, int? id = null, bool spamOnly = false, bool includeGlobal = false)
    {
        await using var context = factory.CreateDbContext();

        var boardUsers = context.Set<User>().Where(u => u.BoardID == boardId).Select(u => (int?)u.ID);

        var q = includeGlobal
                    ? context.Set<EventLog>().Where(
                        e => e.BoardID == boardId || (e.BoardID == null && (e.UserID == null || boardUsers.Contains(e.UserID))))
                    : context.Set<EventLog>().Where(e => e.BoardID == boardId || (e.BoardID == null && boardUsers.Contains(e.UserID)));

        if (id.HasValue)
        {
            q = q.Where(e => e.ID == id.Value);
        }

        if (spamOnly)
        {
            q = q.Where(e => SpamTypes.Contains(e.Type));
        }

        return await q.ExecuteDeleteAsync();
    }

    /// <inheritdoc />
    public void DeleteOld(int maxRows, int maxDays)
    {
        // -- delete entries older than 10 days
        var agesAgo = DateTime.Today.AddDays(-maxDays);

        repository.Delete(x => x.EventTime < agesAgo);

        using var context = factory.CreateDbContext();

        // -- or if there are more than maxRows (+50 to avoid deleting on every call), trim back to maxRows
        var total = context.Set<EventLog>().LongCount();

        if (total < maxRows + 50)
        {
            return;
        }

        var oldestIds = context.Set<EventLog>().OrderBy(x => x.EventTime).ThenBy(x => x.ID).Take((int)(total - maxRows))
            .Select(x => x.ID).ToList();

        context.Set<EventLog>().Where(x => oldestIds.Contains(x.ID)).ExecuteDelete();
    }
}
