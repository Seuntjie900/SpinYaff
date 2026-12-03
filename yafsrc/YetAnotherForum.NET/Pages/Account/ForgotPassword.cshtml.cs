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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Pages.Account;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using YAF.Core.Extensions;

/// <summary>
/// The recover Password Page.
/// </summary>
/// <summary>
/// The login model.
/// </summary>
[AllowAnonymous]
public class ForgotPasswordModel : AccountPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ForgotPasswordModel"/> class.
    /// </summary>
    public ForgotPasswordModel()
        : base("RECOVER_PASSWORD", ForumPages.Account_ForgotPassword)
    {
    }

    /// <summary>
    ///   Gets a value indicating whether IsProtected.
    /// </summary>
    public override bool IsProtected => false;

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public ForgotPasswordInputModel Input { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.GetText("RECOVER_PASSWORD","TITLE"));
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public IActionResult OnGet()
    {
        return this.Page();
    }

    /// <summary>
    /// Sends the password reset email (or a new verification email when the email is not verified yet).
    /// The page can be used by anybody: the answer is the same for every entry, it does not tell
    /// which user names or email addresses are registered.
    /// </summary>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    public async Task<IActionResult> OnPostAsync()
    {
        // the mail is sent when the account exists (at most 3 an hour), whether it exists is not told
        var result = await this.Get<IAccountService>().SendPasswordResetAsync(this.Get<ICurrentForumUser>(), this.Input?.UserName);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        this.PageBoardContext.SessionNotify(this.GetText("SUCCESS_IF_EXISTS"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }
}