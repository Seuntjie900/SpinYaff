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

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="ICategoryStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteCategoryStore : ICategoryStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<Category> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteCategoryStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteCategoryStore(IRepository<Category> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public int GetHighestSortOrder()
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Category>();

        expression.Where(x => x.BoardID == repository.BoardID)
            .Select(c => Sql.Max(c.SortOrder));

        return repository.DbAccess.Execute(
            db => db.Connection.Scalar<int>(expression));
    }

    /// <inheritdoc />
    public List<Category> List(int? categoryId = null, int? boardId = null)
    {
        return categoryId.HasValue
            ? [.. repository.Get(
                category => category.BoardID == (boardId ?? repository.BoardID)
                            && category.ID == categoryId.Value).OrderBy(o => o.SortOrder)]
            : [.. repository.Get(category => category.BoardID == (boardId ?? repository.BoardID))
                .OrderBy(o => o.SortOrder).ThenBy(o => o.Name)];
    }

    /// <inheritdoc />
    public async Task<int> SaveAsync(int? categoryId, string name, string categoryImage, short sortOrder, CategoryFlags flags, int? boardId = null)
    {
        // an id of another board is not changed
        var saveBoardId = boardId ?? repository.BoardID;

        if (categoryId is > 0 && !await repository.ExistsAsync(x => x.ID == categoryId && x.BoardID == saveBoardId))
        {
            return 0;
        }

        return await repository.UpsertAsync(
            new Category
            {
                BoardID = saveBoardId,
                ID = categoryId ?? 0,
                Name = name,
                SortOrder = sortOrder,
                CategoryImage = categoryImage,
                Flags = flags.BitValue
            });
    }

    /// <inheritdoc />
    public void ReOrderAllAscending(List<Category> categories)
    {
        short sortOrder = 0;

        categories.OrderBy(x => x.Name).ForEach(
            category =>
            {
                category.SortOrder = sortOrder;

                repository.Update(category);

                sortOrder++;
            });
    }

    /// <inheritdoc />
    public void ReOrderAllDescending(List<Category> categories)
    {
        short sortOrder = 0;

        categories.OrderByDescending(x => x.Name).ForEach(
            category =>
            {
                category.SortOrder = sortOrder;

                repository.Update(category);

                sortOrder++;
            });
    }
}
