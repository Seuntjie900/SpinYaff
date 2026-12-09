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
/// The security of a page, as data: the security rules of the forum read it before the page runs.
/// </summary>
public sealed class PageSecurity
{
    /// <summary>
    /// Gets the security of a page everyone can open.
    /// </summary>
    public static PageSecurity Default => new();

    /// <summary>
    /// Gets who can open the page.
    /// </summary>
    public PageAudience Audience { get; init; }

    /// <summary>
    /// Gets a value indicating whether the page needs a login when the board requires one (<c>RequireLogin</c>).
    /// </summary>
    public bool IsProtected { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether the page is an account page (login, register...): it skips the security checks.
    /// </summary>
    public bool IsAccountPage { get; init; }

    /// <summary>
    /// Gets a value indicating whether the page is not available when the host application manages the accounts.
    /// </summary>
    public bool HostManagedAccountsBlock { get; init; }

    /// <summary>
    /// Gets a value indicating whether the access to the admin page can be granted to an admin (admin pages except the
    /// admin index and the host admin pages).
    /// </summary>
    public bool AdminPageAccessGrantable { get; init; }

    /// <summary>
    /// Gets the names of the groups (roles) of the forum, the user must be in one of them. Null or empty: no group needed.
    /// </summary>
    public string[] RequiredRoles { get; init; }

    /// <summary>
    /// Gets the name of the authorization policy the user must meet, or null.
    /// </summary>
    public string Policy { get; init; }

    /// <summary>
    /// Gets the name of the board setting (an <c>int</c> property of the board settings holding a
    /// <see cref="ViewPermissions"/> value, e.g. <c>MembersListViewPermissions</c>) that says who can see the page, or null.
    /// </summary>
    public string ViewPermissionSetting { get; init; }

    /// <summary>
    /// Gets the right the user needs in the forum of the page (the forum, topic or message in the route or query), or null.
    /// </summary>
    public ForumRight? RequiredForumRight { get; init; }
}
