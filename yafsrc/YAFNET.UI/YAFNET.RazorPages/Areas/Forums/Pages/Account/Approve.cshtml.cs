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

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using YAF.Core.Extensions;
using YAF.Types.Extensions;

/// <summary>
/// The User Account Verification Page.
/// </summary>
[AllowAnonymous]
public class ApproveModel : AccountPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ApproveModel"/> class.
    /// </summary>
    public ApproveModel()
        : base("APPROVE", ForumPages.Account_Approve)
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
    public ApproveInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the error message.
    /// </summary>
    [TempData]
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.GetText("TITLE"), string.Empty);
    }

    /// <summary>
    /// The on get.
    /// </summary>
    /// <param name="code">
    /// The code.
    /// </param>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    public Task<IActionResult> OnGetAsync(string code)
    {
        this.Input = new ApproveInputModel();

        this.ErrorMessage = string.Empty;

        this.Input.Key = code;

        // without a key the form is shown (it said that the verification failed before a key was entered)
        if (code.IsNotSet())
        {
            return Task.FromResult<IActionResult>(this.Page());
        }

        return this.ValidateKeyAsync();
    }

    /// <summary>
    /// The on post async.
    /// </summary>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    public Task<IActionResult> OnPostAsync()
    {
        return this.ValidateKeyAsync();
    }

    /// <summary>
    /// The validate key.
    /// </summary>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    private async Task<IActionResult> ValidateKeyAsync()
    {
        var result = await this.Get<IAccountService>().ConfirmEmailAsync(this.Get<ICurrentForumUser>(), this.Input.Key);

        if (!result.Succeeded)
        {
            this.ErrorMessage = this.Localization.GetErrorText(result.Error);

            return this.Page();
        }

        // a new account was approved and signed in, or the new address of an email change was confirmed
        if (result.Value.EmailChanged)
        {
            this.PageBoardContext.SessionNotify(this.GetText("EMAIL_CHANGED"), MessageTypes.success);
        }
        else
        {
            this.PageBoardContext.SessionNotify(this.GetText("EMAIL_VERIFIED"), MessageTypes.info);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }
}