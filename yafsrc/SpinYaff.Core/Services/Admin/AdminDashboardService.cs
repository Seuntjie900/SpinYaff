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

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The admin dashboard (moved from the Admin page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class AdminDashboardService : IAdminDashboardService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AdminDashboardService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public AdminDashboardService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public bool HasPageAccess(IForumActor admin, ForumPages page)
    {
        return admin.IsHostAdmin
               || this.GetRepository<AdminPageUserAccess>().HasAccess(admin.UserId, page.ToString());
    }

    /// <inheritdoc />
    public async Task<List<User>> GetUnapprovedUsersAsync(IForumActor admin)
    {
        // the newest accounts first (a new registration was on the last page)
        return [.. (await this.GetRepository<User>().GetUnApprovedUsersAsync(admin.BoardId))
                   .OrderByDescending(u => u.Joined).ThenByDescending(u => u.ID)];
    }

    /// <inheritdoc />
    public async Task<ServiceResult> ResendVerificationAsync(IForumActor admin, int userId)
    {
        var unApprovedUsers = await this.GetRepository<User>().GetUnApprovedUsersAsync(admin.BoardId);

        var userUnApproved = unApprovedUsers.Find(x => x.ID == userId);

        if (userUnApproved is null)
        {
            return ServiceResult.AccessDenied();
        }

        var user = await this.Get<IAspNetUsersHelper>().GetUserByNameAsync(userUnApproved.Name);

        if (user is null)
        {
            return ServiceResult.AccessDenied();
        }

        // a new link (only a hash of the key is stored), the old link is no longer valid
        await this.GetRepository<CheckEmail>().DeleteAsync(c => c.UserID == userUnApproved.ID);

        await this.Get<ISendNotification>().SendVerificationEmailAsync(user, userUnApproved.Email, userUnApproved.ID);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<bool> ApproveAsync(IForumActor admin, int userId)
    {
        // only not approved users of the board
        var unApprovedUsers = await this.GetRepository<User>().GetUnApprovedUsersAsync(admin.BoardId);

        if (!unApprovedUsers.Exists(x => x.ID == userId))
        {
            return false;
        }

        await this.Get<IAspNetUsersHelper>().ApproveUserAsync(userId);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> BanIpAsync(IForumActor admin, string mask)
    {
        if (await this.GetRepository<BannedIP>().ExistsAsync(x => x.Mask == mask))
        {
            return false;
        }

        await this.GetRepository<BannedIP>().InsertAsync(
            new BannedIP
            {
                BoardID = admin.BoardId,
                Mask = mask,
                Reason = "-",
                UserID = admin.UserId,
                Since = DateTime.UtcNow
            });

        return true;
    }

    /// <inheritdoc />
    public Task<BoardStat> GetStatsAsync(IForumActor admin)
    {
        return this.Get<IDataCache>().GetOrSetAsync(
            Constants.Cache.AdminStats,
            () => this.GetRepository<Board>().StatsAsync(admin.BoardId));
    }

    /// <inheritdoc />
    public async Task<int?> GetDatabaseSizeAsync()
    {
        try
        {
            return await this.Get<SpinYaff.Types.Interfaces.Data.Stores.IDatabaseMaintenanceStore>().GetSizeAsync();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public List<ActiveUser> GetActiveUsers(IForumActor admin, int pageIndex, int pageSize)
    {
        return this.GetRepository<Active>().ListUsersPaged(admin.UserId, true, true, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public List<StatsData> GetActiveIps(IForumActor admin)
    {
        return
        [
            .. this.GetRepository<Active>().GetByBoardId(admin.BoardId).GroupBy(x => x.IP)
                .Select(a => new StatsData { Label = a.Key, Data = a.Count() })
                .OrderByDescending(x => x.Data)
        ];
    }

    /// <inheritdoc />
    public List<string> GetBannedIpMasks(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // the same cache entry as the ban check of the requests
        return this.Get<IDataCache>().GetOrSet(
            Constants.Cache.BannedIP,
            () => this.GetRepository<BannedIP>().Get(x => x.BoardID == admin.BoardId).Select(x => x.Mask.Trim())
                .ToList());
    }
}
