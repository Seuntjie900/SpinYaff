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

using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The ranks of the board (the Ranks and EditRank admin pages).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the ranks of the board of the
/// actor.
/// </remarks>
public interface IRankAdminService
{
    /// <summary>
    /// Gets the ranks of the board with the number of their users.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The ranks.</returns>
    Task<RankList> ListAsync(IForumActor admin);

    /// <summary>
    /// Gets whether the rank belongs to the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="rankId">The rank.</param>
    /// <returns>True for a rank of the board.</returns>
    bool IsBoardRank(IForumActor admin, int rankId);

    /// <summary>
    /// Gets a rank of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="rankId">The rank.</param>
    /// <returns>The rank, or null.</returns>
    Rank Get(IForumActor admin, int rankId);

    /// <summary>
    /// Gets the name of the start rank of the board, if it is another rank.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="rankId">The edited rank (0 for a new rank).</param>
    /// <returns>The name, or null.</returns>
    string GetOtherStartRankName(IForumActor admin, int rankId);

    /// <summary>
    /// Saves a rank.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="command">The command.</param>
    /// <returns>The result: <c>ADMIN_EDITRANK</c> <c>NEED_NAME</c>, <c>MSG_RANK_EXISTS</c> or <c>MSG_START_RANK</c>
    /// (the start rank keeps its flag).</returns>
    Task<ServiceResult> SaveAsync(IForumActor admin, SaveRankCommand command);

    /// <summary>
    /// Deletes a rank (not a rank with users, not the start rank).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="rankId">The rank.</param>
    /// <returns>The result: <c>ADMIN_RANKS</c> <c>MSG_NOT_DELETE</c> or <c>MSG_START_RANK</c>.</returns>
    Task<ServiceResult> DeleteAsync(IForumActor admin, int rankId);
}
