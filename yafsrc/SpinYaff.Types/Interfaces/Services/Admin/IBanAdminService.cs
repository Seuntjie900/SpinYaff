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
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The ban lists of the board: IP addresses, names, emails, user agents and countries (the Banned* admin pages).
/// </summary>
/// <remarks>
/// The type parameter is one of <see cref="BannedIP"/>, <see cref="BannedName"/>, <see cref="BannedEmail"/>,
/// <see cref="BannedUserAgent"/> or <see cref="BannedCountry"/>. The access to the admin pages is checked by the
/// pages; the methods only work on the bans of the board of the actor.
/// </remarks>
public interface IBanAdminService
{
    /// <summary>
    /// Gets a page of the bans of the board.
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="admin">The admin.</param>
    /// <param name="search">The text the mask contains, or null for all bans.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The bans of the page and the number of bans that match.</returns>
    PagedItems<T> GetPaged<T>(IForumActor admin, string search, int pageIndex, int pageSize)
        where T : class, IEntity, IHaveID, IHaveBoardID, new();

    /// <summary>
    /// Gets a ban of the board.
    /// </summary>
    /// <typeparam name="T">The type of the ban.</typeparam>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The ban.</param>
    /// <returns>The ban, or null.</returns>
    T Get<T>(IForumActor admin, int id)
        where T : class, IEntity, IHaveID, IHaveBoardID, new();

    /// <summary>
    /// Gets the masks of the board that match a value (IP masks match an address, the others a name, email or
    /// user agent).
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="admin">The admin.</param>
    /// <param name="value">The tested value.</param>
    /// <returns>The matching masks.</returns>
    List<string> Test<T>(IForumActor admin, string value)
        where T : class, IEntity, IHaveID, IHaveBoardID, new();

    /// <summary>
    /// Exports the masks of the board as a text file (one mask per line).
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="admin">The admin.</param>
    /// <returns>The file.</returns>
    Task<byte[]> ExportAsync<T>(IForumActor admin)
        where T : class, IEntity, IHaveID, IHaveBoardID, new();

    /// <summary>
    /// Deletes a ban of the board (a lifted IP ban is logged when the board logs them).
    /// </summary>
    /// <typeparam name="T">The type of the ban.</typeparam>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The ban.</param>
    /// <returns>The mask of the deleted ban, or null for a ban of another board.</returns>
    Task<string> DeleteAsync<T>(IForumActor admin, int id)
        where T : class, IEntity, IHaveID, IHaveBoardID, new();

    /// <summary>
    /// Imports the most recent IP addresses of the blacklist of AbuseIPDB.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The number of imported addresses, or <c>ADMIN_BANNEDIP</c> <c>MSG_BLACKLIST_FAILED</c>.</returns>
    Task<ServiceResult<int>> ImportAbuseIpDbBlackListAsync(IForumActor admin);

    /// <summary>
    /// Saves a ban (the edit dialogs; a saved IP ban is logged when the board logs them).
    /// </summary>
    /// <typeparam name="T">The type of the ban.</typeparam>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The ban, null for a new ban.</param>
    /// <param name="mask">The mask (the country of a country ban).</param>
    /// <param name="reason">The reason (IP, email and name bans).</param>
    /// <returns>False when the mask is banned already.</returns>
    bool Save<T>(IForumActor admin, int? id, string mask, string reason)
        where T : class, IEntity, IHaveID, IHaveBoardID, new();
}
