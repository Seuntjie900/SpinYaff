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

namespace SpinYaff.Core.Security.PageRules;

using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Models;

/// <summary>
/// The admin pages (<see cref="PageAudience.Admin"/> and <see cref="PageAudience.HostAdmin"/>) need an admin. An
/// admin who is no host admin needs the access to a page whose access can be granted
/// (<see cref="PageSecurity.AdminPageAccessGrantable"/>): granted to the admin or to one of the groups of the admin
/// (<see cref="GroupPageAccess"/>).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class AdminRule(IServiceLocator serviceLocator) : PageSecurityRule(serviceLocator)
{
    /// <inheritdoc />
    public override int Order => 500;

    /// <summary>
    /// The name of a page in the admin page access (<see cref="AdminPageUserAccess.PageName"/>): the enum value of a
    /// page of the forum (<c>Admin_Users</c>), the key of a custom page (<c>Content/Review</c>).
    /// </summary>
    /// <param name="page">The page.</param>
    /// <returns>The name.</returns>
    public static string GetAccessName(PageDescriptor page)
    {
        return page.IsBuiltIn ? page.BuiltIn.ToString() : page.Key.Value;
    }

    /// <inheritdoc />
    public override Task<IActionResult> EvaluateAsync(PageSecurityContext context)
    {
        var security = context.Security;

        if (security.Audience is not (PageAudience.Admin or PageAudience.HostAdmin))
        {
            return Task.FromResult<IActionResult>(null);
        }

        var board = context.Board;

        if (!board.IsAdmin)
        {
            return Task.FromResult(this.Get<ILinkBuilder>().AccessDenied());
        }

        if (security.Audience != PageAudience.Admin || !security.AdminPageAccessGrantable
                                                     || board.PageUser.UserFlags.IsHostAdmin)
        {
            return Task.FromResult<IActionResult>(null);
        }

        var hasAccess = this.GetRepository<AdminPageUserAccess>().HasAccess(board.PageUserID, GetAccessName(context.Page));

        return Task.FromResult(
            hasAccess ? null : this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.HostAdminPermissionsAreRequired));
    }
}
