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

namespace SpinYaff.Core.Navigation;

using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using SpinYaff.Core.Model;
using SpinYaff.Core.Security.PageRules;
using SpinYaff.Types.Models;
using SpinYaff.Types.Navigation;

/// <summary>
/// The menus of the forum from the entries of all <see cref="INavigationContributor"/>s.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class NavigationService(IServiceLocator serviceLocator) : INavigationService, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public async Task<IReadOnlyList<NavItem>> GetMenuAsync(NavMenu menu)
    {
        var user = this.Get<ICurrentForumUser>();

        var items = new List<NavItem>();

        // the pages granted to the admin (cached like the admin menu), read only for the admin pages
        var granted = new System.Lazy<List<AdminPageUserAccess>>(
            () => this.Get<IDataCache>().GetOrSet(
                string.Format(Constants.Cache.AdminPageAccess, user.UserId),
                () => this.GetRepository<AdminPageUserAccess>().ListGranted(user.UserId)));

        foreach (var item in this.Get<IEnumerable<INavigationContributor>>().SelectMany(c => c.GetItems(user))
                     .Where(i => i.Menu == menu))
        {
            if (item.Visible is not null && !item.Visible(user))
            {
                continue;
            }

            if (!this.HasPageAccess(item.Page, user, granted) || !await this.MeetsPolicyAsync(item.Policy))
            {
                continue;
            }

            items.Add(item);
        }

        // stable: the entries of the same order stay in the order of the contributors
        return [.. items.OrderBy(i => i.Order)];
    }

    /// <inheritdoc />
    public IReadOnlyList<NavSection> GetSections(NavMenu menu)
    {
        return [.. this.Get<IEnumerable<INavigationContributor>>().SelectMany(c => c.GetSections())
                    .Where(s => s.Menu == menu).OrderBy(s => s.Order)];
    }

    /// <inheritdoc />
    public bool IsActive(NavItem item)
    {
        var page = BoardContext.Current?.CurrentForumPage;

        return item is not null && page is not null && item.IsActiveOn(page.PageKey);
    }

    /// <inheritdoc />
    public bool IsActive(NavSection section)
    {
        if (section is null)
        {
            return false;
        }

        var user = this.Get<ICurrentForumUser>();

        return this.Get<IEnumerable<INavigationContributor>>().SelectMany(c => c.GetItems(user))
            .Any(i => i.Menu == section.Menu && i.Section == section.Key && this.IsActive(i));
    }

    /// <summary>
    /// Checks if the user may open the page of an entry: a host admin page, an admin page (and the access of the admin
    /// to a page whose access is granted), a page of moderators or of registered users. The other checks of the page
    /// (e.g. a board setting) are the <see cref="NavItem.Visible"/> condition of the entry.
    /// </summary>
    private bool HasPageAccess(PageKey page, ICurrentForumUser user, System.Lazy<List<AdminPageUserAccess>> granted)
    {
        if (page.IsEmpty || !this.Get<IPageRegistry>().TryGet(page, out var descriptor) || descriptor.Security is not { } security)
        {
            return true;
        }

        switch (security.Audience)
        {
            case PageAudience.HostAdmin:
                return user.IsHostAdmin;
            case PageAudience.Admin:
                if (!user.IsAdmin)
                {
                    return false;
                }

                if (!security.AdminPageAccessGrantable || user.IsHostAdmin)
                {
                    return true;
                }

                var name = AdminRule.GetAccessName(descriptor);

                return granted.Value.Exists(a => a.PageName == name);
            case PageAudience.Moderator:
                return user.IsAdmin || user.IsModeratorInAnyForum;
            case PageAudience.Registered:
                return !user.IsGuest;
            default:
                return true;
        }
    }

    /// <summary>
    /// Checks the policy of an entry with the user of the request.
    /// </summary>
    private async Task<bool> MeetsPolicyAsync(string policy)
    {
        if (policy.IsNotSet())
        {
            return true;
        }

        var principal = this.Get<IHttpContextAccessor>().HttpContext?.User ?? new ClaimsPrincipal();

        return (await this.Get<IAuthorizationService>().AuthorizeAsync(principal, null, policy)).Succeeded;
    }
}
