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

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The OrmLite implementation of <see cref="IEventLogStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteEventLogStore : IEventLogStore
{
    /// <summary>
    /// The event types of the spam log.
    /// </summary>
    private readonly static int[] SpamTypes = [1003, 1004, 1005, 2000, 2001, 2002, 2003];

    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<EventLog> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteEventLogStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteEventLogStore(IRepository<EventLog> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public List<PagedEventLog> ListPaged(int? boardId, int maxRows, int maxDays, int pageIndex, int pageSize, DateTime sinceDate, DateTime toDate, int? eventType, bool spamOnly = false)
    {
        repository.DeleteOld(maxRows, maxDays);

        return repository.DbAccess.Execute(
            db =>
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<EventLog>();

                var guestUserId = BoardContext.Current.GuestUserID;

                // an entry can be written after its user was deleted (e.g. by the spam check), it is listed without a user
                expression.LeftJoin<User>((e, u) => u.ID == (e.UserID ?? guestUserId));

                var board = boardId ?? repository.BoardID;

                // the entries of the board, entries without a board (older versions, background tasks) by
                // the board of their user, without a user they are listed for every board
                expression.Where<EventLog, User>(
                    (a, b) => (a.BoardID == board || (a.BoardID == null && b.BoardID == board))
                              && a.EventTime >= sinceDate && a.EventTime <= toDate);

                if (eventType.HasValue)
                {
                    expression.And(a => a.Type == eventType);
                }

                if (spamOnly)
                {
                    expression.And(
                        a => a.Type == 1003 || a.Type == 1004 || a.Type == 1005 || a.Type == 2000 ||
                             a.Type == 2001 || a.Type == 2002 || a.Type == 2003);
                }

                // -- count total
                var countTotalSql = expression
                    .Select(Sql.Count($"{expression.Column<EventLog>(x => x.ID)}")).ToSelectStatement();

                expression.Select<EventLog, User>(
                    (a, b) => new
                    {
                        a.UserID,
                        a.ID,
                        a.EventTime,
                        a.Source,
                        a.Description,
                        a.Type,
                        b.Name,
                        b.DisplayName,
                        b.Suspended,
                        b.UserStyle,
                        b.Flags,
                        TotalRows = Sql.Custom($"({countTotalSql})")
                    });

                expression.OrderByDescending(a => a.ID);

                // Set Paging
                expression.Page(pageIndex + 1, pageSize);

                var entries = db.Connection.Select<PagedEventLog>(expression);

                entries.FindAll(e => e.Name is null).ForEach(e => e.UserID = 0);

                return entries;
            });
    }

    /// <inheritdoc />
    public Dictionary<int, int> CountByType(int boardId, DateTime sinceDate, DateTime toDate)
    {
        return repository.DbAccess.Execute(
            db =>
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<EventLog>();

                var guestUserId = BoardContext.Current.GuestUserID;

                // an entry can be written after its user was deleted (e.g. by the spam check), it is listed without a user
                expression.LeftJoin<User>((e, u) => u.ID == (e.UserID ?? guestUserId));

                expression.Where<EventLog, User>(
                    (a, b) => (a.BoardID == boardId || (a.BoardID == null && b.BoardID == boardId))
                              && a.EventTime >= sinceDate && a.EventTime <= toDate);

                expression.GroupBy(a => a.Type).Select(a => new { a.Type, Count = Sql.Count(a.ID) });

                return db.Connection.Dictionary<int, int>(expression);
            });
    }

    /// <inheritdoc />
    public Task<int> DeleteBoardEntriesAsync(int boardId, int? id = null, bool spamOnly = false, bool includeGlobal = false)
    {
        return repository.DbAccess.ExecuteAsync(
            db =>
            {
                var q = db.From<EventLog>();

                var boardUsers = db.From<User>().Where(u => u.BoardID == boardId).Select(u => u.ID);

                if (includeGlobal)
                {
                    q.Where(
                        e => e.BoardID == boardId
                             || (e.BoardID == null && (e.UserID == null || Sql.In(e.UserID, boardUsers))));
                }
                else
                {
                    q.Where(e => e.BoardID == boardId || (e.BoardID == null && Sql.In(e.UserID, boardUsers)));
                }

                if (id.HasValue)
                {
                    q.And(e => e.ID == id.Value);
                }

                if (spamOnly)
                {
                    q.And(e => Sql.In(e.Type, SpamTypes));
                }

                return db.DeleteAsync(q);
            });
    }

    /// <inheritdoc />
    public void DeleteOld(int maxRows, int maxDays)
    {
        // -- delete entries older than 10 days
        var agesAgo = DateTime.Today.AddDays(-maxDays);

        repository.Delete(x => x.EventTime < agesAgo);

        // -- or if there are more than maxRows (+50 to avoid deleting on every call), trim back to maxRows
        var total = repository.DbAccess.Execute(db => db.Connection.Count<EventLog>());

        if (total < maxRows + 50)
        {
            return;
        }

        var expression = OrmLiteConfig.DialectProvider.SqlExpression<EventLog>();

        expression.OrderBy(x => x.EventTime).ThenBy(x => x.ID).Limit((int)(total - maxRows)).Select(x => x.ID);

        var oldestIds = repository.DbAccess.Execute(db => db.Connection.Column<int>(expression));

        repository.DbAccess.Execute(db => db.Connection.DeleteByIds<EventLog>(oldestIds));
    }
}
