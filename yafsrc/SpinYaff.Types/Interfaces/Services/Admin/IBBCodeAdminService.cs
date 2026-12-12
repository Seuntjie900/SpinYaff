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
/// The bb code extensions of the board (the BBCodes and EditBBCode admin pages).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the bb codes of the board of the
/// actor.
/// </remarks>
public interface IBBCodeAdminService
{
    /// <summary>
    /// Gets a page of the bb codes of the board (by name).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The bb codes.</returns>
    List<BBCode> ListPaged(IForumActor admin, int pageIndex, int pageSize);

    /// <summary>
    /// Gets the names of the bb codes of the default file (they can be restored).
    /// </summary>
    /// <returns>The names.</returns>
    List<string> GetDefaultNames();

    /// <summary>
    /// Gets whether the bb code belongs to the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="bbCodeId">The bb code.</param>
    /// <returns>True for a bb code of the board.</returns>
    bool IsBoardBBCode(IForumActor admin, int bbCodeId);

    /// <summary>
    /// Gets a bb code of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="bbCodeId">The bb code.</param>
    /// <returns>The bb code, or null.</returns>
    BBCode Get(IForumActor admin, int bbCodeId);

    /// <summary>
    /// Saves a bb code (an extension the forum needs keeps its name).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="command">The command.</param>
    /// <returns>The result: <c>ADMIN_BBCODE_EDIT</c> <c>MSG_NAME</c> or <c>ADMIN_REPLACEWORDS_EDIT</c>
    /// <c>MSG_REGEX_BAD</c>.</returns>
    Task<ServiceResult> SaveAsync(IForumActor admin, SaveBBCodeCommand command);

    /// <summary>
    /// Deletes a bb code of the board (not an extension the forum needs).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="bbCodeId">The bb code.</param>
    /// <returns>The result: <c>ADMIN_BBCODE</c> <c>MSG_REQUIRED</c>.</returns>
    Task<ServiceResult> DeleteAsync(IForumActor admin, int bbCodeId);

    /// <summary>
    /// Restores a bb code of the board from the default file.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="bbCodeId">The bb code.</param>
    /// <returns>The name of the bb code, or <c>ADMIN_BBCODE</c> <c>MSG_NO_DEFAULT</c>.</returns>
    Task<ServiceResult<string>> RestoreAsync(IForumActor admin, int bbCodeId);

    /// <summary>
    /// Exports bb codes of the board as XML.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="bbCodeIds">The selected bb codes (other ids are skipped).</param>
    /// <returns>The XML file, or <c>ADMIN_BBCODE</c> <c>MSG_NOTHING_SELECTED</c>.</returns>
    Task<ServiceResult<byte[]>> ExportAsync(IForumActor admin, IReadOnlyCollection<int> bbCodeIds);

    /// <summary>
    /// Gets the number of bb code extensions of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The number of bb codes.</returns>
    Task<int> CountAsync(IForumActor admin);
}
