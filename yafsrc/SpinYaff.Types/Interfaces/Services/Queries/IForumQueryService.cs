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

namespace SpinYaff.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// Reading the forums of a board and watching forums.
/// </summary>
public interface IForumQueryService
{
    /// <summary>
    /// Gets the forums the actor can read.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="categoryId">Only the forums of this category, 0 for all.</param>
    /// <returns>The forums.</returns>
    IReadOnlyList<Forum> GetReadableForums(IForumActor actor, int categoryId = 0);

    /// <summary>
    /// Checks if the actor watches a forum (guests never do).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>Returns if the actor watches the forum.</returns>
    Task<bool> IsWatchingForumAsync(IForumActor actor, int forumId);

    /// <summary>
    /// Watches or stops watching a forum the actor can read (members only).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="forumId">The forum.</param>
    /// <param name="watch">Watch the forum.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> SetForumWatchAsync(IForumActor actor, int forumId, bool watch);

    /// <summary>
    /// Watches all forums the actor can read that it does not watch yet (members only).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="categoryId">Only the forums of this category, 0 for all.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> WatchAllForumsAsync(IForumActor actor, int categoryId = 0);

    /// <summary>
    /// Gets the forums the actor can read whose name contains a text, as the groups of the forum selects.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="searchTerm">The text.</param>
    /// <returns>The categories with their forums.</returns>
    List<SelectGroup> SearchForumSelect(IForumActor actor, string searchTerm);

    /// <summary>
    /// Gets a page of the forums the actor can read (a sub forum follows its parent), as the groups of the forum
    /// selects.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="pageIndex">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The categories with their forums and the number of all forums.</returns>
    (List<SelectGroup> Forums, int Total) GetForumSelectPage(IForumActor actor, int pageIndex, int pageSize);

    /// <summary>
    /// Searches the forums the actor can read for the search page (the term is trimmed, its case is kept).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="searchTerm">The search term.</param>
    /// <returns>The forums grouped by category.</returns>
    List<SelectGroup> SearchForums(IForumActor actor, string searchTerm);

    /// <summary>
    /// Gets a forum.
    /// </summary>
    /// <param name="forumId">The forum.</param>
    /// <returns>The forum, or <c>null</c>.</returns>
    Forum GetForum(int forumId);

    /// <summary>
    /// Gets the forums of a board with the access of a user (the site map lists the forums of the guest).
    /// </summary>
    /// <param name="boardId">The board.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The forums with their category and the access.</returns>
    List<Tuple<Forum, Category, ActiveAccess>> GetForumsWithAccess(int boardId, int userId);

    /// <summary>
    /// Sorts the forums of a moderator by category and forum (the team page).
    /// </summary>
    /// <param name="forums">The forums of the moderator.</param>
    /// <returns>The sorted forums.</returns>
    List<ForumSorted> SortModeratorForums(IEnumerable<ModeratorsForums> forums);
}
