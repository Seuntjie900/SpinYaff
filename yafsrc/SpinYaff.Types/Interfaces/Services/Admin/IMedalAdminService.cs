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

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The medals of the board and their awards (the Medals and EditMedal admin pages).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the medals of the board of the
/// actor.
/// </remarks>
public interface IMedalAdminService
{
    /// <summary>
    /// Gets the medals of the board with the number of their users and roles.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The medals.</returns>
    MedalList List(IForumActor admin);

    /// <summary>
    /// Gets whether the medal belongs to the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="medalId">The medal.</param>
    /// <returns>True for a medal of the board.</returns>
    bool IsBoardMedal(IForumActor admin, int medalId);

    /// <summary>
    /// Gets a medal of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="medalId">The medal.</param>
    /// <returns>The medal, or null.</returns>
    Medal Get(IForumActor admin, int medalId);

    /// <summary>
    /// Gets the categories of the medals of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The categories in their order.</returns>
    List<string> GetCategories(IForumActor admin);

    /// <summary>
    /// Gets the roles of the board (the roles that can get a medal).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The roles.</returns>
    List<Group> GetGroups(IForumActor admin);

    /// <summary>
    /// Gets the users that have a medal of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="medalId">The medal.</param>
    /// <returns>The awards.</returns>
    List<Tuple<Medal, UserMedal, User>> GetUserAwards(IForumActor admin, int medalId);

    /// <summary>
    /// Gets the roles that have a medal of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="medalId">The medal.</param>
    /// <returns>The awards.</returns>
    List<Tuple<Medal, GroupMedal, Group>> GetGroupAwards(IForumActor admin, int medalId);

    /// <summary>
    /// Gets the award of a medal of the board to a user.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <param name="medalId">The medal.</param>
    /// <returns>The award, or null.</returns>
    Tuple<Medal, UserMedal, User> GetUserAward(IForumActor admin, int userId, int medalId);

    /// <summary>
    /// Gets the award of a medal of the board to a role.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="groupId">The role.</param>
    /// <param name="medalId">The medal.</param>
    /// <returns>The award, or null.</returns>
    Tuple<Medal, GroupMedal, Group> GetGroupAward(IForumActor admin, int groupId, int medalId);

    /// <summary>
    /// Saves a medal.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="command">The command.</param>
    /// <returns>The result: <c>ADMIN_EDITMEDAL</c> <c>MSG_NAME</c> or <c>MSG_IMAGE</c>.</returns>
    ServiceResult Save(IForumActor admin, SaveMedalCommand command);

    /// <summary>
    /// Deletes a medal of the board with its awards.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="medalId">The medal.</param>
    /// <returns>False for a medal of another board.</returns>
    bool Delete(IForumActor admin, int medalId);

    /// <summary>
    /// Removes the medal of the board from a user.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="medalId">The medal.</param>
    /// <param name="userId">The user.</param>
    /// <returns>False for a medal of another board.</returns>
    Task<bool> RemoveUserAsync(IForumActor admin, int medalId, int userId);

    /// <summary>
    /// Removes the medal of the board from a role.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="medalId">The medal.</param>
    /// <param name="groupId">The role.</param>
    /// <returns>False for a medal of another board.</returns>
    Task<bool> RemoveGroupAsync(IForumActor admin, int medalId, int groupId);

    /// <summary>
    /// Awards a medal of the board to a user of the board, or updates the award (the edit dialog). A new award is
    /// mailed to the user when the board mails medal awards.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="model">The award.</param>
    /// <returns>Success, <c>ADMIN_EDITMEDAL</c> <c>MSG_VALID_USER</c> without a user, or not found for a medal
    /// or user of another board.</returns>
    Task<ServiceResult> SaveUserAwardAsync(IForumActor admin, UserMedalEditModal model);

    /// <summary>
    /// Awards a medal of the board to a role of the board, or updates the award (the edit dialog).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="model">The award.</param>
    /// <returns>Success, or not found for a medal or role of another board.</returns>
    ServiceResult SaveGroupAward(IForumActor admin, GroupMedalEditModal model);
}
