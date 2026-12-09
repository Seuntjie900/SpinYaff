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

namespace SpinYaff.Pages.Admin.EditUser;

using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// Class UsersSuspendModel.
/// Implements the <see cref="SpinYaff.Core.BasePages.AdminPage" />
/// </summary>
/// <seealso cref="SpinYaff.Core.BasePages.AdminPage" />
public class UsersSuspendModel : AdminPage
{
    /// <summary>
    /// Gets or sets the User Data.
    /// </summary>
    public Tuple<User, AspNetUsers, Rank, VAccess> EditUser { get; set; }

    /// <summary>
    /// Gets or sets the suspend units.
    /// </summary>
    /// <value>The suspend units.</value>
    [BindProperty]
    public List<SelectListItem> SuspendUnits { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public UsersSuspendInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersSuspendModel"/> class.
    /// </summary>
    public UsersSuspendModel()
        : base("ADMIN_EDITUSER", ForumPages.Admin_EditUser)
    {
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>IActionResult.</returns>
    public IActionResult OnGet(int userId)
    {
        if (!BoardContext.Current.IsAdmin)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.Input = new UsersSuspendInputModel {
            UserId = userId
        };

        return this.BindData(userId);
    }

    /// <summary>
    /// Removes suspension from a user.
    /// </summary>
    public async Task<IActionResult> OnPostRemoveSuspensionAsync()
    {
        var user = this.Get<IUserAdminService>().GetOpenedUser(this.Get<ICurrentForumUser>(), this.Input.UserId);

        if (user is null)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = this.Input.UserId
                });
        }

        this.EditUser = user;

        // un-suspend user (logged with the setting, the user gets an email)
        var result = await this.Get<IUserAdminService>().UnsuspendAsync(this.Get<ICurrentForumUser>(), this.Input.UserId);

        if (!result.Succeeded)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId });
        }

        this.PageBoardContext.SessionNotify(
            $"User {this.HtmlEncode(this.EditUser.Item1.DisplayOrUserName())} was un-suspended by {this.HtmlEncode(this.PageBoardContext.PageUser.DisplayOrUserName())}.",
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View8" });
    }

    /// <summary>
    /// Suspends a user when clicked.
    /// </summary>
    public async Task<IActionResult> OnPostSuspendAsync()
    {
        var user = this.Get<IUserAdminService>().GetOpenedUser(this.Get<ICurrentForumUser>(), this.Input.UserId);

        if (user is null)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = this.Input.UserId
                });
        }

        this.EditUser = user;

        // admins, forum moderators and the guest cannot be suspended (logged with the setting, the user gets an email)
        var result = await this.Get<IUserAdminService>().SuspendAsync(
            this.Get<ICurrentForumUser>(),
            this.Input.UserId,
            this.Input.SuspendCount,
            (SuspendUnit)this.Input.SuspendUnit,
            this.Input.SuspendedReason);

        if (!result.Succeeded)
        {
            this.PageBoardContext.SessionNotify(this.Localization.GetErrorText(result.Error), result.Severity);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View8" });
        }

        var suspend = result.Value;

        this.Input.SuspendedReason = string.Empty;

        // re-bind data
        this.BindData(this.Input.UserId);

        this.PageBoardContext.SessionNotify(
            $"User {this.HtmlEncode(this.EditUser.Item1.DisplayOrUserName())} was suspended by {this.HtmlEncode(this.PageBoardContext.PageUser.DisplayOrUserName())} until: {suspend} (UTC)",
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View8" });
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private IActionResult BindData(int userId)
    {
        var user = this.Get<IUserAdminService>().GetOpenedUser(this.Get<ICurrentForumUser>(), userId);

        if (user is null)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = userId
                });
        }

        this.SuspendUnits = [
            new SelectListItem(this.GetText("PROFILE", "DAYS"), "1"),
            new SelectListItem(this.GetText("PROFILE", "HOURS"), "2"),
            new SelectListItem(this.GetText("PROFILE", "MINUTES"), "3")
        ];

        this.EditUser =
            user;

        return this.Page();
    }
}