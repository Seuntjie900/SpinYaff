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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;

/// <summary>
/// The data operations of <see cref="Category"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface ICategoryStore
{
    /// <summary>
    /// Gets the highest sort order.
    /// </summary>
    /// <returns>Returns the highest sort order.</returns>
    int GetHighestSortOrder();

    /// <summary>
    /// List Categories
    /// </summary>
    /// <param name="categoryId">
    /// The category id.
    /// </param>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    List<Category> List(int? categoryId = null, int? boardId = null);

    /// <summary>
    /// Save a Category
    /// </summary>
    /// <param name="categoryId">
    /// The category id.
    /// </param>
    /// <param name="name">
    /// The name.
    /// </param>
    /// <param name="categoryImage">
    /// The category image.
    /// </param>
    /// <param name="sortOrder">
    /// The sort order.
    /// </param>
    /// <param name="flags">
    /// The Category Flags
    /// </param>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <returns>
    /// Returns the Category ID of the Updated or new Category
    /// </returns>
    Task<int> SaveAsync(int? categoryId, string name, string categoryImage, short sortOrder, CategoryFlags flags, int? boardId = null);

    /// <summary>
    /// Re-Order all Categories  By Name Ascending
    /// </summary>
    /// <param name="categories">
    /// The categories to be sorted.
    /// </param>
    void ReOrderAllAscending(List<Category> categories);

    /// <summary>
    /// Re-Order all Categories By Name Descending
    /// </summary>
    /// <param name="categories">
    /// The categories to be sorted.
    /// </param>
    void ReOrderAllDescending(List<Category> categories);
}
