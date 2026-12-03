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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Pages.Account;

using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using YAF.Core.Extensions;
using YAF.Types.Extensions;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

/// <summary>
/// The login model.
/// </summary>
[AllowAnonymous]
public class AuthorizeModel : AccountPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AuthorizeModel"/> class.
    /// </summary>
    public AuthorizeModel()
        : base("LOGIN", ForumPages.Account_Authorize)
    {
    }

    /// <summary>
    ///   Gets a value indicating whether IsProtected.
    /// </summary>
    public override bool IsProtected => false;

    /// <summary>
    /// Gets or sets the validation code.
    /// </summary>
    /// <value>The validation code.</value>
    [Required]
    [BindProperty]
    public string ValidationCode { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.GetText("LOGIN", "TITLE"));
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    public IActionResult OnGet()
    {
        var user = this.GetPendingUser();

        return user == null ? this.Get<ILinkBuilder>().Redirect(ForumPages.Account_Login) : this.Page();
    }

    /// <summary>
    /// Validate 2FA Code and if correct log user in
    /// </summary>
    /// <returns>A Task&lt;IActionResult&gt; representing the asynchronous operation.</returns>
    public async Task<IActionResult> OnPostAsync()
    {
        var pendingUser = this.GetPendingUser();

        // the "remember me" choice of the login (a session cookie without it)
        var rememberMe = this.HttpContext.Session.GetData<bool>(Constants.TwoFactorRememberMeSessionKey);

        var result = await this.Get<IAccountService>().VerifyTwoFactorAsync(pendingUser?.Id, this.ValidationCode, rememberMe);

        if (result.Failure == ServiceFailure.NotFound)
        {
            this.Get<ISessionService>().ClearPageData();

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Account_Login);
        }

        if (!result.Succeeded)
        {
            // Locked out after too many failed attempts (password or code)
            return result.Error.Tag == "ERROR_LOCKEDOUT" ? this.LockedOut() : this.FailureResult(result);
        }

        this.Get<ISessionService>().ClearPageData();

        this.HttpContext.Session.Remove(Constants.TwoFactorRememberMeSessionKey);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }

    /// <summary>
    /// Gets the user that entered the password and waits for the code.
    /// </summary>
    /// <returns>The user or null if there is none (other page data or an expired session).</returns>
    private AspNetUsers GetPendingUser()
    {
        try
        {
            return this.Get<ISessionService>().GetPageData<AspNetUsers>();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// The user has to log in again after the lockout.
    /// </summary>
    /// <returns>IActionResult.</returns>
    private IActionResult LockedOut()
    {
        this.Get<ISessionService>().ClearPageData();

        return this.PageBoardContext.SessionNotify(
            this.GetText("LOGIN", "ERROR_LOCKEDOUT"),
            MessageTypes.danger,
            ForumPages.Account_Login);
    }
}