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

using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Pages;

/// <summary>
/// An entry of a menu of the forum: a link to a page (also a custom page).
/// </summary>
/// <param name="Menu">The menu.</param>
/// <param name="Section">The section (a sub menu, see <see cref="NavSection"/>), empty for an entry of the menu itself.</param>
/// <param name="Order">The order in the menu or the section.</param>
/// <param name="Page">The page of the link.</param>
/// <param name="TextPage">The localization page of the text.</param>
/// <param name="TextTag">The localization tag of the text.</param>
/// <param name="Icon">The Font Awesome icon (without <c>fa-</c>).</param>
public sealed record NavItem(
    NavMenu Menu,
    string Section,
    int Order,
    PageKey Page,
    string TextPage,
    string TextTag,
    string Icon)
{
    /// <summary>
    /// Gets the route values of the link.
    /// </summary>
    public object RouteValues { get; init; }

    /// <summary>
    /// Gets the authorization policy the user must meet to see the entry.
    /// </summary>
    public string Policy { get; init; }

    /// <summary>
    /// Gets the other pages on which the entry is active (e.g. the edit page of a list).
    /// </summary>
    public PageKey[] ActiveFor { get; init; } = [];

    /// <summary>
    /// Gets the count of the badge (e.g. new items), nothing when null or 0.
    /// </summary>
    public System.Func<ICurrentForumUser, int?> Badge { get; init; }

    /// <summary>
    /// Gets the condition of the entry for the user (e.g. a board setting), shown when null.
    /// </summary>
    public System.Func<ICurrentForumUser, bool> Visible { get; init; }

    /// <summary>
    /// Gets an extra CSS class of the link.
    /// </summary>
    public string CssClass { get; init; }

    /// <summary>
    /// Gets a value indicating whether the entry is active on its own page (else only on the pages of
    /// <see cref="ActiveFor"/>, e.g. a link to a tab of a page).
    /// </summary>
    public bool ActiveOnPage { get; init; } = true;

    /// <summary>
    /// Gets the fixed text (instead of the localization), e.g. of a debug entry.
    /// </summary>
    public string Text { get; init; }

    /// <summary>
    /// Checks if the entry is active on a page.
    /// </summary>
    /// <param name="current">The current page.</param>
    /// <returns>True if active.</returns>
    public bool IsActiveOn(PageKey current) => (this.ActiveOnPage && this.Page == current) || System.Array.IndexOf(this.ActiveFor ?? [], current) >= 0;
}
