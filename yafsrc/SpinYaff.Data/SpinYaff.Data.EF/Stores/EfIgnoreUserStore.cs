/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF implementation of <see cref="IIgnoreUserStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfIgnoreUserStore(IRepository<IgnoreUser> repository, IYafDbContextFactory factory) : IIgnoreUserStore
{
    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int userId, int ignoreUserId)
    {
        bool success;

        await using (var context = factory.CreateDbContext())
        {
            success = await context.Set<IgnoreUser>().Where(x => x.UserID == userId && x.IgnoredUserID == ignoreUserId)
                          .ExecuteDeleteAsync() == 1;
        }

        repository.FireDeleted();

        return success;
    }

    /// <inheritdoc />
    public async Task AddIgnoredUserAsync(int userId, int ignoredUserId)
    {
        var ignoreUser = await repository.GetSingleAsync(i => i.UserID == userId && i.IgnoredUserID == ignoredUserId);

        if (ignoreUser == null)
        {
            await repository.InsertAsync(new IgnoreUser { UserID = userId, IgnoredUserID = ignoredUserId });
        }
    }

    /// <inheritdoc />
    public async Task<List<User>> IgnoredUsersAsync(int userId)
    {
        await using var context = factory.CreateDbContext();

        return await (from i in context.Set<IgnoreUser>()
                      join u in context.Set<User>() on i.IgnoredUserID equals u.ID
                      where i.UserID == userId
                      select u).ToListAsync();
    }
}
