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
/// The access masks of the board (the AccessMasks and EditAccessMask admin pages).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages (it can be given to users that are not admins); the
/// methods only work on the access masks of the board of the actor.
/// </remarks>
public interface IAccessMaskAdminService
{
    /// <summary>
    /// Gets the access masks of the board with their usage.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The access masks.</returns>
    Task<AccessMaskList> ListAsync(IForumActor admin);

    /// <summary>
    /// Checks that an access mask belongs to the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="accessMaskId">The access mask.</param>
    /// <returns>True for an access mask of the board.</returns>
    bool IsBoardAccessMask(IForumActor admin, int accessMaskId);

    /// <summary>
    /// Gets an access mask of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="accessMaskId">The access mask.</param>
    /// <returns>The access mask, or null.</returns>
    Task<AccessMask> GetAsync(IForumActor admin, int accessMaskId);

    /// <summary>
    /// Gets the sort order of a new access mask (after the others).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The sort order.</returns>
    Task<short> GetNextSortOrderAsync(IForumActor admin);

    /// <summary>
    /// Saves an access mask (an id of another board is not changed).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="command">The access mask.</param>
    /// <returns>A task.</returns>
    Task SaveAsync(IForumActor admin, SaveAccessMaskCommand command);

    /// <summary>
    /// Deletes an access mask of the board that is not used.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="accessMaskId">The access mask.</param>
    /// <returns>The result: access denied for a mask of another board, <c>MSG_NOT_DELETE</c> for a used mask.</returns>
    Task<ServiceResult> DeleteAsync(IForumActor admin, int accessMaskId);
}
