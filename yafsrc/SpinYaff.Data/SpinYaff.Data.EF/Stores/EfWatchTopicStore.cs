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
/// The EF implementation of <see cref="IWatchTopicStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfWatchTopicStore(IRepository<WatchTopic> repository, IYafDbContextFactory factory) : IWatchTopicStore
{
    /// <inheritdoc />
    public async Task AddAsync(int userId, int topicId)
    {
        var watchTopic = new WatchTopic { TopicID = topicId, UserID = userId, Created = DateTime.UtcNow };

        await repository.InsertAsync(watchTopic);
    }

    /// <inheritdoc />
    public async Task<int?> CheckAsync(int userId, int topicId)
    {
        var topic = await repository.GetSingleAsync(w => w.UserID == userId && w.TopicID == topicId);

        return topic?.ID;
    }

    /// <inheritdoc />
    public async Task<List<WatchTopic>> ListAsync(int userId, int pageIndex = 0, int pageSize = 10000000)
    {
        await using var context = factory.CreateDbContext();

        return await context.Set<WatchTopic>().Include(w => w.Topic).Where(w => w.UserID == userId)
                   .OrderByDescending(item => item.ID).OrmLitePage(pageIndex, pageSize).ToListAsync();
    }
}
