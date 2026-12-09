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
using System.ComponentModel;
using System.Threading.Tasks;

using SpinYaff.Types.InputModels;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The test data generator (the TestData admin page, host admins only).
/// </summary>
/// <remarks>All methods throw <see cref="System.UnauthorizedAccessException"/> for other users.</remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface ITestDataService
{
    /// <summary>
    /// Gets the categories (of all boards).
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The categories.</returns>
    List<Category> GetCategories(IForumActor host);

    /// <summary>
    /// Gets the access masks of the board of the host admin.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The access masks.</returns>
    Task<List<AccessMask>> GetAccessMasksAsync(IForumActor host);

    /// <summary>
    /// Gets the boards.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The boards.</returns>
    Task<List<Board>> GetBoardsAsync(IForumActor host);

    /// <summary>
    /// Gets the forums of a category.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="categoryId">The category.</param>
    /// <returns>The forums.</returns>
    List<ForumSorted> GetForums(IForumActor host, int categoryId);

    /// <summary>
    /// Gets the first 100 topics of a forum.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>The topics.</returns>
    List<PagedTopic> GetTopics(IForumActor host, int forumId);

    /// <summary>
    /// Creates the test data (users, boards, categories, forums, topics, posts and private messages) and logs the
    /// report.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="input">The numbers and the texts of the page.</param>
    /// <returns>The report and the notices.</returns>
    Task<TestDataReport> CreateAsync(IForumActor host, TestDataInputModel input);
}
