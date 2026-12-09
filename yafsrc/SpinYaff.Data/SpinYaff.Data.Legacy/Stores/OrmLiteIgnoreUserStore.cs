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

namespace SpinYaff.Data.Legacy.Stores;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IIgnoreUserStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteIgnoreUserStore : IIgnoreUserStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<IgnoreUser> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteIgnoreUserStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteIgnoreUserStore(IRepository<IgnoreUser> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int userId, int ignoreUserId)
    {
        var success = await repository.DbAccess.ExecuteAsync(
                          db => db.DeleteAsync<IgnoreUser>(
                              x => x.UserID == userId && x.IgnoredUserID == ignoreUserId)) ==
                      1;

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
    public Task<List<User>> IgnoredUsersAsync(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<IgnoreUser>();

        expression.Join<User>((i, u) => u.ID == i.IgnoredUserID).Where<IgnoreUser>(u => u.UserID == userId);

        return repository.DbAccess.ExecuteAsync(db => db.SelectAsync<User>(expression));
    }
}
