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
/// The EF implementation of <see cref="IUserGroupStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfUserGroupStore(IRepository<UserGroup> repository, IYafDbContextFactory factory) : IUserGroupStore
{
    /// <inheritdoc />
    public List<Group> List(int userId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. from a in context.Set<UserGroup>()
               join b in context.Set<Group>() on a.GroupID equals b.ID
               where a.UserID == userId
               select b
        ];
    }

    /// <inheritdoc />
    public void Remove(int userId, int groupId)
    {
        repository.Delete(x => x.GroupID == groupId && x.UserID == userId);
    }

    /// <inheritdoc />
    public void AddOrRemove(int userId, int groupId, bool isMember)
    {
        if (!isMember)
        {
            repository.Remove(userId, groupId);
            return;
        }

        if (!repository.Exists(x => x.UserID == userId && x.GroupID == groupId))
        {
            repository.Insert(new UserGroup { UserID = userId, GroupID = groupId });
        }
    }

    /// <inheritdoc />
    public void SetRole(int boardId, int userId, string role)
    {
        if (role.IsNotSet())
        {
            repository.Delete(x => x.UserID == userId);
        }
        else
        {
            var group = BoardContext.Current.GetRepository<Group>()
                .GetSingle(x => x.BoardID == boardId && x.Name == role);

            int? groupId;

            if (group == null)
            {
                groupId = BoardContext.Current.GetRepository<Group>()
                    .Insert(new Group { Name = role, BoardID = boardId, Flags = 0 });

                try
                {
                    List<ForumAccess> list;

                    using (var context = factory.CreateDbContext())
                    {
                        list =
                        [
                            .. (from a in context.Set<ForumAccess>()
                                join b in context.Set<Group>() on a.GroupID equals b.ID
                                where b.BoardID == boardId && (b.Flags & 4) == 4
                                group a by a.ForumID into g
                                select new ForumAccess { ForumID = g.Key, AccessMaskID = g.Min(a => a.AccessMaskID) })
                        ];
                    }

                    // -- the new group gets the access of the start group(s)
                    var forumAccessList = list.Select(
                        access => new ForumAccess
                        {
                            GroupID = groupId.Value, ForumID = access.ForumID, AccessMaskID = access.AccessMaskID
                        }).ToList();

                    BoardContext.Current.GetRepository<ForumAccess>().BulkInsert(forumAccessList);
                }
                catch (Exception)
                {
                    var guestAccessMask = BoardContext.Current.GetRepository<AccessMask>()
                        .GetSingle(a => a.BoardID == boardId && (a.Flags & 4) == 4);

                    var forums = BoardContext.Current.GetRepository<Forum>().ListAll(boardId);

                    var forumAccessList = new List<ForumAccess>();

                    forums.ForEach(
                        forum => forumAccessList.Add(
                            new ForumAccess {
                                AccessMaskID = guestAccessMask.ID,
                                ForumID = forum.Item1.ID,
                                GroupID = groupId.Value
                            }));

                    BoardContext.Current.GetRepository<ForumAccess>().BulkInsert(forumAccessList);
                }
            }
            else
            {
                groupId = group.ID;
            }

            // -- user already can be in the group even if Role isn't null, an extra check is required
            if (!repository.Exists(x => x.UserID == userId && x.GroupID == groupId.Value))
            {
                repository.Insert(new UserGroup { UserID = userId, GroupID = groupId.Value });
            }
        }
    }

    /// <inheritdoc />
    public async Task<string> GetGroupStyleForUserAsync(int userId)
    {
        await using var context = factory.CreateDbContext();

        return await (from userGroup in context.Set<UserGroup>()
                      join g in context.Set<Group>() on userGroup.GroupID equals g.ID
                      where g.Style != null && userGroup.UserID == userId
                      orderby g.SortOrder
                      select g.Style).FirstOrDefaultAsync();
    }
}
