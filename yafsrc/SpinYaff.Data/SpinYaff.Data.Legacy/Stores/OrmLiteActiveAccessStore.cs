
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

// the expressions are translated to SQL by OrmLite, they are moved unchanged (50-01)
#pragma warning disable S1125

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Collections.Generic;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IActiveAccessStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteActiveAccessStore : IActiveAccessStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<ActiveAccess> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteActiveAccessStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteActiveAccessStore(IRepository<ActiveAccess> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public void InsertPageAccess(int boardId, int userId, bool isGuest)
    {
        if (repository.Exists(a => a.UserID == userId))
        {
            return;
        }

        var accessList = BoardContext.Current.GetRepository<VAccess>().Get(x => x.UserID == userId)
            .DistinctBy(a => new { a.UserID, a.ForumID }).ToList();

        var activeList = new List<ActiveAccess>();

        // -- update active access
        // -- ensure that access right are in place
        foreach (var newItem in accessList.Where(access =>
                     !activeList.Exists(x => x.UserID == access.UserID && x.ForumID == access.ForumID)).Select(access => new ActiveAccess
                 {
                     UserID = userId,
                     BoardID = boardId,
                     ForumID = access.ForumID,
                     IsAdmin = access.IsAdmin > 0,
                     IsForumModerator = access.IsForumModerator > 0,
                     IsModerator = access.IsModerator > 0,
                     IsGuestX = isGuest,
                     LastActive = DateTime.UtcNow,
                     ReadAccess = access.ReadAccess > 0,
                     PostAccess = access.PostAccess > 0,
                     ReplyAccess = access.ReplyAccess > 0,
                     PriorityAccess = access.PriorityAccess > 0,
                     PollAccess = access.PollAccess > 0,
                     VoteAccess = access.VoteAccess > 0,
                     ModeratorAccess = access.ModeratorAccess > 0,
                     EditAccess = access.EditAccess > 0,
                     DeleteAccess = access.DeleteAccess > 0
                 }).Where(newItem => !activeList.Contains(newItem)))
        {
            activeList.Add(newItem);
        }

        activeList = [.. activeList.DistinctBy(a => new { a.UserID, a.ForumID })];

        try
        {
            repository.BulkInsert(activeList);
        }
        catch (Exception)
        {
            // Ignore
        }
    }

    /// <inheritdoc />
    public void Delete(int activeTime)
    {
        repository.DbAccess.Execute(
            db =>
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<ActiveAccess>();

                expression.Where(
                    $"{OrmLiteConfig.DialectProvider.DateDiffFunction(
                        "minute",
                        expression.Column<ActiveAccess>(x => x.LastActive, true),
                        OrmLiteConfig.DialectProvider.GetUtcDateFunction())} > {activeTime} ");

                expression.And(x => x.IsGuestX == false);

                // the users with a session (on any board)
                var active = OrmLiteConfig.DialectProvider.SqlExpression<Active>().Select(a => a.UserID);

                expression.And(x => !Sql.In(x.UserID, active));

                return db.Connection.Delete(expression);
            });
    }
}
