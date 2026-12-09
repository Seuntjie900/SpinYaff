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

/// <summary>
/// The OrmLite implementation of <see cref="IWatchForumStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteWatchForumStore : IWatchForumStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<WatchForum> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteWatchForumStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteWatchForumStore(IRepository<WatchForum> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public async Task AddAsync(int userId, int forumId)
    {
        var watchForum = new WatchForum { ForumID = forumId, UserID = userId, Created = DateTime.UtcNow };

        await repository.InsertAsync(watchForum);
    }

    /// <inheritdoc />
    public async Task<int?> CheckAsync(int userId, int forumId)
    {
        var forum = await repository.GetSingleAsync(w => w.UserID == userId && w.ForumID == forumId);

        return forum?.ID;
    }

    /// <inheritdoc />
    public Task<List<WatchForum>> ListAsync(int userId, int pageIndex = 0, int pageSize = 10000000)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<WatchForum>();

        expression.Join<Forum>((a, b) => b.ID == a.ForumID).Where<WatchForum>(b => b.UserID == userId)
            .OrderByDescending(item => item.ID).Page(pageIndex + 1, pageSize);

        return repository.DbAccess.ExecuteAsync(db => db.LoadSelectAsync(expression));
    }
}
