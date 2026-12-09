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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Configuration;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Saves the settings of a board (the Settings admin page).
/// </summary>
/// <remarks>
/// In SpinYaff.Core, not SpinYaff.Types: the settings are <see cref="BoardSettings"/> (SpinYaff.Configuration).
/// </remarks>
/// <param name="Name">The name of the board.</param>
/// <param name="Description">The description of the board.</param>
/// <param name="Culture">The culture (the language file is the file of the culture).</param>
/// <param name="DigestSendEveryXHours">The hours between the digests.</param>
/// <param name="Apply">Sets the other settings (the fields of the page).</param>
public record SaveBoardSettingsCommand(
    string Name,
    string Description,
    string Culture,
    int DigestSendEveryXHours,
    Action<BoardSettings> Apply);

/// <summary>
/// The settings of a board (the Settings admin page).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the board of the actor.
/// </remarks>
public interface ISettingsAdminService
{
    /// <summary>
    /// Gets the board of the admin.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The board.</returns>
    Task<Board> GetBoardAsync(IForumActor admin);

    /// <summary>
    /// Gets the access masks of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The access masks.</returns>
    Task<List<AccessMask>> GetAccessMasksAsync(IForumActor admin);

    /// <summary>
    /// Gets the access mask of new forums: the mask of the setting when it is a mask of the board, else the member
    /// mask of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="defaultMaskId">The access mask of the setting.</param>
    /// <returns>The access mask id, 0 if the board has no masks.</returns>
    int GetDefaultForumAccessMaskId(IForumActor admin, int defaultMaskId);

    /// <summary>
    /// Saves the name, the culture and the settings of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="command">The settings.</param>
    /// <returns>Success, <c>ADMIN_EDITBOARD</c> <c>MSG_NAME_BOARD</c> or <c>ADMIN_BOARDSETTINGS</c>
    /// <c>MSG_DIGEST_HOURS</c> as danger.</returns>
    ServiceResult Save(IForumActor admin, SaveBoardSettingsCommand command);
}
