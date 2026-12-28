/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// Class UsersKillModel.
/// Implements the <see cref="SpinYaff.Core.BasePages.AdminPage" />
/// </summary>
/// <seealso cref="SpinYaff.Core.BasePages.AdminPage" />
public class UsersKillModel : AdminPage
{
    /// <summary>
    /// Gets or sets the User Data.
    /// </summary>
    public User EditUser { get; set; }

    /// <summary>
    /// Gets or sets the suspend or delete list.
    /// </summary>
    /// <value>The suspend or delete list.</value>
    [BindProperty]
    public List<SelectListItem> SuspendOrDeleteList { get; set; }

    /// <summary>
    ///   Gets AllPostsByUser.
    /// </summary>
    public int PostCount { get; set; }

    /// <summary>
    ///   Gets the IPAddresses.
    /// </summary>
    public List<string> IpAddresses { get; set; } = [];

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public UsersKillInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersKillModel"/> class.
    /// </summary>
    public UsersKillModel()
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

        this.Input = new UsersKillInputModel
        {
                         UserId = userId
                     };

        return this.BindData(userId);
    }

    /// <summary>
    /// Kills the User
    /// </summary>
    public async Task<IActionResult> OnPostKillAsync()
    {
        // the name for the message: the opened user is gone from the cache once the account is deleted
        var name = this.Get<IUserAdminService>().GetOpenedUser(this.Get<ICurrentForumUser>(), this.Input.UserId)?.Item1.Name;

        // the checks come first (the admin, the guest and admins cannot be deleted), the bans and the deleted
        // posts can not be undone
        var result = await this.Get<IUserAdminService>().KillAsync(
            this.Get<ICurrentForumUser>(),
            this.Input.UserId,
            new KillUserCommand(
                this.Input.BanEmail,
                this.Input.BanIps,
                this.Input.BanName,
                this.Input.ReportUser,
                this.Input.SuspendOrDelete switch
                    {
                        "delete" => KillUserAction.Delete,
                        "suspend" => KillUserAction.Suspend,
                        _ => KillUserAction.None
                    }));

        if (result.Failure is ServiceFailure.NotFound or ServiceFailure.AccessDenied)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Users);
        }

        if (!result.Succeeded)
        {
            this.PageBoardContext.SessionNotify(this.Localization.GetErrorText(result.Error), result.Severity);

            // only the report failed, the account is deleted
            if (result.Error.Tag == "BOT_REPORTED_FAILED" && this.Input.SuspendOrDelete == "delete")
            {
                this.PageBoardContext.SessionNotify(
                    this.GetTextFormatted("MSG_USER_KILLED", this.HtmlEncode(name)),
                    MessageTypes.success);

                return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Users);
            }

            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new { u = this.Input.UserId, tab = "View9" });
        }

        if (result.Value)
        {
            // the account was deleted
            this.PageBoardContext.SessionNotify(
                this.GetTextFormatted("MSG_USER_KILLED", this.HtmlEncode(name)),
                MessageTypes.success);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Users);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View9" });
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

        this.EditUser = user.Item1;

        (this.PostCount, this.IpAddresses) = this.Get<IUserAdminService>().GetPostsAndAddresses(this.Get<ICurrentForumUser>(), userId);

        this.SuspendOrDeleteList = [
            new SelectListItem(
                this.GetText("ADMIN_EDITUSER", "DELETE_ACCOUNT"),
                "delete"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_EDITUSER",
                    "SUSPEND_ACCOUNT_USER"),
                "suspend")
        ];

        return this.Page();
    }
}