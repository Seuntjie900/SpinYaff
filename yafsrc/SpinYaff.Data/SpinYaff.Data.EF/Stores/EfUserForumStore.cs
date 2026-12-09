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

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF implementation of <see cref="IUserForumStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfUserForumStore(IRepository<UserForum> repository, IYafDbContextFactory factory) : IUserForumStore
{
    /// <inheritdoc />
    public bool Delete(int userId, int forumId)
    {
        using var context = factory.CreateDbContext();

        return context.Set<UserForum>().Where(x => x.UserID == userId && x.ForumID == forumId).ExecuteDelete() == 1;
    }

    /// <inheritdoc />
    public List<Tuple<User, UserForum, AccessMask>> List(int? userId, int forumId)
    {
        using var context = factory.CreateDbContext();

        var query = from a in context.Set<User>()
                    join b in context.Set<UserForum>() on a.ID equals b.UserID
                    join c in context.Set<AccessMask>() on b.AccessMaskID equals c.ID
                    where b.ForumID == forumId
                    select new { User = a, UserForum = b, AccessMask = c };

        if (userId.HasValue)
        {
            query = query.Where(x => x.User.ID == userId);
        }

        return [.. query.AsEnumerable().Select(x => Tuple.Create(x.User, x.UserForum, x.AccessMask))];
    }

    /// <inheritdoc />
    public void Save(int userId, int forumId, int accessMaskId)
    {
        var userForum = repository.GetSingle(x => x.UserID == userId && x.ForumID == forumId);

        if (userForum != null)
        {
            // update
            repository.UpdateOnly(
                () => new UserForum { AccessMaskID = accessMaskId },
                x => x.UserID == userId && x.ForumID == forumId);

            // UpdateOnly raises no event, the cached access rights must be refreshed
            repository.FireUpdated();
        }
        else
        {
            // add
            repository.Insert(
                new UserForum
                {
                    AccessMaskID = accessMaskId,
                    UserID = userId,
                    ForumID = forumId,
                    Invited = DateTime.UtcNow,
                    Accepted = true
                });
        }
    }
}
