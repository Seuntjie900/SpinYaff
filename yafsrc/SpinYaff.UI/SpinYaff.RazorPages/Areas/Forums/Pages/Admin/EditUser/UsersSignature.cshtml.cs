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

using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

using SpinYaff.Core.Context;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Objects;

/// <summary>
/// Class UsersSignatureModel.
/// Implements the <see cref="SpinYaff.Core.BasePages.AdminPage" />
/// </summary>
/// <seealso cref="SpinYaff.Core.BasePages.AdminPage" />
public class UsersSignatureModel : AdminPage
{
    /// <summary>
    /// Gets or sets the signature.
    /// </summary>
    [BindProperty]
    public string Signature { get; set; }

    /// <summary>
    ///   Gets or sets the number of characters which is allowed in user signature.
    /// </summary>
    [BindProperty]
    public int AllowedNumberOfCharacters { get; set; }

    /// <summary>
    ///   Gets or sets the string with allowed BBCodes info.
    /// </summary>
    [BindProperty]
    public string AllowedBbcodes { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public UsersSignatureInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersSignatureModel"/> class.
    /// </summary>
    public UsersSignatureModel()
        : base("ADMIN_EDITUSER", ForumPages.Admin_EditUser)
    {
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnGetAsync(int userId)
    {
        if (!BoardContext.Current.IsAdmin)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.Input = new UsersSignatureInputModel {
            UserId = userId
        };

        return await this.BindDataAsync(userId);
    }

    /// <summary>
    /// Preview Signature
    /// </summary>
    public async Task<IActionResult> OnPostPreviewAsync()
    {
        // the rules of the user are taken from the database (forbidden bb codes or a too long signature are shown)
        var result = await this.Get<IUserAdminService>().ValidateSignatureAsync(
            this.Get<ICurrentForumUser>(),
            this.Input.UserId,
            this.Signature);

        return this.Redirect(result);
    }

    /// <summary>
    /// Save the Signature.
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // an empty field removes the signature, forbidden bb codes or a too long signature are not saved
        var result = await this.Get<IUserAdminService>().UpdateSignatureAsync(
            this.Get<ICurrentForumUser>(),
            this.Input.UserId,
            this.Signature);

        return this.Redirect(result);
    }

    /// <summary>
    /// Shows the failure and goes back to the tab (a user that is not opened opens the user editor).
    /// </summary>
    /// <param name="result">The result.</param>
    /// <returns>The redirect.</returns>
    private IActionResult Redirect(ServiceResult result)
    {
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

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View5" });
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task<IActionResult> BindDataAsync(int userId)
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

        this.Signature = user.Item1.Signature;

        var rules = await this.Get<IUserProfileService>().GetSignatureRulesAsync(userId, this.PageBoardContext.PageBoardID);

        if (rules is null)
        {
            return this.Page();
        }

        this.AllowedBbcodes = rules.AllowedBbCodes;

        this.AllowedNumberOfCharacters = rules.AllowedCharacters;

        return this.Page();
    }
}
