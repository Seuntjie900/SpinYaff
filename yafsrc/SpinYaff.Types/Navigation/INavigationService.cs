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

namespace SpinYaff.Types.Navigation;

using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// The menus of the forum: the entries of all contributors that the user may see, in their order. A site layout can
/// render the same entries (e.g. the forum as a part of the site navigation).
/// </summary>
public interface INavigationService
{
    /// <summary>
    /// The entries of a menu the user of the request may see (its condition, its policy and the security of its
    /// page: e.g. the access of an admin to an admin page), sorted by their order.
    /// </summary>
    /// <param name="menu">The menu.</param>
    /// <returns>The entries.</returns>
    Task<IReadOnlyList<NavItem>> GetMenuAsync(NavMenu menu);

    /// <summary>
    /// The sections of a menu, sorted by their order.
    /// </summary>
    /// <param name="menu">The menu.</param>
    /// <returns>The sections.</returns>
    IReadOnlyList<NavSection> GetSections(NavMenu menu);

    /// <summary>
    /// Checks if the entry is active on the current page.
    /// </summary>
    /// <param name="item">The entry.</param>
    /// <returns>True if active.</returns>
    bool IsActive(NavItem item);

    /// <summary>
    /// Checks if a section is active on the current page: one of its entries is (also an entry the user can not see).
    /// </summary>
    /// <param name="section">The section.</param>
    /// <returns>True if active.</returns>
    bool IsActive(NavSection section);
}
