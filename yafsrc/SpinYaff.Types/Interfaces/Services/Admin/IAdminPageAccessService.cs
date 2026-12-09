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
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The admin pages that are granted to the admins of the board (the PageAccessList and PageAccessEdit pages of the
/// host admin). The pages of the host admin are never granted.
/// </summary>
public interface IAdminPageAccessService
{
    /// <summary>
    /// Gets the admins of the board (without host admins) and the number of pages granted to them.
    /// </summary>
    /// <param name="admin">The host admin.</param>
    /// <returns>The admins.</returns>
    Task<AdminPageAccessOverview> GetOverviewAsync(IForumActor admin);

    /// <summary>
    /// Gets all admin pages (without the pages of the host admin) with the access of the user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The pages (in the order of the enumeration).</returns>
    List<AdminPageUserAccess> GetAccess(int userId);

    /// <summary>
    /// Saves the access of a user (the admin index is always granted).
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="access">The pages with the access (sent by the client).</param>
    void SetAccess(int userId, IEnumerable<AdminPageUserAccess> access);

    /// <summary>
    /// Grants the pages to a user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="pageNames">The pages (sent by the client).</param>
    void GrantAll(int userId, IEnumerable<string> pageNames);

    /// <summary>
    /// Revokes the pages of a user (not the admin index).
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="pageNames">The pages (sent by the client).</param>
    void RevokeAll(int userId, IEnumerable<string> pageNames);

    /// <summary>
    /// The admin pages granted to a group (its admins may use them).
    /// </summary>
    /// <param name="groupId">The group.</param>
    /// <returns>The names of the pages.</returns>
    List<string> GetGroupAccess(int groupId);

    /// <summary>
    /// Grants an admin page to a group or revokes it (the pages of the host admin can't be granted). The name of a
    /// custom page is its key (e.g. <c>Content/Review</c>).
    /// </summary>
    /// <param name="groupId">The group.</param>
    /// <param name="pageName">The name of the page.</param>
    /// <param name="granted">Grants the page, else revokes it.</param>
    void SetGroupAccess(int groupId, string pageName, bool granted);
}
