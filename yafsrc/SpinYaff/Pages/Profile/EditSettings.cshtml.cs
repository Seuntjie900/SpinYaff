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

namespace SpinYaff.Pages.Profile;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using Core.Helpers;

using Types.Extensions;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Services;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// The edit user Settings page
/// </summary>
public class EditSettingsModel : ProfilePage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "EditSettingsModel" /> class.
    /// </summary>
    public EditSettingsModel()
        : base("EDIT_SETTINGS", ForumPages.Profile_EditSettings)
    {
    }

    /// <summary>
    /// Gets or sets the two factor key.
    /// </summary>
    /// <value>The two factor key.</value>
    [BindProperty]
    public string TwoFactorKey { get; set; }

    /// <summary>
    /// Gets or sets the barcode image URL.
    /// </summary>
    /// <value>The barcode image URL.</value>
    [BindProperty]
    public string BarcodeImageUrl { get; set; }

    /// <summary>
    /// Gets or sets the setup code.
    /// </summary>
    /// <value>The setup code.</value>
    [BindProperty]
    public string SetupCode { get; set; }

    /// <summary>
    /// Gets or sets the input code.
    /// </summary>
    /// <value>The input code.</value>
    [BindProperty]
    public string InputCode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [two factor enabled].
    /// </summary>
    /// <value><c>true</c> if [two factor enabled]; otherwise, <c>false</c>.</value>
    [BindProperty]
    public bool TwoFactorEnabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether activity.
    /// </summary>
    [BindProperty]
    public bool Activity { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether hide me.
    /// </summary>
    [BindProperty]
    public bool HideMe { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the "achievement unlocked" dialog is shown.
    /// </summary>
    [BindProperty]
    public bool AchievementPopup { get; set; }

    /// <summary>
    /// Gets or sets the time zone.
    /// </summary>
    [BindProperty]
    public string TimeZone { get; set; }

    /// <summary>
    /// Gets or sets the theme.
    /// </summary>
    [BindProperty]
    public string Theme { get; set; }

    /// <summary>
    /// Gets or sets the language.
    /// </summary>
    [BindProperty]
    public string Language { get; set; }

    /// <summary>
    /// Gets or sets the email.
    /// </summary>
    [BindProperty]
    public string Email { get; set; }

    /// <summary>
    /// Gets or sets the current password (needed to change the email address).
    /// </summary>
    [BindProperty]
    public string CurrentPassword { get; set; }

    /// <summary>
    /// Gets a value indicating whether the card Passkeys is shown (the forum manages the accounts itself).
    /// </summary>
    public bool PasskeysAvailable => this.Get<IPasskeyService>().IsAvailable;

    /// <summary>
    /// Gets or sets the passkeys of the member, the oldest first.
    /// </summary>
    public List<PasskeyInfo> Passkeys { get; set; } = [];

    /// <summary>
    /// Gets or sets the name of a new passkey.
    /// </summary>
    [BindProperty]
    public string PasskeyName { get; set; }

    /// <summary>
    /// Gets or sets the answer of the browser for a new passkey (JSON).
    /// </summary>
    [BindProperty]
    public string PasskeyCredential { get; set; }

    /// <summary>
    /// Gets or sets the time zones.
    /// </summary>
    public IReadOnlyCollection<SelectListItem> TimeZones { get; set; }

    /// <summary>
    /// Gets or sets the themes.
    /// </summary>
    public IReadOnlyCollection<SelectListItem> Themes { get; set; }

    /// <summary>
    /// Gets or sets the theme modes.
    /// </summary>
    public IReadOnlyCollection<SelectListItem> ThemeModes { get; set; }

    /// <summary>
    /// Gets or sets the languages.
    /// </summary>
    public IReadOnlyCollection<SelectListItem> Languages { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("EDIT_SETTINGS", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Bind Data
    /// </summary>
    public IActionResult OnGet()
    {
        this.BindData();

        return this.Page();
    }

    /// <summary>
    /// Saves the Updated Profile
    /// </summary>
    public async Task<IActionResult> OnPostAsync()
    {
        var result = await this.Get<IUserProfileService>().UpdateSettingsAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageUserID,
            new UpdateSettingsCommand
            {
                Email = this.Email,
                CurrentPassword = this.CurrentPassword,
                TimeZone = this.TimeZone,
                Theme = this.Theme,
                Language = this.Language,
                HideMe = this.HideMe,
                Activity = this.Activity,
                AchievementPopup = this.AchievementPopup,
                PageSize = this.Size
            });

        if (!result.Succeeded)
        {
            if (result.Failure == ServiceFailure.Validation)
            {
                this.BindData();
            }

            return this.FailureResult(result);
        }

        if (result.Value.ChangeEmailSentTo is not null)
        {
            this.PageBoardContext.SessionNotify(
                string.Format(this.GetText("EDIT_PROFILE", "CHANGE_EMAIL_SENT"), this.HtmlEncode(result.Value.ChangeEmailSentTo)),
                MessageTypes.info);
        }

        // the page stays open (it went to the account without a message)
        return this.PageBoardContext.SessionNotify(
            this.GetText("EDIT_SETTINGS", "SETTINGS_SAVED"),
            MessageTypes.success,
            ForumPages.Profile_EditSettings);
    }

    /// <summary>
    /// Check Entered 2FA Code, and if correct enable 2FA for the Current User
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostEnableTwoFaAsync()
    {
        var result = await this.Get<IUserProfileService>().EnableTwoFactorAsync(
            this.Get<ICurrentForumUser>(),
            this.TwoFactorKey,
            this.InputCode,
            this.CurrentPassword);

        return this.TwoFactorResult(result);
    }

    /// <summary>
    /// Check Entered 2FA Code, and if correct disable 2FA for the Current User
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDisableTwoFaAsync()
    {
        var result = await this.Get<IUserProfileService>().DisableTwoFactorAsync(
            this.Get<ICurrentForumUser>(),
            this.InputCode);

        return this.TwoFactorResult(result);
    }

    /// <summary>
    /// Downloads the data the forum keeps about the member (a ZIP file with the data as JSON and the uploaded files).
    /// </summary>
    /// <returns>The ZIP file.</returns>
    public async Task<IActionResult> OnPostExportDataAsync()
    {
        var archive = await this.Get<IPersonalDataService>().CreateArchiveAsync(this.Get<ICurrentForumUser>());

        return archive is null
                   ? this.Get<ILinkBuilder>().AccessDenied()
                   : this.File(archive.Content, "application/zip", archive.FileName);
    }

    /// <summary>
    /// The options of the browser to add a passkey (JSON).
    /// </summary>
    /// <returns>The options.</returns>
    public async Task<IActionResult> OnPostPasskeyOptionsAsync()
    {
        var result = await this.Get<IPasskeyService>().MakeCreationOptionsAsync(this.Get<ICurrentForumUser>());

        return result.Succeeded ? this.Content(result.Value, "application/json") : this.NotFound();
    }

    /// <summary>
    /// Adds a passkey: the current password is asked (upstream YAF.NET 28beace164).
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostAddPasskeyAsync()
    {
        var result = await this.Get<IPasskeyService>().AddAsync(
                         this.Get<ICurrentForumUser>(),
                         this.CurrentPassword,
                         this.PasskeyCredential,
                         this.PasskeyName);

        if (result.Failure is ServiceFailure.NotFound)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditSettings);
        }

        if (!result.Succeeded)
        {
            this.BindData();

            return this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        this.PageBoardContext.SessionNotify(this.GetText("PASSKEY_ADDED"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditSettings);
    }

    /// <summary>
    /// Removes an own passkey.
    /// </summary>
    /// <param name="passkeyId">The passkey.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostRemovePasskeyAsync(int passkeyId)
    {
        if (await this.Get<IPasskeyService>().RemoveAsync(this.Get<ICurrentForumUser>(), passkeyId))
        {
            this.PageBoardContext.SessionNotify(this.GetText("PASSKEY_REMOVED"), MessageTypes.success);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditSettings);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private void BindData()
    {
        this.PageSizeList = new SelectList(
            StaticDataHelper.PageEntries(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        this.TimeZones = StaticDataHelper.TimeZones();

        if (this.PageBoardContext.BoardSettings.AllowUserTheme)
        {
            this.Themes = StaticDataHelper.Themes();
        }

        if (this.PageBoardContext.BoardSettings.AllowUserLanguage)
        {
            this.Languages = StaticDataHelper.Languages();
        }

        this.Email = this.PageBoardContext.PageUser.Email;

        if (this.TimeZones.Any(x => x.Value == this.PageBoardContext.PageUser.TimeZoneInfo.Id))
        {
            this.TimeZone = this.PageBoardContext.PageUser.TimeZoneInfo.Id;
        }

        if (this.PageBoardContext.BoardSettings.AllowUserTheme && this.Themes.Count != 0)
        {
            // Allows to use different per-forum themes,
            // While "Allow PageUser Change Theme" option in the host settings is true
            var themeFile = this.PageBoardContext.BoardSettings.Theme;

            if (this.PageBoardContext.PageUser.ThemeFile.IsSet())
            {
                themeFile = this.PageBoardContext.PageUser.ThemeFile;
            }

            if (this.Themes.Any(x => x.Value == themeFile) || this.Themes.Any(x => x.Value == "yaf"))
            {
                this.Theme = themeFile;
            }
        }

        this.HideMe = this.PageBoardContext.PageUser.UserFlags.IsActiveExcluded
                      && (this.PageBoardContext.BoardSettings.AllowUserHideHimself || this.PageBoardContext.IsAdmin);

        this.Activity = this.PageBoardContext.PageUser.Activity;

        this.AchievementPopup = !this.PageBoardContext.PageUser.UserFlags.IsAchievementPopupDisabled;

        this.RenderTwoFactor();

        this.Passkeys = this.Get<IPasskeyService>().GetOwnPasskeys(this.Get<ICurrentForumUser>());

        if (!this.PageBoardContext.BoardSettings.AllowUserLanguage || this.Languages.Count == 0)
        {
            return;
        }

        // If 2-letter language code is the same we return Culture, else we return a default full culture from language file
        this.Language = this.GetCulture();
    }

    /// <summary>
    /// Renders the two factor authentication UI if user has enabled or disabled the setting.
    /// </summary>
    private void RenderTwoFactor()
    {
        this.TwoFactorEnabled = this.PageBoardContext.MembershipUser.TwoFactorEnabled;

        if (this.TwoFactorEnabled)
        {
            // Render Disable 2FA UI, the stored key is never sent to the browser
            this.TwoFactorKey = null;
        }
        else
        {
            // Render Enable 2FA UI, a new key is kept when the form is shown again (wrong code or password),
            // so the authenticator that was just set up still matches
            if (this.TwoFactorKey.IsNotSet())
            {
                this.TwoFactorKey = this.Get<ITwoFactorAuthService>().CreateAccountSecretKey(this.PageBoardContext.PageUser);
            }

            var setupInfo = this.Get<ITwoFactorAuthService>().GenerateSetupCode(this.TwoFactorKey);

            this.SetupCode = setupInfo.ManualEntryKey;
            this.BarcodeImageUrl = setupInfo.QrCodeSetupImageUrl;
        }
    }

    /// <summary>
    /// Gets the culture.
    /// </summary>
    /// <returns>
    /// The get culture.
    /// </returns>
    private string GetCulture()
    {
        // Language and culture
        var languageFile = this.PageBoardContext.BoardSettings.Language;
        var culture4Tag = this.PageBoardContext.BoardSettings.Culture;

        if (this.PageBoardContext.PageUser.LanguageFile.IsSet())
        {
            languageFile = this.PageBoardContext.PageUser.LanguageFile;
        }

        if (this.PageBoardContext.PageUser.Culture.IsSet())
        {
            culture4Tag = this.PageBoardContext.PageUser.Culture;
        }

        // Get first default full culture from a language file tag.
        // the language file can be missing (e.g. removed), use the default culture then
        var langFileCulture = StaticDataHelper.CultureDefaultFromFile(languageFile) ?? "en-US";
        return langFileCulture[..2] == culture4Tag[..2] ? culture4Tag : langFileCulture;
    }

    /// <summary>
    /// The page after turning the two factor authentication on or off: the page again, or the form with the
    /// message.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <returns>The page.</returns>
    private IActionResult TwoFactorResult(ServiceResult result)
    {
        if (result.Succeeded)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditSettings);
        }

        if (result.Failure == ServiceFailure.Validation)
        {
            this.BindData();
        }

        return this.FailureResult(result);
    }
}
