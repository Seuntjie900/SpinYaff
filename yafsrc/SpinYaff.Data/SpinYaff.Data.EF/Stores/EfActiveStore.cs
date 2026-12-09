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

using System.Collections.Generic;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The EF implementation of <see cref="IActiveStore"/> (50-08).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfActiveStore(IRepository<Active> repository, IYafDbContextFactory factory) : IActiveStore
{
    /// <inheritdoc />
    public List<ActiveUser> ListForum(int forumId)
    {
        using var context = factory.CreateDbContext();

        // the active flags (guest, crawler) and the hidden flag of the user ("hide me"); the OrmLite version groups by
        // the listed columns
        return
        [
            .. (from a in context.Set<Active>()
                join b in context.Set<User>() on a.UserID equals b.ID
                where a.ForumID == forumId
                select new
                {
                    a.UserID,
                    b.Name,
                    b.DisplayName,
                    a.Flags,
                    UserFlags = b.Flags,
                    b.UserStyle,
                    b.Suspended,
                    a.Browser
                }).Distinct().OrderBy(r => r.Name).Select(
                r => new ActiveUser
                {
                    UserID = r.UserID,
                    UserName = r.Name,
                    UserDisplayName = r.DisplayName,
                    Flags = r.Flags ?? 0,
                    IsActiveExcluded = (r.UserFlags & 16) == 16,
                    UserStyle = r.UserStyle,
                    Suspended = r.Suspended,
                    UserCount = context.Set<Active>().Count(ac => ac.UserID == r.UserID && ac.ForumID == forumId),
                    Browser = r.Browser
                }).AsEnumerable().DistinctBy(x => x.UserID)
        ];
    }

    /// <inheritdoc />
    public List<ActiveUser> ListTopic(int topicId)
    {
        using var context = factory.CreateDbContext();

        // the active flags (guest, crawler) and the hidden flag of the user ("hide me"), the user flags
        // are no active flags (an approved user was a guest); the OrmLite version groups by the listed columns
        return
        [
            .. (from a in context.Set<Active>()
                join b in context.Set<User>() on a.UserID equals b.ID
                where a.TopicID == topicId
                select new
                {
                    a.UserID,
                    b.Name,
                    b.DisplayName,
                    a.Flags,
                    UserFlags = b.Flags,
                    b.UserStyle,
                    b.Suspended,
                    a.Browser
                }).Distinct().OrderBy(r => r.Name).Select(
                r => new ActiveUser
                {
                    UserID = r.UserID,
                    UserName = r.Name,
                    UserDisplayName = r.DisplayName,
                    UserStyle = r.UserStyle,
                    Flags = r.Flags ?? 0,
                    IsActiveExcluded = (r.UserFlags & 16) == 16,
                    Suspended = r.Suspended,
                    UserCount = context.Set<Active>().Count(ac => ac.UserID == r.UserID && ac.TopicID == topicId),
                    Browser = r.Browser
                }).AsEnumerable().DistinctBy(x => x.UserID)
        ];
    }

    /// <inheritdoc />
    public List<ActiveUser> List(bool showCrawlers, int activeTime, int? boardId = null)
    {
        this.DeleteActive(activeTime);

        // -- we don't delete guest access
        BoardContext.Current.GetRepository<ActiveAccess>().Delete(activeTime);

        var activeBoardId = boardId ?? repository.BoardID;

        using var context = factory.CreateDbContext();

        var query = from u in context.Set<User>()
                    join r in context.Set<Rank>() on u.RankID equals r.ID
                    join a in context.Set<Active>() on u.ID equals a.UserID
                    where a.BoardID == activeBoardId
                    select new { u, a };

        query = showCrawlers
                    ? query.Where(q => (q.a.Flags & 4) == 4 || (q.a.Flags & 8) == 8)
                    : query.Where(q => (q.a.Flags & 4) == 4 && (q.a.Flags & 8) != 8);

        var list = query.OrderByDescending(q => q.a.LastActive).Select(
            q => new ActiveUser
            {
                UserID = q.a.UserID,
                UserName = q.u.Name,
                UserDisplayName = q.u.DisplayName,
                IP = q.a.IP,
                SessionID = q.a.SessionID,
                ForumID = q.a.ForumID,
                TopicID = q.a.TopicID,
                Flags = q.a.Flags ?? 0,
                ForumName = context.Set<Forum>().Where(f => f.ID == q.a.ForumID).Select(f => f.Name).FirstOrDefault(),
                TopicName = context.Set<Topic>().Where(t => t.ID == q.a.TopicID).Select(t => t.TopicName)
                    .FirstOrDefault(),
                IsActiveExcluded = (q.u.Flags & 16) == 16,
                UserStyle = q.u.UserStyle,
                Suspended = q.u.Suspended,
                UserCount = 1,
                Login = q.a.Login,
                LastActive = q.a.LastActive,
                Referer = q.a.Referer,
                Path = q.a.Path,
                Country = q.a.Country,
                Browser = q.a.Browser,
                Platform = q.a.Platform,
                UserAgent = q.a.UserAgent,
                ForumPage = q.a.ForumPage
            }).ToList();

        // the whole minutes between the login and the last activity (the PostgreSQL DateDiffFunction)
        list.ForEach(x => x.Active = (int)Math.Floor((x.LastActive - x.Login).TotalMinutes));

        return list;
    }

    /// <inheritdoc />
    public List<ActiveUser> ListUsersPaged(int userId, bool showGuests, bool showCrawlers, int pageIndex, int pageSize, bool guestsOnly = false, bool hiddenOnly = false, bool hideHidden = false)
    {
        var boardId = repository.BoardID;

        using var context = factory.CreateDbContext();

        var query = from u in context.Set<User>()
                    join r in context.Set<Rank>() on u.RankID equals r.ID
                    join a in context.Set<Active>() on u.ID equals a.UserID
                    join x in context.Set<ActiveAccess>() on a.ForumID ?? 0 equals x.ForumID
                    where a.BoardID == boardId && x.UserID == userId
                    select new { u, a, x };

        // crawlers are guest sessions flagged as crawler (ActiveFlags.IsCrawler)
        if (showGuests)
        {
            if (!showCrawlers)
            {
                // members and guests without crawlers
                query = query.Where(q => ((q.a.Flags ?? 0) & 8) != 8);
            }
        }
        else if (showCrawlers)
        {
            // members and crawlers
            query = query.Where(q => (q.u.Flags & 4) != 4 || ((q.a.Flags ?? 0) & 8) == 8);
        }
        else
        {
            // members only
            query = query.Where(q => (q.u.Flags & 4) != 4);
        }

        // the filters are part of the query: the page and the count only have the listed users
        if (guestsOnly)
        {
            query = query.Where(q => (q.u.Flags & 4) == 4);
        }

        if (hiddenOnly)
        {
            query = query.Where(q => (q.u.Flags & 16) == 16);
        }

        if (hideHidden)
        {
            query = query.Where(q => (q.u.Flags & 16) != 16 || q.u.ID == userId);
        }

        var total = query;

        // the page is 1-based here (OrmLite's Page(pageIndex, pageSize))
        var list = query.OrderByDescending(q => q.a.LastActive).OrmLitePage(pageIndex - 1, pageSize).Select(
            q => new ActiveUser
            {
                UserID = q.a.UserID,
                UserName = q.u.Name,
                UserDisplayName = q.u.DisplayName,
                IP = q.a.IP,
                SessionID = q.a.SessionID,
                ForumID = q.a.ForumID,
                HasForumAccess = q.x.ReadAccess,
                TopicID = q.a.TopicID,
                Flags = q.a.Flags ?? 0,
                ForumName = context.Set<Forum>().Where(f => f.ID == q.a.ForumID).Select(f => f.Name).FirstOrDefault(),
                TopicName = context.Set<Topic>().Where(t => t.ID == q.a.TopicID).Select(t => t.TopicName)
                    .FirstOrDefault(),
                IsActiveExcluded = (q.u.Flags & 16) == 16,
                UserStyle = q.u.UserStyle,
                Suspended = q.u.Suspended,
                UserCount = total.Count(),
                Login = q.a.Login,
                LastActive = q.a.LastActive,
                Country = q.a.Country,
                Referer = q.a.Referer,
                Path = q.a.Path,
                Browser = q.a.Browser,
                Platform = q.a.Platform,
                UserAgent = q.a.UserAgent,
                ForumPage = q.a.ForumPage
            }).ToList();

        // the whole minutes between the login and the last activity (the PostgreSQL DateDiffFunction)
        list.ForEach(x => x.Active = (int)Math.Floor((x.LastActive - x.Login).TotalMinutes));

        return list;
    }

    /// <inheritdoc />
    public (int ActiveUsers, int ActiveMembers, int ActiveGuests, int ActiveHidden) Stats(int boardId)
    {
        using var context = factory.CreateDbContext();

        var active = from x in context.Set<Active>()
                     join u in context.Set<User>() on x.UserID equals u.ID
                     select new { x, u };

        // -- the users of the board (by the board of the user), without the hidden users
        var activeUsers = active.Count(q => q.u.BoardID == boardId && (q.u.Flags & 16) != 16);

        // -- count Members
        var activeMembers = active.Count(
            q => q.x.BoardID == boardId && (q.u.Flags & 16) != 16 && (q.u.Flags & 2) == 2 && (q.u.Flags & 4) != 4);

        // -- count Guests
        var activeGuests = active.Count(q => q.x.BoardID == boardId && (q.u.Flags & 4) == 4);

        // -- count Hidden
        var activeHidden = active.Count(q => q.x.BoardID == boardId && (q.u.Flags & 2) == 2 && (q.u.Flags & 16) == 16);

        return (activeUsers, activeMembers, activeGuests, activeHidden);
    }

    /// <summary>
    /// Delete all old
    /// </summary>
    /// <param name="activeTime">
    /// The active Time.
    /// </param>
    private void DeleteActive(int activeTime)
    {
        // more than activeTime whole minutes since the last activity (the PostgreSQL DateDiffFunction)
        var lastActive = DateTime.UtcNow.AddMinutes(-(activeTime + 1));

        using var context = factory.CreateDbContext();

        context.Set<Active>().Where(x => x.LastActive <= lastActive).ExecuteDelete();
    }
}
