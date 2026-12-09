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

namespace SpinYaff.Types.Pages;

using System.Collections.Generic;

using SpinYaff.Types.Constants;

/// <summary>
/// All pages the forum knows: its own pages and the custom pages of extensions and websites.
/// </summary>
public interface IPageRegistry
{
    /// <summary>
    /// Gets all pages.
    /// </summary>
    IReadOnlyCollection<PageDescriptor> All { get; }

    /// <summary>
    /// Gets a page by key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The page.</returns>
    /// <exception cref="KeyNotFoundException">The page is unknown.</exception>
    PageDescriptor Get(PageKey key);

    /// <summary>
    /// Gets a page of the forum.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <returns>The page.</returns>
    /// <exception cref="KeyNotFoundException">The page is <see cref="ForumPages.Custom"/>.</exception>
    PageDescriptor Get(ForumPages page);

    /// <summary>
    /// Gets a page by key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="descriptor">The page.</param>
    /// <returns>If the page is known.</returns>
    bool TryGet(PageKey key, out PageDescriptor descriptor);

    /// <summary>
    /// Gets a page by its path (the view engine path of the routed page, e.g. <c>/Admin/Users</c>).
    /// </summary>
    /// <param name="viewEnginePath">The path.</param>
    /// <param name="descriptor">The page.</param>
    /// <returns>If the page is known.</returns>
    bool TryGetByPath(string viewEnginePath, out PageDescriptor descriptor);
}
