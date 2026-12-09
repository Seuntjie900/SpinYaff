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

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SpinYaff.Pages.Admin.EditUser;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Objects;

/// <summary>
/// Class UsersGroupsModel.
/// Implements the <see cref="SpinYaff.Core.BasePages.AdminPage" />
/// </summary>
/// <seealso cref="SpinYaff.Core.BasePages.AdminPage" />
public class UsersGroupsModel : AdminPage
{
    /// <summary>
    /// Gets or sets the user groups.
    /// </summary>
    /// <value>The user groups.</value>
    [BindProperty]
    public List<GroupMember> UserGroups { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public UsersGroupsInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersGroupsModel"/> class.
    /// </summary>
    public UsersGroupsModel()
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

        this.Input = new UsersGroupsInputModel();

        return this.BindData(userId);
    }

    /// <summary>
    /// On post save as an asynchronous operation.
    /// </summary>
    /// <returns>A Task&lt;IActionResult&gt; representing the asynchronous operation.</returns>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // only the roles of the board, a user keeps at least one role (the user gets an email about the changes
        // with the setting)
        var result = await this.Get<IUserAdminService>().SetRolesAsync(
            this.Get<ICurrentForumUser>(),
            this.Input.UserId,
            [.. (this.UserGroups ?? []).Where(item => item.Selected).Select(item => item.GroupID)],
            this.Input.SendEmail);

        if (result.Failure is ServiceFailure.NotFound or ServiceFailure.AccessDenied)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = this.Input.UserId
                });
        }

        if (!result.Succeeded)
        {
            this.PageBoardContext.SessionNotify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View2" });
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private PageResult BindData(int userId)
    {
        this.Input = new UsersGroupsInputModel {
            UserId = userId
        };

        // get user roles (the ones of the user are selected)
        this.UserGroups = this.Get<IUserAdminService>().GetRoles(this.Get<ICurrentForumUser>(), userId);

        return this.Page();
    }
}