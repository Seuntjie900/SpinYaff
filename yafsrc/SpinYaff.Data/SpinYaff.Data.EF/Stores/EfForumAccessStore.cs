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

/// <summary>
/// The EF implementation of <see cref="IForumAccessStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfForumAccessStore(IRepository<ForumAccess> repository, IYafDbContextFactory factory) : IForumAccessStore
{
    /// <inheritdoc />
    public async Task InitialAssignGroupAsync(int groupId, int accessMaskId)
    {
        List<int> forums;

        await using (var context = factory.CreateDbContext())
        {
            forums = await (from f in context.Set<Forum>()
                            join c in context.Set<Category>() on f.CategoryID equals c.ID
                            where c.BoardID == repository.BoardID
                            select f.ID).ToListAsync();
        }

        var accessList = new List<ForumAccess>();

        forums.ForEach(
            forumId => accessList.Add(new ForumAccess
            {
                GroupID = groupId,
                ForumID = forumId,
                AccessMaskID = accessMaskId
            }));

        await repository.BulkInsertAsync(accessList);
    }

    /// <inheritdoc />
    public List<(int ForumID, string ForumName, int? ParentID, int AccessMaskID)> ListByGroups(int groupId)
    {
        using var context = factory.CreateDbContext();

        // OrmLite's OrderBy replaces the order before it: the list is ordered by the sort order of the forums
        return
        [
            .. (from access in context.Set<ForumAccess>()
                join forum in context.Set<Forum>() on access.ForumID equals forum.ID
                join category in context.Set<Category>() on forum.CategoryID equals category.ID
                join board in context.Set<Board>() on category.BoardID equals board.ID
                where access.GroupID == groupId && (category.Flags & 1) == 1
                orderby forum.SortOrder
                select new { ForumID = forum.ID, ForumName = forum.Name, forum.ParentID, access.AccessMaskID }).AsEnumerable()
                .Select(x => (x.ForumID, x.ForumName, x.ParentID, x.AccessMaskID))
        ];
    }

    /// <inheritdoc />
    public async Task SaveAsync(int forumId, int groupId, int accessMaskId)
    {
        await repository.UpdateOnlyAsync(
            () => new ForumAccess { AccessMaskID = accessMaskId },
            f => f.ForumID == forumId && f.GroupID == groupId);

        // UpdateOnly raises no event, the cached access rights must be refreshed
        repository.FireUpdated();
    }

    /// <inheritdoc />
    public void Create(int forumId, int groupId, int accessMaskId)
    {
        repository.Insert(new ForumAccess { AccessMaskID = accessMaskId, GroupID = groupId, ForumID = forumId });
    }

    /// <inheritdoc />
    public List<Tuple<ForumAccess, Group>> GetForumAccessList(int forumId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from access in context.Set<ForumAccess>()
                join g in context.Set<Group>() on access.GroupID equals g.ID
                where access.ForumID == forumId
                select new { Access = access, Group = g }).AsEnumerable()
                .Select(x => Tuple.Create(x.Access, x.Group))
        ];
    }
}
