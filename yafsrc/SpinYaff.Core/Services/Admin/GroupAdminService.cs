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
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The roles (groups) of the board (moved from the Groups and EditGroup pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class GroupAdminService : IGroupAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GroupAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public GroupAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public Task SyncRolesAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.Get<IAspNetRolesHelper>().SyncRolesAsync(admin.BoardId);
    }

    /// <inheritdoc />
    public GroupList GetList(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // list roles of this board
        var groups = this.GetRepository<Group>().List(boardId: admin.BoardId);

        // the members of the groups (linked to the users filtered by the group)
        var memberCounts = groups.ToDictionary(
            g => g.ID,
            g => (int)this.GetRepository<UserGroup>().Count(x => x.GroupID == g.ID));

        // the provider roles without a role of this board
        var unlinked = this.Get<IAspNetRolesHelper>().GetAllRoles().Where(
            role => groups.All(g => !string.Equals(g.Name, role, StringComparison.CurrentCultureIgnoreCase))).ToList();

        return new GroupList(groups, memberCounts, unlinked);
    }

    /// <inheritdoc />
    public Task<int> AddAsync(IForumActor admin, string name)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // the default access mask of new forums (the id 1 was "Admin Access" with moderator rights on the
        // first board, and a mask of another board on the other boards)
        var accessMaskId = this.GetRepository<AccessMask>()
            .GetDefaultForumAccessMaskId(this.Get<BoardSettings>().ForumDefaultAccessMask);

        return this.GetRepository<Group>().SaveAsync(
            null,
            admin.BoardId,
            name,
            new GroupFlags(),
            accessMaskId,
            null,
            100,
            null,
            0,
            null,
            0,
            0);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteProviderRoleAsync(IForumActor admin, string name)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // the roles are shared by all boards: only a role that is not the group of any board can be deleted
        // (the list only contains the roles without a group of this board)
        var usedByGroup = name.IsNotSet() || (await this.GetRepository<Group>().GetAsync(_ => true))
                              .Exists(g => string.Equals(g.Name, name, StringComparison.CurrentCultureIgnoreCase));

        if (usedByGroup)
        {
            return false;
        }

        await this.Get<IAspNetRolesHelper>().DeleteRoleAsync(name);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(IForumActor admin, int groupId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var group = await this.GetRepository<Group>().GetByIdAsync(groupId);

        // only groups of the board, the guest group and the administrators group can't be deleted (the list has no
        // delete button for them, without the administrators group the board has no admins)
        if (group is null || group.BoardID != admin.BoardId || group.GroupFlags.IsGuest || group.GroupFlags.IsAdmin)
        {
            return false;
        }

        await this.GetRepository<GroupMedal>().DeleteAsync(g => g.GroupID == groupId);
        await this.GetRepository<GroupPageAccess>().DeleteAsync(g => g.GroupID == groupId);
        await this.GetRepository<ForumAccess>().DeleteAsync(g => g.GroupID == groupId);
        await this.GetRepository<UserGroup>().DeleteAsync(g => g.GroupID == groupId);
        await this.GetRepository<Group>().DeleteAsync(g => g.ID == groupId);

        // the members lose the style of the group
        if (group.Style.IsSet())
        {
            await this.Get<IRaiseEventAsync>().RaiseAsync(new UpdateUserStylesEvent(admin.BoardId));
        }

        return true;
    }

    /// <inheritdoc />
    public bool IsBoardGroup(IForumActor admin, int groupId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Group>().Exists(x => x.ID == groupId && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public Group Get(IForumActor admin, int groupId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var group = this.GetRepository<Group>().GetById(groupId);

        return group?.BoardID == admin.BoardId ? group : null;
    }

    /// <inheritdoc />
    public IList<AccessMask> GetAccessMasks(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<AccessMask>().GetByBoardId(admin.BoardId);
    }

    /// <inheritdoc />
    public List<(int ForumID, string ForumName, int? ParentID, int AccessMaskID)> GetForumAccess(IForumActor admin, int groupId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.IsBoardGroup(admin, groupId) ? this.GetRepository<ForumAccess>().ListByGroups(groupId) : [];
    }

    /// <inheritdoc />
    public List<(string Category, List<(int ForumID, string ForumName, int Depth, int AccessMaskID)> Forums)> GetForumAccessTree(
        IForumActor admin,
        List<(int ForumID, string ForumName, int? ParentID, int AccessMaskID)> forumAccess)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var masks = (forumAccess ?? []).DistinctBy(x => x.ForumID).ToDictionary(x => x.ForumID, x => x.AccessMaskID);

        // the categories and forums of the board in their order (the access masks only of the active categories)
        var forums = this.GetRepository<Forum>().ListAll(admin.BoardId)
            .Where(x => x.Item2 is { ID: > 0 } && masks.ContainsKey(x.Item2.ID)).ToList();

        var tree = new List<(string Category, List<(int ForumID, string ForumName, int Depth, int AccessMaskID)> Forums)>();

        foreach (var category in forums.GroupBy(x => x.Item1.ID))
        {
            var categoryForums = category.Select(x => x.Item2).ToList();
            var ids = categoryForums.Select(f => f.ID).ToHashSet();
            var rows = new List<(int ForumID, string ForumName, int Depth, int AccessMaskID)>();

            void AddForums(IEnumerable<Forum> children, int depth)
            {
                foreach (var forum in children)
                {
                    rows.Add((forum.ID, forum.Name, depth, masks[forum.ID]));

                    // a forum can't be its own parent (no endless loop with broken data)
                    if (depth < 20)
                    {
                        AddForums(categoryForums.Where(f => f.ParentID == forum.ID && f.ID != forum.ID), depth + 1);
                    }
                }
            }

            // the forums without a parent in the category are the roots
            AddForums(categoryForums.Where(f => f.ParentID is null || !ids.Contains(f.ParentID.Value)), 0);

            tree.Add((category.First().Item1.Name, rows));
        }

        return tree;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> SaveAsync(IForumActor admin, SaveGroupCommand command)
    {
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(command);

        var roleId = command.Id is > 0 ? command.Id : null;
        var roleName = command.Name;
        var oldRoleName = string.Empty;

        // the guest flag is not changed (without it the board has no guest group), it was saved from the form
        var isGuest = false;

        // if we are editing existing role, get it's original name
        if (roleId.HasValue)
        {
            var group = await this.GetRepository<Group>().GetByIdAsync(roleId.Value);

            // only roles of the board
            if (group is null || group.BoardID != admin.BoardId)
            {
                return ServiceResult<int>.From(ServiceResult.AccessDenied());
            }

            oldRoleName = group.Name;
            isGuest = group.GroupFlags.IsGuest;
        }

        // the browser accepts spaces for a required field
        if (roleName.IsNotSet())
        {
            return ServiceResult<int>.From(ServiceResult.Fail("ADMIN_EDITGROUP", "MSG_NAME"));
        }

        // the admin flag of the last admin group is kept (without it the board has no admins, the group can't be
        // deleted for the same reason)
        if (roleId.HasValue && !command.IsAdmin
            && await this.GetRepository<Group>().ExistsAsync(g => g.ID == roleId.Value && (g.Flags & 1) == 1)
            && !await this.GetRepository<Group>().ExistsAsync(
                g => g.BoardID == admin.BoardId && g.ID != roleId.Value && (g.Flags & 1) == 1))
        {
            return ServiceResult<int>.From(ServiceResult.Fail("ADMIN_EDITGROUP", "MSG_LAST_ADMIN"));
        }

        // the name must be unique in the board (also when a group is renamed), the database refuses a second one
        if (await this.GetRepository<Group>().ExistsAsync(
                g => g.BoardID == admin.BoardId && g.Name == roleName && g.ID != (roleId ?? 0)))
        {
            return ServiceResult<int>.From(ServiceResult.Fail("ADMIN_EDITGROUP", "MSG_GROUP_EXISTS"));
        }

        var groupFlags = new GroupFlags
                         {
                             IsGuest = isGuest,
                             IsAdmin = command.IsAdmin,
                             IsModerator = command.IsModerator,
                             IsStart = command.IsStart,
                             AllowUpload = command.AllowUpload,
                             AllowDownload = command.AllowDownload
                         };

        // save role and get its ID if it's new (if it's old role, we get it anyway)
        var groupId = await this.GetRepository<Group>().SaveAsync(
            roleId,
            admin.BoardId,
            roleName,
            groupFlags,
            command.NewAccessMaskId,
            command.Style,
            command.Priority,
            command.Description,
            command.SignatureChars,
            command.SignatureBBCodes,
            command.Albums,
            command.AlbumImages);

        // the access masks of the forums are sent with the form
        if (roleId.HasValue && !isGuest)
        {
            await this.SaveAccessMasksAsync(admin, roleId.Value, command.ForumAccessMasks);
        }

        var roles = this.Get<IAspNetRolesHelper>();

        // see if need to rename an existing role...
        if (oldRoleName.IsSet() && roleName != oldRoleName && await roles.RoleNameExistsAsync(oldRoleName)
            && !await roles.RoleNameExistsAsync(roleName) && !isGuest)
        {
            // rename the role, the users stay in it
            var role = await this.Get<IAspNetRoleManager>().FindByRoleNameAsync(oldRoleName);

            await this.Get<IAspNetRoleManager>().RenameRoleAsync(role, roleName);
        }
        else if (!await roles.RoleNameExistsAsync(roleName) && !isGuest)
        {
            // if role doesn't exist in provider's data source, create it
            await roles.CreateRoleAsync(roleName);
        }

        return ServiceResult.Ok(groupId);
    }

    /// <summary>
    /// Saves the changed access masks of the forums of a role (only forums and access masks of the board).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="groupId">The role.</param>
    /// <param name="accessMasks">The access masks of the forums (sent by the client).</param>
    /// <returns>A task.</returns>
    private async Task SaveAccessMasksAsync(
        IForumActor admin,
        int groupId,
        IReadOnlyList<(int ForumId, int AccessMaskId)> accessMasks)
    {
        // only forums and access masks of the board, the ids are sent by the client
        var boardForums = this.GetRepository<Forum>().ListAll(admin.BoardId)
            .Where(x => x.Item2 != null).Select(x => x.Item2.ID).ToHashSet();
        var boardMasks = (await this.GetRepository<AccessMask>().GetByBoardIdAsync(admin.BoardId)).Select(x => x.ID)
            .ToHashSet();

        var currentMasks = this.GetRepository<ForumAccess>().ListByGroups(groupId)
            .DistinctBy(x => x.ForumID).ToDictionary(x => x.ForumID, x => x.AccessMaskID);

        foreach (var (forumId, accessMaskId) in accessMasks ?? [])
        {
            if (!boardForums.Contains(forumId) || !boardMasks.Contains(accessMaskId)
                || !currentMasks.TryGetValue(forumId, out var currentMask) || currentMask == accessMaskId)
            {
                continue;
            }

            await this.GetRepository<ForumAccess>().SaveAsync(forumId, groupId, accessMaskId);
        }
    }

    /// <inheritdoc />
    public async Task<bool> SetForumAccessAsync(IForumActor admin, int groupId, int forumId, int accessMaskId)
    {
        // groups and access masks are per board, the ids are sent by the client
        var boardId = admin.BoardId;

        if (!await this.GetRepository<Group>().ExistsAsync(g => g.ID == groupId && g.BoardID == boardId)
            || !await this.GetRepository<AccessMask>().ExistsAsync(a => a.ID == accessMaskId && a.BoardID == boardId))
        {
            return false;
        }

        // the forum too (a forum belongs to the board of its category)
        var forum = await this.GetRepository<Forum>().GetByIdAsync(forumId);

        if (forum is null || !await this.GetRepository<Category>().ExistsAsync(c => c.ID == forum.CategoryID && c.BoardID == boardId))
        {
            return false;
        }

        await this.GetRepository<ForumAccess>().SaveAsync(forumId, groupId, accessMaskId);

        return true;
    }
}
