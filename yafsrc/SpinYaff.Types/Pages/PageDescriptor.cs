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

using SpinYaff.Types.Constants;

/// <summary>
/// Describes a page: its identity, security and place in the forum. Every page of the forum has one, and a custom page
/// registers one (<see cref="ForumPageDescriptorAttribute"/> or an <see cref="IPageDescriptorProvider"/>).
/// </summary>
public sealed class PageDescriptor
{
    /// <summary>
    /// Gets the key of the page.
    /// </summary>
    public PageKey Key { get; init; }

    /// <summary>
    /// Gets the value of the page in <see cref="ForumPages"/>, <see cref="ForumPages.Custom"/> for a custom page.
    /// </summary>
    public ForumPages BuiltIn { get; init; } = ForumPages.Custom;

    /// <summary>
    /// Gets the area of the page: null is the area of the forum, an empty string the root of the application.
    /// </summary>
    public string Area { get; init; }

    /// <summary>
    /// Gets the page of the language resources with the texts of the page (the <c>TITLE</c>...).
    /// </summary>
    public string TranslationPage { get; init; }

    /// <summary>
    /// Gets the segment of the short route of the page (e.g. <c>topic</c>), or null.
    /// </summary>
    public string ShortRouteSegment { get; init; }

    /// <summary>
    /// Gets the security of the page.
    /// </summary>
    public PageSecurity Security { get; init; } = PageSecurity.Default;

    /// <summary>
    /// Gets the kind of page.
    /// </summary>
    public PageKind Kind { get; init; }

    /// <summary>
    /// Gets the tag of the text that the active users list shows for the page, or null: of the page <c>ACTIVELOCATION</c>
    /// for a page of the forum, of the <see cref="TranslationPage"/> for a custom page (without a tag it shows its title).
    /// </summary>
    public string LocationTextTag { get; init; }

    /// <summary>
    /// Gets the name of the module (extension) of the page, null for the pages of the forum.
    /// </summary>
    public string ModuleName { get; init; }

    /// <summary>
    /// Gets a value indicating whether the page is in the admin section (<see cref="PageKind.Admin"/> or
    /// <see cref="PageKind.HostAdmin"/>): it gets the admin layout.
    /// </summary>
    public bool IsAdminPage => this.Kind is PageKind.Admin or PageKind.HostAdmin;

    /// <summary>
    /// Gets a value indicating whether the page is a page of the forum.
    /// </summary>
    public bool IsBuiltIn => this.BuiltIn != ForumPages.Custom;

    /// <inheritdoc />
    public override string ToString()
    {
        return this.ModuleName is null ? this.Key.Value : $"{this.Key.Value} ({this.ModuleName})";
    }
}
