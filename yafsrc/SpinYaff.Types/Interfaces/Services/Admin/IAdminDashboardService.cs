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

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The admin dashboard (the Admin page): the statistics, the unapproved users and the active users.
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the board of the actor.
/// </remarks>
public interface IAdminDashboardService
{
    /// <summary>
    /// Checks if the admin can use an admin page (host admins can use all pages).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="page">The admin page.</param>
    /// <returns>If the admin can use the page.</returns>
    bool HasPageAccess(IForumActor admin, ForumPages page);

    /// <summary>
    /// Gets the users of the board that are not approved yet, the newest first.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The users.</returns>
    Task<List<User>> GetUnapprovedUsersAsync(IForumActor admin);

    /// <summary>
    /// Sends a new verification mail to a user of the board that is not approved yet (the old link is no longer
    /// valid).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <returns>Success, or access denied for another user.</returns>
    Task<ServiceResult> ResendVerificationAsync(IForumActor admin, int userId);

    /// <summary>
    /// Approves a user of the board that is not approved yet.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <returns>If the user was approved.</returns>
    Task<bool> ApproveAsync(IForumActor admin, int userId);

    /// <summary>
    /// Bans an IP address of an active user.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="mask">The IP address.</param>
    /// <returns>False when the address is banned already.</returns>
    Task<bool> BanIpAsync(IForumActor admin, string mask);

    /// <summary>
    /// Gets the statistics of the board (cached).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The statistics.</returns>
    Task<BoardStat> GetStatsAsync(IForumActor admin);

    /// <summary>
    /// Gets the size of the database in MB.
    /// </summary>
    /// <returns>The size, null when it can't be read.</returns>
    Task<int?> GetDatabaseSizeAsync();

    /// <summary>
    /// Gets a page of the active users (with the guests and the crawlers).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="pageIndex">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The active users.</returns>
    List<ActiveUser> GetActiveUsers(IForumActor admin, int pageIndex, int pageSize);

    /// <summary>
    /// Gets the IP addresses of the active users of the board with the number of their requests, the most first.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The IP addresses.</returns>
    List<StatsData> GetActiveIps(IForumActor admin);

    /// <summary>
    /// Gets the banned IP masks of the board of the admin (cached; the active users mark the banned addresses).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The trimmed masks.</returns>
    List<string> GetBannedIpMasks(IForumActor admin);
}
