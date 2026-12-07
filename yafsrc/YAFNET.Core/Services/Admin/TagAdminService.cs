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

namespace YAF.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

using ServiceStack.OrmLite;

using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects.Commands.Admin;

/// <summary>
/// The tags of the board (moved from the Tags page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class TagAdminService : ITagAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TagAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public TagAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<(PagedItems<Tag> Tags, Dictionary<int, int> UsageCounts)> ListAsync(
        IForumActor admin,
        string filter,
        int pageIndex,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var boardId = admin.BoardId;

        filter = filter?.Trim();

        // the tags of the board (with the search text in the name)
        Expression<Func<Tag, bool>> where = filter.IsSet()
                                                ? x => x.BoardID == boardId && x.TagName.Contains(filter)
                                                : x => x.BoardID == boardId;

        var list = await this.GetRepository<Tag>().GetPagedAsync(where, pageIndex, pageSize);
        var count = list.NullOrEmpty() ? 0 : (int)await this.GetRepository<Tag>().CountAsync(where);

        // the topics of the listed tags (one query)
        var ids = list.Select(x => x.ID).ToList();

        var usageCounts = ids.Count == 0
                              ? []
                              : (await this.GetRepository<TopicTag>().GetAsync(x => Sql.In(x.TagID, ids)))
                              .GroupBy(x => x.TagID).ToDictionary(g => g.Key, g => g.Count());

        return (new PagedItems<Tag>(list, count), usageCounts);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(IForumActor admin, int tagId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only tags of the board
        if (!await this.GetRepository<Tag>().ExistsAsync(x => x.ID == tagId && x.BoardID == admin.BoardId))
        {
            return false;
        }

        await this.GetRepository<TopicTag>().DeleteAsync(x => x.TagID == tagId);
        await this.GetRepository<Tag>().DeleteByIdAsync(tagId);

        return true;
    }
}
