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

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The access check (Admin > Users and Roles > Access Check, upstream YAF.NET fb6eb5659d): what a member or the
/// members of a role can do in every forum of the board, and why.
/// </summary>
public interface IAccessCheckService
{
    /// <summary>
    /// Explains the permissions of a member of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The member.</param>
    /// <returns>The explanation, or <see langword="null"/> if the member is not a member of the board.</returns>
    AccessExplanation ForUser(IForumActor admin, int userId);

    /// <summary>
    /// Explains the permissions of a role of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="groupId">The role.</param>
    /// <returns>The explanation, or <see langword="null"/> if the role is not a role of the board.</returns>
    AccessExplanation ForGroup(IForumActor admin, int groupId);

    /// <summary>
    /// Finds a member of the board by the name or the display name.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="name">The name.</param>
    /// <returns>The id of the member, or <see langword="null"/>.</returns>
    int? FindUser(IForumActor admin, string name);

    /// <summary>
    /// Gets the roles of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The roles in their order.</returns>
    List<Group> GetGroups(IForumActor admin);
}
