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
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The access masks of the board (moved from the AccessMasks and EditAccessMask pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class AccessMaskAdminService : IAccessMaskAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AccessMaskAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public AccessMaskAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<AccessMaskList> ListAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // list all access masks for this board
        var masks = await this.GetRepository<AccessMask>().GetByBoardIdAsync(admin.BoardId);

        // the roles (forum access) and users (user forum access) of the masks, a used mask can't be deleted
        var ids = masks.Select(m => m.ID).ToList();

        var roles = (await this.GetRepository<ForumAccess>().GetAsync(x => ids.Contains(x.AccessMaskID)))
            .GroupBy(x => x.AccessMaskID).ToDictionary(g => g.Key, g => g.Select(x => x.GroupID).Distinct().Count());
        var users = (await this.GetRepository<UserForum>().GetAsync(x => ids.Contains(x.AccessMaskID)))
            .GroupBy(x => x.AccessMaskID).ToDictionary(g => g.Key, g => g.Select(x => x.UserID).Distinct().Count());

        return new AccessMaskList(
            masks,
            ids.ToDictionary(id => id, id => (roles.GetValueOrDefault(id), users.GetValueOrDefault(id))));
    }

    /// <inheritdoc />
    public bool IsBoardAccessMask(IForumActor admin, int accessMaskId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<AccessMask>().Exists(x => x.ID == accessMaskId && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public async Task<AccessMask> GetAsync(IForumActor admin, int accessMaskId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var accessMask = await this.GetRepository<AccessMask>().GetByIdAsync(accessMaskId);

        return accessMask?.BoardID == admin.BoardId ? accessMask : null;
    }

    /// <inheritdoc />
    public async Task<short> GetNextSortOrderAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return (await this.GetRepository<AccessMask>().CountAsync(x => x.BoardID == admin.BoardId) + 1).ToType<short>();
    }

    /// <inheritdoc />
    public Task SaveAsync(IForumActor admin, SaveAccessMaskCommand command)
    {
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(command);

        return this.GetRepository<AccessMask>().SaveAsync(
            command.Id,
            command.Name,
            command.Flags,
            command.SortOrder,
            admin.BoardId);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAsync(IForumActor admin, int accessMaskId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only access masks of the board
        if (!await this.GetRepository<AccessMask>().ExistsAsync(x => x.ID == accessMaskId && x.BoardID == admin.BoardId))
        {
            return ServiceResult.AccessDenied();
        }

        var isInUse = await this.GetRepository<ForumAccess>().ExistsAsync(x => x.AccessMaskID == accessMaskId)
                      || await this.GetRepository<UserForum>().ExistsAsync(x => x.AccessMaskID == accessMaskId);

        // used masks cannot be deleted
        if (isInUse)
        {
            return ServiceResult.Fail("ADMIN_ACCESSMASKS", "MSG_NOT_DELETE");
        }

        await this.GetRepository<AccessMask>().DeleteByIdAsync(accessMaskId);

        return ServiceResult.Ok();
    }
}
