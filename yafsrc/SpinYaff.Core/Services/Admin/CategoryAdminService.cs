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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The categories of the board (moved from the EditCategory and Forums pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class CategoryAdminService : ICategoryAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CategoryAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public CategoryAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public List<Category> List(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Category>().List(boardId: admin.BoardId);
    }

    /// <inheritdoc />
    public bool IsBoardCategory(IForumActor admin, int categoryId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Category>().Exists(x => x.ID == categoryId && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public int GetNextSortOrder(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // the highest sort order + 1 (1 without categories)
        var categories = this.GetRepository<Category>().Get(c => c.BoardID == admin.BoardId);

        return (categories.Count == 0 ? 0 : categories.Max(c => (int)c.SortOrder)) + 1;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SaveAsync(IForumActor admin, SaveCategoryCommand command)
    {
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(command);

        // the browser accepts spaces for a required field
        if (command.Name.IsNotSet())
        {
            return ServiceResult.Fail("ADMIN_EDITCATEGORY", "MSG_VALUE");
        }

        var categoryId = command.Id ?? 0;

        // the name must be unique in the board (also when an existing category is renamed)
        var category = await this.GetRepository<Category>().GetSingleAsync(
            check => check.BoardID == admin.BoardId && check.Name == command.Name && check.ID != categoryId);

        if (category != null)
        {
            return ServiceResult.Fail("ADMIN_EDITCATEGORY", "MSG_CATEGORY_EXISTS");
        }

        await this.GetRepository<Category>().SaveAsync(
            command.Id,
            command.Name,
            command.Image,
            command.SortOrder,
            new CategoryFlags { IsActive = command.IsActive },
            admin.BoardId);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> DeleteAsync(IForumActor admin, int categoryId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only categories of the board
        var category = await this.GetRepository<Category>().GetSingleAsync(
                           x => x.ID == categoryId && x.BoardID == admin.BoardId);

        if (category is null)
        {
            return ServiceResult<string>.From(ServiceResult.AccessDenied());
        }

        // a category with forums is not deleted (e.g. another admin added a forum while the list was open)
        if (await this.GetRepository<Forum>().ExistsAsync(x => x.CategoryID == categoryId))
        {
            return ServiceResult<string>.From(ServiceResult.Fail("ADMIN_FORUMS", "MSG_NOT_DELETE"));
        }

        return await this.GetRepository<Category>().DeleteByIdAsync(categoryId)
                   ? ServiceResult.Ok(category.Name)
                   : ServiceResult<string>.From(ServiceResult.Fail("ADMIN_FORUMS", "MSG_NOT_DELETE"));
    }

    /// <inheritdoc />
    public async Task<bool> SaveOrderAsync(IForumActor admin, IReadOnlyList<int> categoryIds)
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (categoryIds is null || categoryIds.Count == 0 || categoryIds.Count != categoryIds.Distinct().Count())
        {
            return false;
        }

        var categories = await this.GetRepository<Category>().GetAsync(c => c.BoardID == admin.BoardId);

        // only categories of the board, the order of all categories
        if (categoryIds.Count != categories.Count || categoryIds.Any(id => categories.TrueForAll(c => c.ID != id)))
        {
            return false;
        }

        for (var i = 0; i < categoryIds.Count; i++)
        {
            var categoryId = categoryIds[i];
            var sortOrder = (short)i;

            await this.GetRepository<Category>().UpdateOnlyAsync(
                () => new Category { SortOrder = sortOrder },
                c => c.ID == categoryId);
        }

        return true;
    }

    /// <inheritdoc />
    public void SortAll(IForumActor admin, bool ascending)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // the categories with forums (like the list of the page)
        var categories = this.GetRepository<Forum>().ListAll(admin.BoardId).Select(x => x.Item1).DistinctBy(x => x.ID)
            .ToList();

        if (ascending)
        {
            this.GetRepository<Category>().ReOrderAllAscending(categories);
        }
        else
        {
            this.GetRepository<Category>().ReOrderAllDescending(categories);
        }
    }
}
