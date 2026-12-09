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
using SpinYaff.Types.Modals;
using SpinYaff.Types.Objects;

/// <summary>
/// The custom profile fields of the board (the ProfileDefinitions admin page).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the fields of the board of the
/// actor.
/// </remarks>
public interface IProfileDefinitionAdminService
{
    /// <summary>
    /// Gets the custom profile fields of the board with the number of users that have a value of each.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The fields and the number of their users.</returns>
    Task<(List<ProfileDefinition> Definitions, Dictionary<int, int> UsageCounts)> ListAsync(IForumActor admin);

    /// <summary>
    /// Gets a custom profile field of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The field.</param>
    /// <returns>The field, or null.</returns>
    ProfileDefinition Get(IForumActor admin, int id);

    /// <summary>
    /// Deletes a custom profile field of the board with the values of the users.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The field.</param>
    /// <returns>False for a field of another board.</returns>
    Task<bool> DeleteAsync(IForumActor admin, int id);

    /// <summary>
    /// Saves a profile field of the board (the edit dialog).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="model">The profile field (an id of 0 is a new field).</param>
    /// <returns>Success, <c>ADMIN_EDIT_PROFILEDEFINITION</c> <c>NEED_NAME</c>, or not found for a field of another
    /// board.</returns>
    Task<ServiceResult> SaveAsync(IForumActor admin, EditProfileDefinitionModal model);
}
