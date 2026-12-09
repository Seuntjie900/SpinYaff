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

namespace SpinYaff.Core.Services.Profiles;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;

using FarsiLibrary.Core.Utils;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using MimeKit;

using SpinYaff.Configuration;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Identity;
using SpinYaff.Core.Model;
using SpinYaff.Core.Utilities.StringUtils;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.InputModels;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// The profile and the settings of a user (moved from the profile pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal partial class UserProfileService : IUserProfileService, IHaveServiceLocator
{
    private const string EditProfilePage = "EDIT_PROFILE";

    private readonly UnicodeEncoder unicodeEncoder = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="UserProfileService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public UserProfileService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    private BoardSettings BoardSettings => this.Get<BoardSettings>();

    private IAspNetUsersHelper Users => this.Get<IAspNetUsersHelper>();

    /// <inheritdoc />
    public async Task<List<ProfileDefinition>> GetCustomProfileAsync(
        IForumActor actor,
        int userId,
        IEnumerable<ProfileCustom> values = null)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!CanEdit(actor, userId))
        {
            return [];
        }

        var userValues = values?.ToList()
                         ?? await this.GetRepository<ProfileCustom>().GetAsync(p => p.UserID == userId);

        var fields = await this.GetRepository<ProfileDefinition>().GetByBoardIdAsync(actor.BoardId);

        foreach (var field in fields)
        {
            var userValue = userValues.FirstOrDefault(p => p.ProfileDefinitionID == field.ID);

            if (userValue != null)
            {
                field.Value = userValue.Value;
            }
            else if (field.DefaultValue.IsSet())
            {
                field.Value = field.DefaultValue;
            }
        }

        return fields;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ProfileSaveState>> UpdateProfileAsync(
        IForumActor actor,
        int userId,
        EditProfileInputModel input,
        ProfileEditor editor = ProfileEditor.Own)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(input);

        // the user editor of the admins: its texts, no spam check and the required fields are not needed
        var isOwnEditor = editor == ProfileEditor.Own;
        var textPage = isOwnEditor ? EditProfilePage : "ADMIN_EDITUSER";

        var target = await this.GetTargetAsync(actor, userId);

        if (!target.Succeeded)
        {
            return ServiceResult<ProfileSaveState>.From(target);
        }

        var (user, membershipUser) = target.Value;

        var userName = user.DisplayOrUserName();

        if (input.HomePage.IsSet())
        {
            // add http:// by default
            if (!Regex.IsMatch(
                    input.HomePage.Trim(),
                    @"^(http|https|ftp|ftps|git|svn|news)\://.*",
                    RegexOptions.NonBacktracking))
            {
                input.HomePage = $"https://{input.HomePage.Trim()}";
            }

            if (!ValidationHelper.IsValidUrl(input.HomePage))
            {
                return Invalid<ProfileSaveState>("PROFILE", "BAD_HOME");
            }

            // Check for spam (the own profile)
            if (isOwnEditor && actor.UserId == user.ID && user.NumPosts < this.BoardSettings.IgnoreSpamWordCheckPostCount
                                        && this.Get<ISpamWordCheck>().CheckForSpamWord(input.HomePage, out _))
            {
                switch (this.BoardSettings.BotHandlingOnRegister)
                {
                    // Log and Send Message to Admins
                    case 1:
                        this.Get<ILogger<UserProfileService>>().Log(
                            null,
                            "Bot Detected",
                            $"Internal Spam Word Check detected a SPAM BOT: (user name : '{userName}', user id : '{user.ID}') after the user changed the profile Homepage url to: {input.HomePage}",
                            EventLogTypes.SpamBotDetected);
                        break;
                    case 2:
                        this.Get<ILogger<UserProfileService>>().Log(
                            null,
                            "Bot Detected",
                            $"Internal Spam Word Check detected a SPAM BOT: (user name : '{userName}', user id : '{user.ID}') after the user changed the profile Homepage url to: {input.HomePage}, user was deleted and the name, email and IP Address are banned.",
                            EventLogTypes.SpamBotDetected);

                        // Kill user
                        await this.Users.DeleteAndBanUserAsync(user, membershipUser, user.IP);

                        // the user is deleted and logged out, nothing is saved
                        return ServiceResult.Ok(ProfileSaveState.UserBanned);
                }
            }
        }

        if (input.Blog.IsSet() && !ValidationHelper.IsValidUrl(input.Blog.Trim()))
        {
            return Invalid<ProfileSaveState>("PROFILE", "BAD_WEBLOG");
        }

        string displayName = null;

        if (this.BoardSettings.EnableDisplayName && this.BoardSettings.AllowDisplayNameModification)
        {
            // an empty field is a too short name
            var newDisplayName = input.DisplayName?.Trim() ?? string.Empty;

            // Check if name matches the required minimum length
            if (newDisplayName.Length < this.BoardSettings.DisplayNameMinLength)
            {
                return Invalid<ProfileSaveState>(textPage, "USERNAME_TOOSMALL", this.BoardSettings.DisplayNameMinLength);
            }

            // Check if name matches the required maximum length
            if (newDisplayName.Length > this.BoardSettings.UserNameMaxLength)
            {
                return Invalid<ProfileSaveState>(textPage, "USERNAME_TOOLONG", this.BoardSettings.UserNameMaxLength);
            }

            if (newDisplayName != user.DisplayName)
            {
                // the same rules as for the registration (e.g. the guest can't be impersonated)
                if (!await UserHelper.IsAllowedNameAsync(newDisplayName, actor.BoardId))
                {
                    return Invalid<ProfileSaveState>("COMMON", "BAD_USERNAME");
                }

                if (this.Get<IUserDisplayName>().FindUserByName(newDisplayName) != null)
                {
                    return Invalid<ProfileSaveState>("REGISTER", "ALREADY_REGISTERED_DISPLAYNAME");
                }

                displayName = newDisplayName;
            }
        }

        if (input.Interests.IsSet() && input.Interests.Trim().Length > 4000)
        {
            return Invalid<ProfileSaveState>(textPage, "FIELD_TOOLONG", this.GetText(EditProfilePage, "INTERESTS"), 4000);
        }

        if (input.Occupation.IsSet() && input.Occupation.Trim().Length > 400)
        {
            return Invalid<ProfileSaveState>(textPage, "FIELD_TOOLONG", this.GetText(EditProfilePage, "OCCUPATION"), 400);
        }

        // the columns have 255 characters (the homepage with the "https://" added above)
        var tooLongField = new[]
                               {
                                   (input.RealName, "REALNAME2"), (input.Location, "WHERE"), (input.City, "CITY"),
                                   (input.HomePage, "HOMEPAGE2"), (input.Blog, "WEBLOG2")
                               }.FirstOrDefault(f => f.Item1.IsSet() && f.Item1.Trim().Length > 255).Item2;

        if (tooLongField is not null)
        {
            return Invalid<ProfileSaveState>(textPage, "FIELD_TOOLONG", this.GetText(EditProfilePage, tooLongField), 255);
        }

        // the required fields and the types are taken from the database (the client can leave out fields)
        var definitions = await this.GetRepository<ProfileDefinition>().GetByBoardIdAsync(actor.BoardId);

        var invalidField = CustomProfileHelper.FindInvalidField(definitions, input.CustomProfile, isOwnEditor, out var isNumberError);

        if (invalidField is not null)
        {
            return Invalid<ProfileSaveState>(
                EditProfilePage,
                isNumberError ? "NEED_CUSTOM_NUMBER" : "NEED_CUSTOM",
                this.unicodeEncoder.XSSEncode(invalidField.Name));
        }

        await this.UpdateMembershipProfileAsync(user, membershipUser, input);

        // save display name
        await this.GetRepository<User>().UpdateDisplayNameAsync(user, displayName);

        this.SaveCustomProfile(user.ID, definitions, input.CustomProfile);

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(user.ID));

        this.Get<IDataCache>().Clear();

        return ServiceResult.Ok(ProfileSaveState.Saved);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<SettingsOutcome>> UpdateSettingsAsync(
        IForumActor actor,
        int userId,
        UpdateSettingsCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        var target = await this.GetTargetAsync(actor, userId);

        if (!target.Succeeded)
        {
            return ServiceResult<SettingsOutcome>.From(target);
        }

        var (user, membershipUser) = target.Value;
        var settings = this.BoardSettings;

        string changeEmailSentTo = null;

        if (settings.AllowEmailChange && command.Email.IsSet()
                                      && !command.Email.Trim().Equals(user.Email, StringComparison.OrdinalIgnoreCase))
        {
            var newEmail = command.Email.Trim();

            if (!ValidationHelper.IsValidEmail(newEmail))
            {
                return Invalid<SettingsOutcome>(EditProfilePage, "BAD_EMAIL");
            }

            if (await this.Users.GetUserByEmailAsync(newEmail) != null)
            {
                return Invalid<SettingsOutcome>(EditProfilePage, "DUPLICATED_EMAIL");
            }

            // the password is needed, a session alone can not take over the account
            if (!this.IsCurrentPassword(membershipUser, command.CurrentPassword))
            {
                return Invalid<SettingsOutcome>(EditProfilePage, "WRONG_PASSWORD");
            }

            // the address is changed after it is confirmed (Approve page)
            await this.SendChangeEmailConfirmationAsync(user, membershipUser, newEmail);

            changeEmailSentTo = newEmail;
        }

        string language = null;
        var culture = command.Language;
        var theme = command.Theme;

        // the selects of turned off options are not shown (and not sent), the user keeps the values
        if (!settings.AllowUserTheme)
        {
            theme = user.ThemeFile;
        }
        else if (command.Theme.IsNotSet() || StaticDataHelper.Themes().All(x => x.Value != command.Theme))
        {
            // only the themes of the list (the value is sent by the client)
            theme = null;
        }

        // only the time zones of the list, otherwise the user keeps the time zone
        var timeZone = StaticDataHelper.TimeZones().Any(x => x.Value == command.TimeZone)
                           ? command.TimeZone
                           : user.TimeZone;

        if (!settings.AllowUserLanguage)
        {
            language = user.LanguageFile;
            culture = user.Culture;
        }
        else if (command.Language.IsNotSet())
        {
            culture = null;
        }
        else
        {
            StaticDataHelper.Cultures().Where(row => culture == row.CultureTag)
                .ForEach(row => language = row.CultureFile);

            // only the cultures of the list (the value is sent by the client)
            if (language is null)
            {
                culture = null;
            }
        }

        // the option is only shown when the users can hide themselves (the value is sent by the client)
        var hideMe = settings.AllowUserHideHimself || actor.IsAdmin ? command.HideMe : user.UserFlags.IsActiveExcluded;

        var flags = user.UserFlags;

        // the option is only shown when the achievements are enabled (the value is sent by the client)
        if (settings.EnableAchievements)
        {
            flags.IsAchievementPopupDisabled = !command.AchievementPopup;
        }

        // save remaining settings to the DB
        await this.GetRepository<User>().SaveAsync(
            user.ID,
            flags,
            timeZone,
            language,
            culture,
            theme,
            hideMe,
            command.Activity,
            command.PageSize);

        if (user.UserFlags.IsGuest)
        {
            this.GetRepository<Registry>().Save("timezone", timeZone, actor.BoardId);
        }

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(user.ID));

        this.Get<IDataCache>().Clear();

        return ServiceResult.Ok(new SettingsOutcome(changeEmailSentTo));
    }

    /// <inheritdoc />
    public async Task<ServiceResult> EnableTwoFactorAsync(
        IForumActor actor,
        string key,
        string code,
        string currentPassword)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var target = await this.GetTargetAsync(actor, actor.UserId);

        if (!target.Succeeded)
        {
            return target;
        }

        var membershipUser = target.Value.Membership;

        // an enabled 2FA can not be replaced by a new key without the current code (disable it first)
        if (membershipUser.TwoFactorEnabled)
        {
            return ServiceResult.Ok();
        }

        // the password is needed, a session alone can not lock the user out with an own authenticator
        if (!this.IsCurrentPassword(membershipUser, currentPassword))
        {
            return ServiceResult.Fail(EditProfilePage, "WRONG_PASSWORD");
        }

        if (!this.Get<ITwoFactorAuthService>().ValidatePin(key, code))
        {
            return ServiceResult.Fail("EDIT_SETTINGS", "WRONG_CODE");
        }

        await this.Users.SetTwoFactorEnabledAsync(membershipUser, key);

        // the security stamp changed, the other logins end: this login gets the new stamp
        await this.Get<SignInManager<AspNetUsers>>().RefreshSignInAsync(membershipUser);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DisableTwoFactorAsync(IForumActor actor, string code)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var target = await this.GetTargetAsync(actor, actor.UserId);

        if (!target.Succeeded)
        {
            return target;
        }

        var membershipUser = target.Value.Membership;

        // the code must match the stored key of the user (the key of the form is sent by the client)
        var userKey = membershipUser.MobilePIN;

        if (!membershipUser.TwoFactorEnabled || userKey.IsNotSet()
                                             || !this.Get<ITwoFactorAuthService>().ValidatePin(userKey, code))
        {
            return ServiceResult.Fail("EDIT_SETTINGS", "WRONG_CODE");
        }

        await this.Users.SetTwoFactorDisabledAsync(membershipUser, userKey);

        // the security stamp changed, the other logins end: this login gets the new stamp
        await this.Get<SignInManager<AspNetUsers>>().RefreshSignInAsync(membershipUser);

        return ServiceResult.Ok();
    }

    /// <summary>
    /// A user changes the own profile, an admin the profile of any user.
    /// </summary>
    private static bool CanEdit(IForumActor actor, int userId)
    {
        return !actor.IsGuest && (actor.UserId == userId || actor.IsAdmin);
    }

    private static ServiceResult<T> Invalid<T>(string page, string tag, params object[] args)
    {
        return ServiceResult<T>.From(ServiceResult.Fail(page, tag, args));
    }

    /// <summary>
    /// Gets the user (of the board) and the membership user the actor may change.
    /// </summary>
    private async Task<ServiceResult<(User User, AspNetUsers Membership)>> GetTargetAsync(IForumActor actor, int userId)
    {
        if (!CanEdit(actor, userId))
        {
            return ServiceResult<(User, AspNetUsers)>.From(ServiceResult.AccessDenied());
        }

        var user = actor.UserId == userId ? actor.User : await this.GetRepository<User>().GetByIdAsync(userId);

        if (user is null || user.BoardID != actor.BoardId)
        {
            return ServiceResult<(User, AspNetUsers)>.From(ServiceResult.NotFound());
        }

        var membershipUser = await this.Users.GetMembershipUserByIdAsync(user.ID);

        return membershipUser is null
                   ? ServiceResult<(User, AspNetUsers)>.From(ServiceResult.NotFound())
                   : ServiceResult.Ok((user, membershipUser));
    }

    private string GetText(string page, string tag)
    {
        return this.Get<ILocalization>().GetText(page, tag);
    }

    private bool IsCurrentPassword(AspNetUsers user, string currentPassword)
    {
        if (user.PasswordHash.IsNotSet())
        {
            return true;
        }

        return currentPassword.IsSet() && this.Users.PasswordHasher.VerifyHashedPassword(
                   user,
                   user.PasswordHash,
                   currentPassword) != PasswordVerificationResult.Failed;
    }

    private async Task SendChangeEmailConfirmationAsync(User user, AspNetUsers membershipUser, string newEmail)
    {
        var token = await this.Get<AspNetUsersManager>().GenerateChangeEmailTokenAsync(membershipUser, newEmail);

        var code = HttpUtility.UrlEncode(token, Encoding.UTF8);

        // only the latest request is valid
        await this.GetRepository<CheckEmail>().DeleteAsync(c => c.UserID == user.ID);
        await this.GetRepository<CheckEmail>().SaveAsync(user.ID, code, newEmail);

        var userName = user.DisplayOrUserName();

        var changeEmail = new TemplateEmail("CHANGEEMAIL")
                          {
                              TemplateParams =
                              {
                                  ["{user}"] = userName,
                                  ["{newemail}"] = newEmail,
                                  ["{link}"] = this.Get<ILinkBuilder>().GetAbsoluteLink(
                                      ForumPages.Account_Approve,
                                      new { code }),
                                  ["{key}"] = code
                              }
                          };

        await changeEmail.SendEmailAsync(
            new MailboxAddress(userName, newEmail),
            string.Format(this.GetText(EditProfilePage, "CHANGE_EMAIL_SUBJECT"), this.BoardSettings.Name));
    }

    /// <summary>
    /// Saves the profile fields of the membership user.
    /// </summary>
    private Task<IdentityResult> UpdateMembershipProfileAsync(User user, AspNetUsers membershipUser, EditProfileInputModel input)
    {
        var genders = StaticDataHelper.Gender().ToList();

        // only known countries and regions are saved, the values are sent by the client
        var country = input.Country.IsSet()
                      && StaticDataHelper.Countries().Any(c => c.Value.IsSet() && c.Value == input.Country.Trim())
                          ? input.Country.Trim()
                          : null;

        var region = country != null && input.Region.IsSet()
                     && StaticDataHelper.Regions(country).Any(r => r.Value.IsSet() && r.Value == input.Region.Trim())
                         ? input.Region.Trim()
                         : string.Empty;

        var userProfile = new ProfileInfo
                          {
                              Country = country,
                              Region = region,
                              City = input.City.IsSet() ? input.City.Trim() : null,
                              Location = input.Location.IsSet() ? input.Location.Trim() : null,
                              Homepage = input.HomePage.IsSet() ? input.HomePage.Trim() : null,
                              RealName = input.RealName.IsSet() ? input.RealName.Trim() : null,
                              Occupation = input.Occupation.IsSet() ? input.Occupation.Trim() : null,
                              Interests = input.Interests.IsSet() ? input.Interests.Trim() : null,
                              Gender = genders.FindIndex(g => g.Value == input.Gender),
                              Blog = input.Blog.IsSet() ? input.Blog.Trim() : null
                          };

        var cultureInfo = CultureInfoHelper.GetCultureByUser(this.BoardSettings, user);

        DateTime userBirthdate;

        if (this.BoardSettings.UseFarsiCalender && cultureInfo.IsFarsiCulture())
        {
            try
            {
                var persianDate = new PersianDate(input.Birthday.PersianNumberToEnglish());

                userBirthdate = PersianDateConverter.ToGregorianDateTime(persianDate);
            }
            catch (Exception)
            {
                userBirthdate = DateTimeHelper.SqlDbMinTime().Date;
            }

            // the minimum date is "no birthday" (the empty field showed it and it was saved)
            if (userBirthdate > DateTimeHelper.SqlDbMinTime().Date)
            {
                userProfile.Birthday = userBirthdate.Date;
            }
        }
        else
        {
            DateTime.TryParse(input.Birthday, cultureInfo, DateTimeStyles.None, out userBirthdate);

            // the minimum date is "no birthday" (the empty field showed it and it was saved)
            if (userBirthdate > DateTimeHelper.SqlDbMinTime().Date)
            {
                // Attention! This is stored in profile in the user timezone date
                userProfile.Birthday = userBirthdate.Date;
            }
        }

        membershipUser.Profile_Birthday = userProfile.Birthday;
        membershipUser.Profile_Blog = userProfile.Blog;
        membershipUser.Profile_Gender = userProfile.Gender;
        membershipUser.Profile_Homepage = userProfile.Homepage;
        membershipUser.Profile_Interests = userProfile.Interests;
        membershipUser.Profile_Location = userProfile.Location;
        membershipUser.Profile_Country = userProfile.Country;
        membershipUser.Profile_Region = userProfile.Region;
        membershipUser.Profile_City = userProfile.City;
        membershipUser.Profile_Occupation = userProfile.Occupation;
        membershipUser.Profile_RealName = userProfile.RealName;

        return this.Users.UpdateUserAsync(membershipUser);
    }

    /// <summary>
    /// Saves the custom profile.
    /// </summary>
    private void SaveCustomProfile(int userId, List<ProfileDefinition> definitions, List<ProfileDefinition> values)
    {
        if (values.NullOrEmpty())
        {
            return;
        }

        this.GetRepository<ProfileCustom>().Delete(x => x.UserID == userId);

        // the fields of the board are taken from the database, the ids, types and lengths are sent by the client
        values.ForEach(
            item =>
            {
                var definition = definitions.FirstOrDefault(d => d.ID == item.ID);

                if (definition is null)
                {
                    return;
                }

                if (definition.Length > 0 && item.Value?.Length > definition.Length)
                {
                    item.Value = item.Value[..definition.Length];
                }

                var type = definition.DataType.ToEnum<DataType>();

                switch (type)
                {
                    case DataType.Number:
                    case DataType.Text:
                    {
                        if (item.Value.IsSet())
                        {
                            this.GetRepository<ProfileCustom>().Insert(
                                new ProfileCustom { UserID = userId, ProfileDefinitionID = item.ID, Value = item.Value });
                        }

                        break;
                    }

                    case DataType.Check:
                    {
                        this.GetRepository<ProfileCustom>().Insert(
                            new ProfileCustom { UserID = userId, ProfileDefinitionID = item.ID, Value = item.Value });

                        break;
                    }
                }
            });
    }
}
