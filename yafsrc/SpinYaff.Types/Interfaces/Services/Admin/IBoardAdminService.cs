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
/// The boards (the Boards and EditBoard admin pages of the host admin).
/// </summary>
/// <remarks>
/// Only host admins may use the methods.
/// </remarks>
public interface IBoardAdminService
{
    /// <summary>
    /// Gets the boards with their statistics and cultures.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <returns>The boards, or access denied.</returns>
    Task<ServiceResult<BoardList>> ListAsync(IForumActor host);

    /// <summary>
    /// Gets a board.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="boardId">The board.</param>
    /// <returns>The board, or null.</returns>
    Board Get(IForumActor host, int boardId);

    /// <summary>
    /// Gets the culture of a board.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="boardId">The board.</param>
    /// <returns>The culture, or null.</returns>
    string GetCulture(IForumActor host, int boardId);

    /// <summary>
    /// Deletes a board (not the board of the actor). The name of the board has to be typed in.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="boardId">The board.</param>
    /// <param name="confirmName">The typed name.</param>
    /// <returns>The name of the deleted board, not found, access denied or <c>ADMIN_BOARDS</c>
    /// <c>DELETE_NAME_MISMATCH</c>.</returns>
    Task<ServiceResult<string>> DeleteAsync(IForumActor host, int boardId, string confirmName);

    /// <summary>
    /// Saves a board, or creates a new one (with the folders of the board and the default bb codes and spam words).
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="command">The command.</param>
    /// <returns>The board, access denied, <c>ADMIN_EDITBOARD</c> <c>MSG_PASS_MATCH</c> or the error of the creation
    /// of the admin user.</returns>
    Task<ServiceResult<int>> SaveAsync(IForumActor host, SaveBoardCommand command);
}
