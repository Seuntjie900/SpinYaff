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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using YAF.Core.Extensions;
using YAF.Types.Extensions;
using YAF.Types.Models;
using YAF.Types.Objects.Commands.Accounts;

/// <summary>
/// The User Register Page.
/// </summary>
[AllowAnonymous]
public class RegisterModel : AccountPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RegisterModel"/> class.
    /// </summary>
    public RegisterModel()
        : base("REGISTER", ForumPages.Account_Register)
    {
    }

    /// <summary>
    ///   Gets a value indicating whether IsProtected.
    /// </summary>
    public override bool IsProtected => false;

    /// <summary>
    /// Gets or sets the message after the registration (shown instead of the form, only in the answer of the
    /// registration: kept in the temp data it was shown again on the next visit of the register page).
    /// </summary>
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the account was created but the verification mail could not be sent.
    /// </summary>
    public bool MailFailed { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the account waits for the approval of an admin (a possible spam bot,
    /// no verification mail is sent).
    /// </summary>
    public bool WaitsForApproval { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public RegisterInputModel Input { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.GetText("REGISTER","TITLE"));
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        this.Input = new RegisterInputModel();

        if (this.PageBoardContext.BoardSettings.DisableRegistrations)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.AccessDenied);
        }

        await this.LoadCustomProfileAsync();

        return this.Page();
    }

    /// <summary>
    /// The on post async.
    /// </summary>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    public async Task<IActionResult> OnPostAsync()
    {
        await this.LoadCustomProfileAsync(this.Input.CustomProfile ?? []);

        if (!this.ModelState.IsValid)
        {
            return this.Page();
        }

        // the confirmation was only checked in the browser (and only while typing): the first password was saved
        if (this.Input.Password != this.Input.ConfirmPassword)
        {
            return this.PageBoardContext.Notify(this.GetText("REGISTER", "PASSWORD_NOTMATCH"), MessageTypes.danger);
        }

        var result = await this.Get<IAccountService>().RegisterAsync(
                         this.Get<ICurrentForumUser>(),
                         new RegisterCommand(
                             this.Input.UserName,
                             this.Input.Email,
                             this.Input.Password,
                             this.Input.DisplayName,
                             this.Input.CustomProfile));

        if (!result.Succeeded)
        {
            // something is seriously wrong here -- redirect to failure...
            return result.Error.Tag == AccountErrors.CreateFailedTag
                       ? this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Failure)
                       : this.FailureResult(result);
        }

        var verificationText = result.Value.State switch
            {
                RegistrationState.WaitsForApproval => "ACCOUNT_CREATED_APPROVAL",
                RegistrationState.MailFailed => "ACCOUNT_CREATED_MAIL_FAILED",
                _ => "ACCOUNT_CREATED_VERIFICATION"
            };

        this.WaitsForApproval = result.Value.State == RegistrationState.WaitsForApproval;
        this.MailFailed = result.Value.State == RegistrationState.MailFailed;

        this.ErrorMessage = await this.Get<IBBCodeService>().MakeHtmlAsync(
            this.GetText(verificationText),
            true,
            true);

        return this.Page();
    }

    /// <summary>
    /// Load the custom profile fields shown on the register page.
    /// </summary>
    /// <param name="postedValues">
    /// The posted values, or null to use the default values.
    /// </param>
    private async Task LoadCustomProfileAsync(List<ProfileDefinition> postedValues = null)
    {
        this.Input.CustomProfile = await this.Get<IAccountService>().GetRegistrationProfileFieldsAsync(this.Get<ICurrentForumUser>());

        if (this.Input.CustomProfile.Count == 0)
        {
            return;
        }

        if (postedValues is not null)
        {
            // the names are not posted, the page shows the fields again if the registration fails
            this.Input.CustomProfile.ForEach(
                profileDef =>
                {
                    profileDef.Value = postedValues.FirstOrDefault(v => v.ID == profileDef.ID)?.Value;
                });

            return;
        }

        this.Input.CustomProfile.Where(profileDef => profileDef.DefaultValue.IsSet()).ForEach(
            profileDef =>
            {
                profileDef.Value = profileDef.DefaultValue;
            });
    }
}