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

using System.Threading.Tasks;

namespace SpinYaff.Pages.Profile;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// The edit user signature page
/// </summary>
public class EditSignatureModel : ProfilePage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "EditSignatureModel" /> class.
    /// </summary>
    public EditSignatureModel()
        : base("EDIT_SIGNATURE", ForumPages.Profile_EditSignature)
    {
    }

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
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("EDIT_SIGNATURE","TITLE"), string.Empty);
    }

    /// <summary>
    /// Signatures must be enabled, admins and moderators can always edit their signature (all handlers).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (!this.PageBoardContext.BoardSettings.AllowSignatures &&
            !(this.PageBoardContext.IsAdmin || this.PageBoardContext.IsForumModerator))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        await this.BindDataAsync(true);

        return this.Page();
    }

    /// <summary>
    /// Preview Signature
    /// </summary>
    public async Task OnPostPreviewAsync()
    {
        await this.BindDataAsync(false);

        var result = await this.Get<IUserProfileService>().ValidateSignatureAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageUserID,
            this.Signature);

        if (!this.NotifyIfFailed(result))
        {
            this.Signature = result.Value;
        }
    }

    /// <summary>
    /// Save the Signature.
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        var result = await this.Get<IUserProfileService>().UpdateSignatureAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageUserID,
            this.Signature);

        if (!result.Succeeded)
        {
            if (result.Failure != ServiceFailure.Validation)
            {
                return this.FailureResult(result);
            }

            // forbidden bb codes or a too long signature are not saved
            await this.BindDataAsync(false);

            this.NotifyIfFailed(result);

            return this.Page();
        }

        if (result.Value == ProfileSaveState.UserBanned)
        {
            // the user is deleted and logged out, nothing is saved
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }

        // the page stays open (it went to the account without a message)
        return this.PageBoardContext.SessionNotify(
            this.GetText("EDIT_SIGNATURE", "SIGNATURE_SAVED"),
            MessageTypes.success,
            ForumPages.Profile_EditSignature);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    /// <param name="loadSignature">
    /// The load Signature.
    /// </param>
    private async Task BindDataAsync(bool loadSignature)
    {
        if (loadSignature)
        {
            this.Signature = this.PageBoardContext.PageUser.Signature;
        }

        var rules = await this.Get<IUserProfileService>().GetSignatureRulesAsync(
            this.PageBoardContext.PageUserID,
            this.PageBoardContext.PageBoardID);

        if (rules is null)
        {
            return;
        }

        this.AllowedBbcodes = rules.AllowedBbCodes;
        this.AllowedNumberOfCharacters = rules.AllowedCharacters;
    }
}
