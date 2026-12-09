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
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The admin pages that are granted to the admins of the board (moved from the PageAccessList and PageAccessEdit
/// pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class AdminPageAccessService : IAdminPageAccessService, IHaveServiceLocator
{
    /// <summary>
    /// The admin index, it is always granted.
    /// </summary>
    private const string AdminIndex = "Admin_Admin";

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminPageAccessService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public AdminPageAccessService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<AdminPageAccessOverview> GetOverviewAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // list admins but not host admins
        var admins = (await this.GetRepository<User>().ListAdminsAsync(admin.BoardId))
            .Where(u => !u.UserFlags.IsHostAdmin).ToList();

        var pages = this.GetGrantablePages().ToHashSet();

        var granted = admins.ToDictionary(
            u => u.ID,
            u => this.GetRepository<AdminPageUserAccess>().List(u.ID)?.Count(a => pages.Contains(a.PageName)) ?? 0);

        return new AdminPageAccessOverview(admins, granted, pages.Count);
    }

    /// <inheritdoc />
    public List<AdminPageUserAccess> GetAccess(int userId)
    {
        // the granted pages of the user, the pages of the host admin are not shown
        var granted = this.GetRepository<AdminPageUserAccess>().List(userId)?.Select(a => a.PageName).ToHashSet() ?? [];

        return [.. this.GetGrantablePages()
            .Select(page => new AdminPageUserAccess { UserID = userId, PageName = page, ReadAccess = granted.Contains(page) })];
    }

    /// <inheritdoc />
    public void SetAccess(int userId, IEnumerable<AdminPageUserAccess> access)
    {
        (access ?? []).ForEach(
            userAccess =>
            {
                var pageName = userAccess.PageName;

                // the pages of the host admin can't be granted (the list is sent by the client)
                var readAccess = userAccess.ReadAccess && !ForumPagesExtensions.HostAdminPages.Contains(pageName);

                if (readAccess || string.Equals(AdminIndex, pageName, StringComparison.InvariantCultureIgnoreCase))
                {
                    this.GetRepository<AdminPageUserAccess>().Save(userId, pageName);
                }
                else
                {
                    this.GetRepository<AdminPageUserAccess>().Delete(userId, pageName);
                }
            });

        this.ClearCache(userId);
    }

    /// <inheritdoc />
    public void GrantAll(int userId, IEnumerable<string> pageNames)
    {
        // the pages of the host admin can't be granted (the list is sent by the client)
        (pageNames ?? []).Where(pageName => !ForumPagesExtensions.HostAdminPages.Contains(pageName)).ToList()
            .ForEach(pageName => this.GetRepository<AdminPageUserAccess>().Save(userId, pageName));

        this.ClearCache(userId);
    }

    /// <inheritdoc />
    public void RevokeAll(int userId, IEnumerable<string> pageNames)
    {
        // the admin index should be always available
        (pageNames ?? []).Where(pageName => !string.Equals(AdminIndex, pageName, StringComparison.InvariantCultureIgnoreCase))
            .ToList().ForEach(pageName => this.GetRepository<AdminPageUserAccess>().Delete(userId, pageName));

        this.ClearCache(userId);
    }

    /// <inheritdoc />
    public List<string> GetGroupAccess(int groupId)
    {
        return this.GetRepository<GroupPageAccess>().List(groupId);
    }

    /// <inheritdoc />
    public void SetGroupAccess(int groupId, string pageName, bool granted)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pageName);

        // the pages of the host admin can't be granted
        if (granted && !ForumPagesExtensions.HostAdminPages.Contains(pageName))
        {
            this.GetRepository<GroupPageAccess>().Save(groupId, pageName);
        }
        else
        {
            this.GetRepository<GroupPageAccess>().Delete(groupId, pageName);
        }

        // the cached page access (admin menu) of all users
        this.Get<IDataCache>().RemoveOf<List<AdminPageUserAccess>>();
    }

    /// <summary>
    /// The admin pages that can be granted: the admin pages of the forum (not the pages of the host admin) and the
    /// custom admin pages whose access can be granted (<see cref="PageSecurity.AdminPageAccessGrantable"/>), by
    /// their key.
    /// </summary>
    /// <returns>The names of the pages.</returns>
    private List<string> GetGrantablePages()
    {
        var custom = this.Get<IPageRegistry>().All
            .Where(d => !d.IsBuiltIn && d.Security is { Audience: PageAudience.Admin, AdminPageAccessGrantable: true })
            .Select(d => d.Key.Value)
            .OrderBy(key => key, StringComparer.OrdinalIgnoreCase);

        return [.. Enum.GetNames<ForumPages>()
            .Where(p => p.StartsWith("Admin_") && !ForumPagesExtensions.HostAdminPages.Contains(p))
            .Concat(custom)];
    }

    /// <summary>
    /// Removes the cached page access of the user.
    /// </summary>
    /// <param name="userId">The user.</param>
    private void ClearCache(int userId)
    {
        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.AdminPageAccess, userId));
    }
}
