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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.InputModels;
using SpinYaff.Types.Objects.Commands.Admin;
using SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// The signature, the settings, the profile and the avatar of a user (moved from the UsersSignature, UsersSettings,
/// UsersProfile and UsersAvatar tabs).
/// </summary>
internal partial class UserAdminService
{
    /// <summary>
    /// The page of the texts of the user editor.
    /// </summary>
    private const string EditUserPage = "ADMIN_EDITUSER";

    /// <inheritdoc />
    public async Task<ServiceResult<string>> ValidateSignatureAsync(IForumActor admin, int userId, string signature)
    {
        var opened = this.CheckOpened(admin, userId, out _);

        if (opened is not null)
        {
            return ServiceResult<string>.From(opened);
        }

        // without rules nothing is allowed (the page had no limits then)
        var rules = await this.Get<IUserProfileService>().GetSignatureRulesAsync(userId, admin.BoardId);

        var allowedBbCodes = rules?.AllowedBbCodes ?? string.Empty;
        var allowedCharacters = rules?.AllowedCharacters ?? 0;

        signature ??= string.Empty;

        // prepared like the own signature page (no html, the content of code blocks is encoded)
        var body = HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(signature));

        // find forbidden BBCodes in signature
        var detectedBbCode = this.Get<IFormatMessage>().BBCodeForbiddenDetector(body, allowedBbCodes, ',');

        if (allowedBbCodes.IndexOf("ALL", StringComparison.Ordinal) < 0)
        {
            if (detectedBbCode.IsSet() && detectedBbCode != "ALL")
            {
                return ServiceResult<string>.From(ServiceResult.Fail(EditUserPage, "SIGNATURE_BBCODE_WRONG", detectedBbCode));
            }

            if (detectedBbCode.IsSet() && detectedBbCode == "ALL")
            {
                return ServiceResult<string>.From(ServiceResult.Fail(EditUserPage, "BBCODE_FORBIDDEN"));
            }
        }

