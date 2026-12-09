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
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The categories of the board (the EditCategory admin page and the categories of the Forums page).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the categories of the board of
/// the actor.
/// </remarks>
public interface ICategoryAdminService
{
    /// <summary>
    /// Gets the categories of the board (sorted).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The categories.</returns>
    List<Category> List(IForumActor admin);

    /// <summary>
    /// Checks that a category belongs to the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="categoryId">The category.</param>
    /// <returns>True for a category of the board.</returns>
    bool IsBoardCategory(IForumActor admin, int categoryId);

    /// <summary>
    /// Gets the sort order of a new category (after the others).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The sort order.</returns>
    int GetNextSortOrder(IForumActor admin);

    /// <summary>
    /// Saves a category (an id of another board is not changed).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="command">The category.</param>
    /// <returns>The result: <c>MSG_CATEGORY_EXISTS</c> for a name of another category of the board.</returns>
    Task<ServiceResult> SaveAsync(IForumActor admin, SaveCategoryCommand command);

    /// <summary>
    /// Deletes a category of the board without forums.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="categoryId">The category.</param>
    /// <returns>The name of the deleted category; access denied for a category of another board,
    /// <c>MSG_NOT_DELETE</c> when it has forums.</returns>
    Task<ServiceResult<string>> DeleteAsync(IForumActor admin, int categoryId);

    /// <summary>
    /// Saves the order of all categories of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="categoryIds">The categories in their new order (all categories of the board).</param>
    /// <returns>False for another list (nothing is saved).</returns>
    Task<bool> SaveOrderAsync(IForumActor admin, IReadOnlyList<int> categoryIds);

    /// <summary>
    /// Sorts the categories of the board by name.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="ascending">True for ascending.</param>
    void SortAll(IForumActor admin, bool ascending);
}
