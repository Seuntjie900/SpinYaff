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

namespace SpinYaff.Core.Services.Queries;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// Reading the forums of a board and watching forums (moved from the Index and Topics pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ForumQueryService : IForumQueryService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ForumQueryService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ForumQueryService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public IReadOnlyList<Forum> GetReadableForums(IForumActor actor, int categoryId = 0)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // the list reads the ActiveAccess rows, they are created by the page load of the user (here for any user)
        this.GetRepository<ActiveAccess>().InsertPageAccess(actor.BoardId, actor.UserId, actor.IsGuest);

        return [.. this.GetRepository<Forum>().ListAllWithAccess(actor.BoardId, actor.UserId).Select(x => x.Item1)
            .Where(forum => categoryId == 0 || forum.CategoryID == categoryId)];
    }

    /// <inheritdoc />
    public async Task<bool> IsWatchingForumAsync(IForumActor actor, int forumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return !actor.IsGuest && (await this.GetRepository<WatchForum>().CheckAsync(actor.UserId, forumId)).HasValue;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SetForumWatchAsync(IForumActor actor, int forumId, bool watch)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!await this.Get<IForumAccessService>().HasRightAsync(actor, forumId, ForumRight.Read))
        {
            return ServiceResult.AccessDenied();
        }

        if (actor.IsGuest)
        {
            return ServiceResult.Fail("TOPICS", "WARN_LOGIN_FORUMWATCH");
        }

        var watching = await this.IsWatchingForumAsync(actor, forumId);

        if (watching && !watch)
        {
            await this.GetRepository<WatchForum>().DeleteAsync(w => w.ForumID == forumId && w.UserID == actor.UserId);
        }
        else if (!watching && watch)
        {
            await this.GetRepository<WatchForum>().AddAsync(actor.UserId, forumId);
        }

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> WatchAllForumsAsync(IForumActor actor, int categoryId = 0)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return ServiceResult.AccessDenied();
        }

        var forums = this.GetReadableForums(actor, categoryId);

        var watchForums = await this.GetRepository<WatchForum>().ListAsync(actor.UserId);

        foreach (var forum in forums.Where(
                     forum => !watchForums.Exists(w => w.ForumID == forum.ID && w.UserID == actor.UserId)))
        {
            await this.GetRepository<WatchForum>().AddAsync(actor.UserId, forum.ID);
        }

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public List<SelectGroup> SearchForumSelect(IForumActor actor, string searchTerm)
    {
        return this.GetRepository<Forum>().ListAllSorted(actor.BoardId, actor.UserId, searchTerm.ToLower());
    }

    /// <inheritdoc />
    public (List<SelectGroup> Forums, int Total) GetForumSelectPage(IForumActor actor, int pageIndex, int pageSize)
    {
        var forums = this.GetRepository<Forum>().ListAllSorted(
            actor.BoardId,
            actor.UserId,
            pageIndex,
            pageSize,
            out var pager);

        return (forums, pager.Count);
    }

    /// <inheritdoc />
    public List<SelectGroup> SearchForums(IForumActor actor, string searchTerm)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Forum>().ListAllSorted(actor.BoardId, actor.UserId, searchTerm.Trim());
    }

    /// <inheritdoc />
    public Forum GetForum(int forumId)
    {
        return this.GetRepository<Forum>().GetById(forumId);
    }

    /// <inheritdoc />
    public List<Tuple<Forum, Category, ActiveAccess>> GetForumsWithAccess(int boardId, int userId)
    {
        return this.GetRepository<Forum>().ListAllWithAccess(boardId, userId);
    }

    /// <inheritdoc />
    public List<ForumSorted> SortModeratorForums(IEnumerable<ModeratorsForums> forums)
    {
        return this.GetRepository<Forum>().SortModeratorList(forums);
    }
}
