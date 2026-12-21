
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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF implementation of <see cref="IActiveAccessStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfActiveAccessStore(IRepository<ActiveAccess> repository, IYafDbContextFactory factory) : IActiveAccessStore
{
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
        // OrmLite: the whole minutes since the last activity (FLOOR on PostgreSQL) are more than activeTime
        var lastActive = DateTime.UtcNow.AddMinutes(-(activeTime + 1));

        using var context = factory.CreateDbContext();

        // the rows of a user who is still online (a session on any board) are kept: they were deleted and built again
        // from the access view every activeTime minutes
        context.Set<ActiveAccess>()
            .Where(x => x.LastActive <= lastActive && !x.IsGuestX && !context.Set<Active>().Any(a => a.UserID == x.UserID))
            .ExecuteDelete();
    }
}
