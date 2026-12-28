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

namespace SpinYaff.Pages.Account;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Objects.Commands.Accounts;

/// <summary>
/// The login model.
/// </summary>
[AllowAnonymous]
public class LoginModel : AccountPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LoginModel"/> class.
    /// </summary>
    public LoginModel()
        : base("LOGIN", ForumPages.Account_Login)
    {
    }

    /// <summary>
    /// Gets or sets the error message.
    /// </summary>
    [TempData]
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show not approved].
    /// </summary>
    /// <value><c>true</c> if [show not approved]; otherwise, <c>false</c>.</value>
    [TempData]
    public bool ShowNotApproved { get; set; }

    /// <summary>
    /// Gets or sets the email.
    /// </summary>
    /// <value>The email.</value>
    [TempData]
    public string Email { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public LoginInputModel Input { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.GetText("LOGIN", "TITLE"));
    }

    /// <summary>
    /// The on get.
    /// </summary>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    public Task OnGetAsync()
    {
        if (this.ErrorMessage.IsSet())
        {
            this.ModelState.AddModelError(string.Empty, this.ErrorMessage);
        }

        this.Input = new LoginInputModel();

        return Task.CompletedTask;
    }

    /// <summary>
    /// The on post async.
    /// </summary>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    public async Task<IActionResult> OnPostAsync()
    {
        if (!this.ModelState.IsValid)
        {
            return this.Page();
        }

        var result = await this.Get<IAccountService>().SignInAsync(
                         this.Get<ICurrentForumUser>(),
                         this.Input.UserName,
                         this.Input.Password,
                         this.Input.RememberMe);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        var outcome = result.Value;

        switch (outcome.State)
        {
            case SignInState.Deleted:
                // a deleted account: the same message as for a wrong password
                return this.PageBoardContext.Notify(this.GetText("LOGIN", "PASSWORD_ERROR"), MessageTypes.danger);

            case SignInState.NotApproved:
                this.Email = outcome.User.Email;
                this.ShowNotApproved = true;

                return this.PageBoardContext.Notify(this.GetText("LOGIN", "ACCOUNT_NOT_APPROVED"), MessageTypes.warning);

            case SignInState.TwoFactorRequired:
                this.Get<ISessionService>().SetPageData(outcome.User);

                // the "remember me" choice is used after the two factor code
                this.HttpContext.Session.SetData(Constants.TwoFactorRememberMeSessionKey, this.Input.RememberMe);

                return this.Get<ILinkBuilder>().Redirect(ForumPages.Account_Authorize);

            default:
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the page offers the sign-in with a passkey.
    /// </summary>
    public bool PasskeysAvailable => this.Get<IPasskeyService>().IsAvailable;

    /// <summary>
    /// The options of the browser for the sign-in with a passkey (JSON, the browser asks for any passkey of the forum).
    /// </summary>
    /// <returns>The options.</returns>
    public async Task<IActionResult> OnPostPasskeyOptionsAsync()
    {
        var options = await this.Get<IPasskeyService>().MakeSignInOptionsAsync();

        return options is null ? this.NotFound() : this.Content(options, "application/json");
    }

    /// <summary>
    /// Signs in with a passkey (upstream YAF.NET 28beace164): like with the password, the two factor code is asked
    /// when the device did not verify the member.
    /// </summary>
    /// <param name="passkeyCredential">The answer of the browser (JSON).</param>
    /// <param name="passkeyRememberMe">Whether the sign-in is remembered.</param>
    /// <returns>The start page or the login page with the error.</returns>
    public async Task<IActionResult> OnPostPasskeyAsync(string passkeyCredential, bool passkeyRememberMe)
    {
        this.Input ??= new LoginInputModel();
        this.Input.RememberMe = passkeyRememberMe;

        var result = await this.Get<IPasskeyService>().SignInAsync(
                         this.Get<ICurrentForumUser>(),
                         passkeyCredential,
                         passkeyRememberMe);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        var outcome = result.Value;

        switch (outcome.State)
        {
            case SignInState.NotApproved:
                this.Email = outcome.User.Email;
                this.ShowNotApproved = true;

                return this.PageBoardContext.Notify(this.GetText("LOGIN", "ACCOUNT_NOT_APPROVED"), MessageTypes.warning);

            case SignInState.TwoFactorRequired:
                this.Get<ISessionService>().SetPageData(outcome.User);

                // the "remember me" choice is used after the two factor code
                this.HttpContext.Session.SetData(Constants.TwoFactorRememberMeSessionKey, passkeyRememberMe);

                return this.Get<ILinkBuilder>().Redirect(ForumPages.Account_Authorize);

            default:
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }
    }

    /// <summary>
    /// Go to Register Page.
    /// </summary>
    public IActionResult OnPostRegister()
    {
        return this.Get<ILinkBuilder>().Redirect(
            this.PageBoardContext.BoardSettings.ShowRulesForRegistration
                ? ForumPages.Privacy
                : ForumPages.Account_Register);
    }

    /// <summary>
    /// Handles the OnClick event of the ResendConfirm control.
    /// </summary>
    public async Task<ActionResult> OnPostResendConfirmAsync()
    {
        if (!await this.Get<IAccountService>().ResendVerificationAsync(this.Email))
        {
            this.ShowNotApproved = false;
            this.Email = null;

            return this.Page();
        }

        return this.PageBoardContext.Notify(this.GetText("LOGIN", "MSG_MESSAGE_SEND"), MessageTypes.success);
    }
}
