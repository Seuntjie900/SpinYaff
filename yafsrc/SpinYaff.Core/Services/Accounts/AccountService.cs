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

namespace SpinYaff.Core.Services.Accounts;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Configuration;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Core.Utilities.StringUtils;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Accounts;

/// <summary>
/// The accounts of the forum (moved from the account pages, the change password and delete account pages and
/// the admin's register user page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal partial class AccountService : IAccountService, IHaveServiceLocator
{
    private const string RegisterPage = "REGISTER";

    private const string AdminRegisterPage = "ADMIN_REGUSER";

    private readonly UnicodeEncoder unicodeEncoder = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public AccountService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    private BoardSettings BoardSettings => this.Get<BoardSettings>();

    private bool HostManagesAccounts => this.Get<BoardConfiguration>().HostManagesAccounts;

    /// <inheritdoc />
    public async Task<ServiceResult<RegistrationOutcome>> RegisterAsync(
        IForumActor actor,
        RegisterCommand command,
        RegistrationOptions options = null)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        options ??= new RegistrationOptions();

        // the admin page is closed when the host manages the accounts, the register page when registrations are
        // disabled (the register page also with a post of the form)
        if (options.CreatedByAdmin ? this.HostManagesAccounts : this.BoardSettings.DisableRegistrations)
        {
            return ServiceResult<RegistrationOutcome>.From(ServiceResult.AccessDenied());
        }

        var validation = options.CreatedByAdmin
                             ? await this.ValidateAdminRegistrationAsync(actor, command)
                             : await this.ValidateRegistrationAsync(actor, command);

        if (!validation.Result.Succeeded)
        {
            return ServiceResult<RegistrationOutcome>.From(validation.Result);
        }

        // the names are validated trimmed (and trimmed on the login), the password is used as typed (like on the
        // login)
        var userName = command.UserName.Trim();
        var email = command.Email.Trim();

        var approve = options.CreatedByAdmin && options.Approve;

        var user = new AspNetUsers
                   {
                       Id = Guid.NewGuid().ToString(),
                       ApplicationId = this.BoardSettings.ApplicationId,
                       UserName = userName,
                       LoweredUserName = userName.ToLower(),
                       Email = email,
                       LoweredEmail = email.ToLower(),

                       // approved right away (by an admin) the address is not verified by the user
                       IsApproved = approve,
                       EmailConfirmed = approve,
                       Profile_Birthday = null
                   };

        var result = await this.Get<IAspNetUsersHelper>().CreateUserAsync(user, command.Password);

        if (!result.Succeeded)
        {
            // error of some kind
            return ServiceResult<RegistrationOutcome>.From(
                ServiceResult.FailText(result.Errors.FirstOrDefault()?.Description));
        }

        // setup initial roles (if any) for this user
        await this.Get<IAspNetRolesHelper>().SetupUserRolesAsync(actor.BoardId, user);

        // create the user in the YAF DB as well as sync roles...
        var userId = options.CreatedByAdmin
                         ? await this.Get<IAspNetRolesHelper>().CreateForumUserAsync(user, actor.BoardId)
                         : await this.Get<IAspNetRolesHelper>().CreateForumUserAsync(
                               user,
                               command.DisplayName?.Trim(),
                               actor.BoardId);

        if (userId is null)
        {
            // something is seriously wrong here (the pages show the failure info page)
            return ServiceResult<RegistrationOutcome>.From(
                ServiceResult.Fail(AccountErrors.CreateFailed, MessageTypes.danger));
        }

        this.Get<IRaiseEvent>().Raise(new UserRegisteredEvent(userId.Value));

        return options.CreatedByAdmin
                   ? ServiceResult.Ok(await this.CompleteAdminRegistrationAsync(user, userId.Value, approve))
                   : ServiceResult.Ok(await this.CompleteRegistrationAsync(command, user, userId.Value, validation.IsPossibleSpamBot));
    }

    /// <inheritdoc />
    public async Task<List<ProfileDefinition>> GetRegistrationProfileFieldsAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return [.. (await this.GetRepository<ProfileDefinition>().GetByBoardIdAsync(actor.BoardId))
            .Where(profileDef => profileDef.ShowOnRegisterPage)];
    }

    /// <summary>
    /// The checks of the register page, in its order (the user name, the display name, the custom profile, the
    /// spam bot check).
    /// </summary>
    private async Task<(ServiceResult Result, bool IsPossibleSpamBot)> ValidateRegistrationAsync(
        IForumActor actor,
        RegisterCommand command)
    {
        var userName = command.UserName.Trim();

        // username cannot contain semicolon, be the guest name or a bad word
        if (!await UserHelper.IsAllowedNameAsync(userName, actor.BoardId))
        {
            return (ServiceResult.Fail(RegisterPage, "BAD_USERNAME"), false);
        }

        if (userName.Length < this.BoardSettings.DisplayNameMinLength)
        {
            return (Danger(RegisterPage, "USERNAME_TOOSMALL", this.BoardSettings.DisplayNameMinLength), false);
        }

        if (userName.Length > this.BoardSettings.UserNameMaxLength)
        {
            return (Danger(RegisterPage, "USERNAME_TOOLONG", this.BoardSettings.UserNameMaxLength), false);
        }

        if (this.BoardSettings.EnableDisplayName && command.DisplayName.IsSet())
        {
            var displayName = command.DisplayName.Trim();

            // Check if name matches the required minimum length
            if (displayName.Length < this.BoardSettings.DisplayNameMinLength)
            {
                return (ServiceResult.Fail(RegisterPage, "USERNAME_TOOSMALL", this.BoardSettings.DisplayNameMinLength), false);
            }

            // Check if name matches the required maximum length
            if (displayName.Length > this.BoardSettings.UserNameMaxLength)
            {
                return (ServiceResult.Fail(RegisterPage, "USERNAME_TOOLONG", this.BoardSettings.UserNameMaxLength), false);
            }

            // the same rules as for the user name (another user or the guest can not be impersonated)
            if (!await UserHelper.IsAllowedNameAsync(displayName, actor.BoardId))
            {
                return (ServiceResult.Fail(RegisterPage, "BAD_USERNAME"), false);
            }

            if (this.Get<IUserDisplayName>().FindUserByName(displayName.Trim()) != null)
            {
                return (ServiceResult.Fail(RegisterPage, "ALREADY_REGISTERED_DISPLAYNAME"), false);
            }
        }

        // the required fields and the types are taken from the database (the client can leave out fields),
        // only the fields shown on the register page are checked
        var invalidField = CustomProfileHelper.FindInvalidField(
            (await this.GetRepository<ProfileDefinition>().GetByBoardIdAsync(actor.BoardId)).Where(d => d.ShowOnRegisterPage),
            command.CustomProfile,
            true,
            out var isNumberError);

        if (invalidField is not null)
        {
            return (ServiceResult.Fail(
                        "EDIT_PROFILE",
                        isNumberError ? "NEED_CUSTOM_NUMBER" : "NEED_CUSTOM",
                        this.unicodeEncoder.XSSEncode(invalidField.Name)), false);
        }

        // Check user for bot
        var userIpAddress = actor.IpAddress;

        var check = await this.Get<ISpamCheck>().CheckUserForSpamBotAsync(userName, command.Email, userIpAddress);

        if (!check.IsBot)
        {
            return (ServiceResult.Ok(), false);
        }

        // Flag user as spambot
        this.GetRepository<Registry>().IncrementDeniedRegistrations();

        this.Get<ILogger<AccountService>>().Log(
            null,
            "Bot Detected",
            $"""
             Bot Check detected a possible SPAM BOT: (user name : '{userName}',
                                               email : '{command.Email}', ip: '{userIpAddress}', reason : {check.Result}), user was rejected.
             """,
            EventLogTypes.SpamBotDetected);

        if (this.BoardSettings.BanBotIpOnDetection)
        {
            this.Get<IRaiseEvent>().Raise(new BanUserEvent(actor.UserId, userName, command.Email, userIpAddress));
        }

        if (!this.BoardSettings.BotHandlingOnRegister.Equals(2))
        {
            return (ServiceResult.Ok(), true);
        }

        this.GetRepository<Registry>().IncrementBannedUsers();

        return (Danger(RegisterPage, "BOT_MESSAGE"), true);
    }

    /// <summary>
    /// The checks of the admin's register user page, in its order.
    /// </summary>
    private async Task<(ServiceResult Result, bool IsPossibleSpamBot)> ValidateAdminRegistrationAsync(
        IForumActor actor,
        RegisterCommand command)
    {
        var newEmail = command.Email.Trim();
        var newUsername = command.UserName.Trim();

        // the rules of the register page: the name of the guest (it was linked to the guest user, the guest got
        // the roles of the new user), a semicolon or a bad word, the length of the name
        if (!await UserHelper.IsAllowedNameAsync(newUsername, actor.BoardId))
        {
            return (Danger("COMMON", "BAD_USERNAME"), false);
        }

        if (newUsername.Length < this.BoardSettings.DisplayNameMinLength)
        {
            return (Danger(AdminRegisterPage, "USERNAME_TOOSMALL", this.BoardSettings.DisplayNameMinLength), false);
        }

        if (newUsername.Length > this.BoardSettings.UserNameMaxLength)
        {
            return (Danger(AdminRegisterPage, "USERNAME_TOOLONG", this.BoardSettings.UserNameMaxLength), false);
        }

        if (!ValidationHelper.IsValidEmail(newEmail))
        {
            return (Danger(AdminRegisterPage, "MSG_INVALID_MAIL"), false);
        }

        if (this.Get<IAspNetUsersHelper>().UserExists(newUsername, newEmail))
        {
            return (Danger(AdminRegisterPage, "MSG_NAME_EXISTS"), false);
        }

        return (ServiceResult.Ok(), false);
    }

    /// <summary>
    /// The custom profile, the verification mail or the approval of an admin (a possible spam bot).
    /// </summary>
    private async Task<RegistrationOutcome> CompleteRegistrationAsync(
        RegisterCommand command,
        AspNetUsers user,
        int userId,
        bool isPossibleSpamBot)
    {
        this.SaveCustomProfile(command.CustomProfile, userId);

        if (isPossibleSpamBot && this.BoardSettings.BotHandlingOnRegister.Equals(1))
        {
            // the account waits for the approval of an admin, no verification mail is sent (the page said that a
            // verification mail was sent, the user could not get one); with "Do nothing" the user is registered
            // like everyone else (the user got no verification mail and could never log in)
            await this.Get<ISendNotification>().SendSpamBotNotificationToAdminsAsync(user, userId);

            return new RegistrationOutcome(userId, user, RegistrationState.WaitsForApproval);
        }

        if (this.BoardSettings.NotificationOnUserRegisterEmailList.IsSet())
        {
            // send user register notification to the following admin users...
            await this.Get<ISendNotification>().SendRegistrationNotificationEmailAsync(user, userId);
        }

        // handle e-mail verification
        try
        {
            await this.Get<ISendNotification>().SendVerificationEmailAsync(user, user.Email, userId);
        }
        catch (Exception x)
        {
            // the account is created, the verification mail can be sent again on the login page
            this.Get<ILogger<AccountService>>().Error(x, $"Verification mail to {user.Email} failed");

            return new RegistrationOutcome(userId, user, RegistrationState.MailFailed, x.Message);
        }

        return new RegistrationOutcome(userId, user, RegistrationState.VerificationSent);
    }

    /// <summary>
    /// The verification mail of an account created by an admin (not for an approved account).
    /// </summary>
    private async Task<RegistrationOutcome> CompleteAdminRegistrationAsync(AspNetUsers user, int userId, bool approve)
    {
        if (approve)
        {
            return new RegistrationOutcome(userId, user, RegistrationState.Approved);
        }

        try
        {
            await this.Get<ISendNotification>().SendVerificationEmailAsync(user, user.Email, userId, user.UserName);
        }
        catch (Exception x)
        {
            // the user is created, the verification mail can be sent again on the admin index
            this.Get<ILogger<AccountService>>().Error(x, $"Verification mail to {user.Email} failed");

            return new RegistrationOutcome(userId, user, RegistrationState.MailFailed, x.Message);
        }

        return new RegistrationOutcome(userId, user, RegistrationState.VerificationSent);
    }

    /// <summary>
    /// Saves the custom profile fields shown on the register page.
    /// </summary>
    private void SaveCustomProfile(IReadOnlyList<ProfileDefinition> values, int userId)
    {
        if (values.NullOrEmpty())
        {
            return;
        }

        // the fields of the board are taken from the database, the ids, types and lengths are sent by the client,
        // only the fields shown on the register page are saved
        var definitions = this.GetRepository<ProfileDefinition>().GetByBoardId().Where(d => d.ShowOnRegisterPage).ToList();

        foreach (var item in values)
        {
            var definition = definitions.FirstOrDefault(d => d.ID == item.ID);

            if (definition is null)
            {
                continue;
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
        }
    }

    private static ServiceResult Danger(string page, string tag, params object[] args)
    {
        return ServiceResult.Fail(new ServiceError(page, tag, args), MessageTypes.danger);
    }
}
