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
/// The roles (groups) of the board and the access of a role to the forums (the Groups and EditGroup admin pages).
/// The roles of the identity provider are kept in sync.
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the roles of the board of the
/// actor.
/// </remarks>
public interface IGroupAdminService
{
    /// <summary>
    /// Creates the missing provider roles of the roles of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>A task.</returns>
    Task SyncRolesAsync(IForumActor admin);

    /// <summary>
    /// Gets the roles of the board, their member counts and the provider roles without a role of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The roles.</returns>
    GroupList GetList(IForumActor admin);

    /// <summary>
    /// Creates a role of the board for a provider role (with the default access mask of new forums).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="name">The name of the role.</param>
    /// <returns>The new role.</returns>
    Task<int> AddAsync(IForumActor admin, string name);

    /// <summary>
    /// Deletes a provider role that is not the role of any board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="name">The name of the role.</param>
    /// <returns>False when the role is used (nothing is deleted).</returns>
    Task<bool> DeleteProviderRoleAsync(IForumActor admin, string name);

    /// <summary>
    /// Deletes a role of the board with its medals, forum access and members (not the guest and admin roles).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="groupId">The role.</param>
    /// <returns>False when the role can't be deleted (nothing is deleted).</returns>
    Task<bool> DeleteAsync(IForumActor admin, int groupId);

    /// <summary>
    /// Checks that a role belongs to the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="groupId">The role.</param>
    /// <returns>True for a role of the board.</returns>
    bool IsBoardGroup(IForumActor admin, int groupId);

    /// <summary>
    /// Gets a role of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="groupId">The role.</param>
    /// <returns>The role, or null.</returns>
    Group Get(IForumActor admin, int groupId);

    /// <summary>
    /// Gets the access masks of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The access masks.</returns>
    IList<AccessMask> GetAccessMasks(IForumActor admin);

    /// <summary>
    /// Gets the access of a role to the forums.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="groupId">The role.</param>
    /// <returns>The forums with the access mask of the role.</returns>
    List<(int ForumID, string ForumName, int? ParentID, int AccessMaskID)> GetForumAccess(IForumActor admin, int groupId);

    /// <summary>
    /// Gets the access of a role to the forums as a tree: the categories and their forums in their order, with the
    /// depth of a sub forum.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="forumAccess">The access of the role (<see cref="GetForumAccess"/>).</param>
    /// <returns>The categories with the forums.</returns>
    List<(string Category, List<(int ForumID, string ForumName, int Depth, int AccessMaskID)> Forums)> GetForumAccessTree(
        IForumActor admin,
        List<(int ForumID, string ForumName, int? ParentID, int AccessMaskID)> forumAccess);

    /// <summary>
    /// Saves a role with its access to the forums, and renames or creates the provider role.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="command">The role.</param>
    /// <returns>The role; <c>MSG_LAST_ADMIN</c> when the last admin role would lose the admin flag,
    /// <c>MSG_GROUP_EXISTS</c> for a name of another role of the board.</returns>
    Task<ServiceResult<int>> SaveAsync(IForumActor admin, SaveGroupCommand command);

    /// <summary>
    /// Sets the access mask of a role of the board in a forum of the board (the access list of the edit page).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="groupId">The role.</param>
    /// <param name="forumId">The forum.</param>
    /// <param name="accessMaskId">The access mask.</param>
    /// <returns>False for a role, mask or forum of another board.</returns>
    Task<bool> SetForumAccessAsync(IForumActor admin, int groupId, int forumId, int accessMaskId);
}