        return signature.Length <= allowedCharacters
                   ? ServiceResult.Ok(this.Get<IBadWordReplace>().Replace(body))
                   : ServiceResult<string>.From(ServiceResult.Fail(EditUserPage, "SIGNATURE_MAX", allowedCharacters));
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UpdateSignatureAsync(IForumActor admin, int userId, string signature)
    {
        var opened = this.CheckOpened(admin, userId, out var user);

        if (opened is not null)
        {
            return opened;
        }

        ServiceResult result = ServiceResult.Ok();

        // an empty field is not sent (null), the signature is removed
        if (signature.IsSet())
        {
            // forbidden bb codes or a too long signature are not saved (like the own signature page)
            var validation = await this.ValidateSignatureAsync(admin, userId, signature);

            if (!validation.Succeeded)
            {
                return validation;
            }

            signature = validation.Value;

            var allowedCharacters =
                (await this.Get<IUserProfileService>().GetSignatureRulesAsync(userId, admin.BoardId))?.AllowedCharacters ?? 0;

            // the prepared signature can be longer (the encoded code blocks)
            if (signature.Length <= allowedCharacters)
            {
                this.CheckSignatureForSpam(user.Item1, signature);

                await this.GetRepository<User>().SaveSignatureAsync(userId, signature);
            }
            else
            {
                result = ServiceResult.Fail(EditUserPage, "SIGNATURE_MAX", allowedCharacters);
            }
        }
        else
        {
            await this.GetRepository<User>().SaveSignatureAsync(userId, null);
        }

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        return result;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UpdateSettingsAsync(IForumActor admin, int userId, AdminUserSettingsCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var opened = this.CheckOpened(admin, userId, out var user);

        if (opened is not null)
        {
            return opened;
        }

        // the current flags are taken from the database, the cached user can be outdated (e.g. approved in the meantime)
        var currentUser = await this.GetRepository<User>().GetByIdAsync(userId);

        if (currentUser is null)
        {
            return ServiceResult.NotFound();
        }

        var newEmail = command.Email?.Trim();

        // the fields of turned off options are not shown (and not sent), the user keeps the values
        var settings = this.Get<BoardSettings>();

        if (settings.AllowEmailChange && !string.Equals(newEmail, currentUser.Email, StringComparison.OrdinalIgnoreCase))
        {
            if (!ValidationHelper.IsValidEmail(newEmail))
            {
                return ServiceResult.Fail("EDIT_PROFILE", "BAD_EMAIL");
            }

            var userFromEmail = await this.Get<IAspNetUsersHelper>().GetUserByEmailAsync(command.Email.Trim());

            if (userFromEmail != null)
            {
                return ServiceResult.Fail("EDIT_PROFILE", "BAD_EMAIL");
            }

            try
            {
                await this.Get<IAspNetUsersHelper>().UpdateEmailAsync(user.Item2, command.Email.Trim());
            }
            catch (ApplicationException)
            {
                return ServiceResult.Fail("PROFILE", "DUPLICATED_EMAIL");
            }
        }

        string language = null;
        var culture = command.Language;
        var theme = command.Theme;

        if (!settings.AllowUserTheme)
        {
            theme = currentUser.ThemeFile;
        }
        else if (command.Theme.IsNotSet())
        {
            theme = null;
        }

        if (!settings.AllowUserLanguage)
        {
            language = currentUser.LanguageFile;
            culture = currentUser.Culture;
        }
        else if (command.Language.IsNotSet())
        {
            culture = null;
        }
        else
        {
            StaticDataHelper.Cultures().Where(row => culture == row.CultureTag).ForEach(row => language = row.CultureFile);

            // only the cultures of the list (the value is sent by the client)
            if (language is null)
            {
                culture = null;
            }
        }

        var flags = currentUser.UserFlags;

        // the option is only shown when the achievements are enabled (the value is sent by the client)
        if (settings.EnableAchievements)
        {
            flags.IsAchievementPopupDisabled = !command.AchievementPopup;
        }

        // save remaining settings to the DB
        await this.GetRepository<User>().SaveAsync(
            userId,
            flags,
            command.TimeZone,
            language,
            culture,
            theme,
            command.HideMe,
            command.Activity,
            command.PageSize);

        if (user.Item1.UserFlags.IsGuest)
        {
            this.GetRepository<Registry>().Save("timezone", command.TimeZone, admin.BoardId);
        }

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        this.Get<IDataCache>().Clear();

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ProfileSaveState>> UpdateProfileAsync(IForumActor admin, int userId, EditProfileInputModel input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var opened = this.CheckOpened(admin, userId, out _);

        if (opened is not null)
        {
            return ServiceResult<ProfileSaveState>.From(opened);
        }

        // the checks of the own profile, with the texts of the user editor (no spam check, no required fields)
        return await this.Get<IUserProfileService>().UpdateProfileAsync(admin, userId, input, ProfileEditor.Admin);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAvatarAsync(IForumActor admin, int userId)
    {
        var opened = this.CheckOpened(admin, userId, out _);

        return opened ?? await this.Get<IUserProfileService>().DeleteAvatarAsync(admin, userId);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> SetGalleryAvatarAsync(IForumActor admin, int userId, string path)
    {
        var opened = this.CheckOpened(admin, userId, out _);

        return opened is not null
                   ? ServiceResult<bool>.From(opened)
                   : await this.Get<IUserProfileService>().SetGalleryAvatarAsync(admin, userId, path);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<AvatarUploadOutcome>> UploadAvatarAsync(
        IForumActor admin,
        int userId,
        Stream content,
        string fileName,
        long length)
    {
        var opened = this.CheckOpened(admin, userId, out _);

        return opened is not null
                   ? ServiceResult<AvatarUploadOutcome>.From(opened)
                   : await this.Get<IUserProfileService>().UploadAvatarAsync(admin, userId, content, fileName, length);
    }

    /// <summary>
    /// Logs a signature with a spam word for a user with few posts (the user is not deleted here).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="signature">The signature.</param>
    private void CheckSignatureForSpam(User user, string signature)
    {
        var settings = this.Get<BoardSettings>();

        if (user.NumPosts >= settings.IgnoreSpamWordCheckPostCount
            || !this.Get<ISpamWordCheck>().CheckForSpamWord(signature, out var result))
        {
            return;
        }

        switch (settings.BotHandlingOnRegister)
        {
            // Log and Send Message to Admins
            case 1:
                this.Get<ILogger<UserAdminService>>().SpamBotDetected(
                    user.ID,
                    $"""
                     Internal Spam Word Check detected a SPAM BOT: (user name : '{user.Name}', user id : '{user.ID}')
                     after the user included a spam word in his/her signature: {result}
                     """);
                break;
            case 2:
            {
                this.Get<ILogger<UserAdminService>>().SpamBotDetected(
                    user.ID,
                    $"""
                     Internal Spam Word Check detected a SPAM BOT: (
                                                                            user name : '{user.Name}',
                                                                            user id : '{user.ID}')
                                                                      after the user included a spam word in his/her signature: {result}, user was deleted and the name, email and IP Address are banned.
                     """);

                break;
            }
        }
    }
}
