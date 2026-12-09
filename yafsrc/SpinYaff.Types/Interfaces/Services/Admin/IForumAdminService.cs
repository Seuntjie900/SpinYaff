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

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The forums of the board (the Forums, EditForum and DeleteForum admin pages).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the forums of the board of the
/// actor.
/// </remarks>
public interface IForumAdminService
{
    /// <summary>
    /// Gets the categories of the board with their forums (a category without forums has no forum).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The categories and forums.</returns>
    List<Tuple<Category, Forum>> ListAll(IForumActor admin);

    /// <summary>
    /// Checks that a forum belongs to the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>True for a forum of the board.</returns>
    bool IsBoardForum(IForumActor admin, int forumId);

    /// <summary>
    /// Gets a forum of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>The forum, or null.</returns>
    Forum Get(IForumActor admin, int forumId);

    /// <summary>
    /// Gets the number of sub forums of a forum.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>The number of sub forums.</returns>
    int GetSubForumCount(IForumActor admin, int forumId);

    /// <summary>
    /// Gets the sort order of a new forum (after the others of the board).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The sort order.</returns>
    int GetNextSortOrder(IForumActor admin);

    /// <summary>
    /// Gets the forums of a category that can be the parent of a forum (not the forum and its sub forums).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="categoryId">The category.</param>
    /// <param name="forumId">The forum, null for a new forum or a copy.</param>
    /// <returns>The forums.</returns>
    List<ForumSorted> GetParentForums(IForumActor admin, int categoryId, int? forumId);

    /// <summary>
    /// Gets the access masks of the roles for a forum: the posted list with the names of the roles, the access of the
    /// forum, or all roles with the default access mask of new forums.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="forumId">The forum, null for a new forum.</param>
    /// <param name="posted">The posted access masks (the names are not posted), or null.</param>
    /// <returns>The access masks of the roles.</returns>
    List<GroupAccessMask> GetAccess(IForumActor admin, int? forumId, List<GroupAccessMask> posted);

    /// <summary>
    /// Saves a forum with the access of the roles.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="command">The forum.</param>
    /// <returns>The forum; <c>ADMIN_EDITFORUM</c> <c>MSG_CATEGORY</c>, <c>MSG_PARENT_SELF</c>,
    /// <c>MSG_CHILD_PARENT</c> or <c>MSG_FORUMNAME_EXISTS</c>.</returns>
    Task<ServiceResult<int>> SaveAsync(IForumActor admin, SaveForumCommand command);

    /// <summary>
    /// Saves the order of the forums of one level (the same category and parent).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="forumIds">The forums in their new order.</param>
    /// <returns>False for forums of another board or of different levels (nothing is saved).</returns>
    Task<bool> SaveOrderAsync(IForumActor admin, IReadOnlyList<int> forumIds);

    /// <summary>
    /// Sorts the forums of each category by name.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="ascending">True for ascending.</param>
    void SortAll(IForumActor admin, bool ascending);

    /// <summary>
    /// Deletes a forum with its topics, or moves the topics to another forum first (a scheduled task, the method
    /// waits for it).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="forumId">The forum.</param>
    /// <param name="moveTopics">Move the topics.</param>
    /// <param name="newForumId">The forum of the moved topics.</param>
    /// <param name="confirmName">The typed name of the forum (needed when the topics are deleted).</param>
    /// <returns>The name of the deleted forum; not found for a forum of another board, <c>ADMIN_DELETEFORUM</c>
    /// <c>NEW_FORUM_HELP</c> or <c>NAME_MISMATCH</c>, or the text of the task.</returns>
    Task<ServiceResult<string>> DeleteAsync(
        IForumActor admin,
        int forumId,
        bool moveTopics,
        int newForumId,
        string confirmName);
}
