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
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Identity;
using SpinYaff.Core.Model;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Accounts;

/// <summary>
/// The e-mail verification, sign in and out, the password and deleting the own account.
/// </summary>
internal partial class AccountService
{
    private const int MaxFailedAttempts = 10;

    private const int MaxEmailsPerWindow = 3;

    private static readonly TimeSpan EmailWindow = TimeSpan.FromHours(1);

    private IAspNetUsersHelper Users => this.Get<IAspNetUsersHelper>();

    /// <inheritdoc />
    public async Task<ServiceResult<EmailConfirmation>> ConfirmEmailAsync(IForumActor actor, string key)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (this.HostManagesAccounts)
        {
            return ServiceResult<EmailConfirmation>.From(ServiceResult.AccessDenied());
        }

        var userEmail = key.IsNotSet() ? null : await this.GetRepository<CheckEmail>().UpdateAsync(key);

        if (userEmail is null)
        {
            return ServiceResult<EmailConfirmation>.From(ServiceResult.Fail("APPROVE", "email_verify_failed"));
        }

        var user = await this.Users.GetUserByEmailAsync(userEmail.Email);

        // no account has the address yet, the link confirms the new address of an email change
        if (user is null)
        {
            return await this.ConfirmEmailChangeAsync(actor, userEmail, key);
        }

        var result = await this.Users.ConfirmUserEmailAsync(user, HttpUtility.UrlDecode(key, Encoding.UTF8));

        if (!result.Succeeded)
        {
            return ServiceResult<EmailConfirmation>.From(ServiceResult.FailText(result.Errors.FirstOrDefault()?.Description));
        }

        user.IsApproved = true;
        user.EmailConfirmed = true;

        await this.Users.UpdateUserAsync(user);

        await this.GetRepository<User>().ApproveAsync(userEmail.UserID);

        await this.GetRepository<CheckEmail>().DeleteByIdAsync(userEmail.ID);

        this.Get<IRaiseEvent>().Raise(new NewUserRegisteredEvent(user, userEmail.UserID));
        this.Get<IRaiseEvent>().Raise(new UserApprovedEvent(userEmail.UserID));

        await this.Users.SignInAsync(user);

        return ServiceResult.Ok(new EmailConfirmation(false));
    }

    /// <inheritdoc />
    public async Task<bool> ResendVerificationAsync(string email)
    {
        if (email.IsNotSet())
        {
            return false;
        }

        var checkMail = await this.GetRepository<CheckEmail>().GetSingleAsync(mail => mail.Email == email);
        var user = checkMail is null ? null : await this.Users.GetUserByEmailAsync(checkMail.Email);

        if (user is null)
        {
            return false;
        }

        // a new link (only a hash of the key is stored), the old link is no longer valid
        await this.GetRepository<CheckEmail>().DeleteAsync(c => c.UserID == checkMail.UserID);

        await this.Get<ISendNotification>().SendVerificationEmailAsync(user, checkMail.Email, checkMail.UserID);

        return true;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<SignInOutcome>> SignInAsync(
        IForumActor actor,
        string userName,
        string password,
        bool rememberMe)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var user = await this.Users.ValidateUserAsync(userName.Trim());

        if (user is null)
        {
            return SignInFailed("LOGIN", "PASSWORD_ERROR");
        }

        if (!user.IsApproved)
        {
            // the state of the account is only shown with the right password
            if (user.PasswordHash.IsNotSet() || this.Users.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, password) ==
                PasswordVerificationResult.Failed)
            {
                return SignInFailed("LOGIN", "PASSWORD_ERROR");
            }

            var forumUser = await this.Users.GetUserFromProviderUserKeyAsync(user.Id);

            // Ignore Deleted User
            return ServiceResult.Ok(
                new SignInOutcome(
                    forumUser is null || forumUser.UserFlags.IsDeleted ? SignInState.Deleted : SignInState.NotApproved,
                    user));
        }

        // Locked out after too many failed attempts, don't even check the password
        if (user.LockoutEndDateUtc > DateTime.UtcNow)
        {
            return SignInFailed("LOGIN", "ERROR_LOCKEDOUT");
        }

        // Valid user, verify password
        var result = this.Users.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

        switch (result)
        {
            case PasswordVerificationResult.Success:
                return ServiceResult.Ok(await this.CompleteSignInAsync(user, rememberMe));

            case PasswordVerificationResult.SuccessRehashNeeded:
                user.PasswordHash = this.Users.PasswordHasher.HashPassword(user, password);

                return ServiceResult.Ok(await this.CompleteSignInAsync(user, rememberMe));

            default:
            {
                // Lockout for 15 minutes if more than 10 failed attempts
                if (await this.CountFailedAttemptAsync(user))
                {
                    return SignInFailed("LOGIN", "ERROR_LOCKEDOUT");
                }

                this.Get<ILogger<AccountService>>().Log(
                    null,
                    $"Login Failure: {userName.Trim()}",
                    $"Login Failure for User: {userName.Trim()} with the IP Address: {actor.IpAddress}",
                    EventLogTypes.LoginFailure);

                return SignInFailed("LOGIN", "PASSWORD_ERROR");
            }
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult> VerifyTwoFactorAsync(string userId, string code, bool rememberMe)
    {
        if (this.HostManagesAccounts)
        {
            return ServiceResult.AccessDenied();
        }

        // the current lockout state of the user
        var user = userId.IsNotSet() ? null : await this.Users.GetUserAsync(userId);

        if (user is null)
        {
            return ServiceResult.NotFound();
        }

        // Locked out after too many failed attempts (password or code), don't even check the code
        if (user.LockoutEndDateUtc > DateTime.UtcNow)
        {
            return Danger("LOGIN", "ERROR_LOCKEDOUT");
        }

        if (!this.Get<ITwoFactorAuthService>().ValidatePin(user.MobilePIN, code?.Trim() ?? string.Empty))
        {
            // wrong codes count like wrong passwords, otherwise the code could be guessed
            return await this.CountFailedAttemptAsync(user)
                       ? Danger("LOGIN", "ERROR_LOCKEDOUT")
                       : ServiceResult.Fail("EDIT_SETTINGS", "WRONG_CODE");
        }

        await this.Users.SignInAsync(user, rememberMe);

        this.Get<IRaiseEvent>().Raise(new UserSignedInEvent(user.UserName));

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task SignOutAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        await this.Get<SignInManager<AspNetUsers>>().SignOutAsync();

        await this.Users.SignOutAsync();

        this.Get<IRaiseEvent>().Raise(new UserLogoutEvent(actor.UserId));
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SendPasswordResetAsync(IForumActor actor, string userNameOrEmail)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (this.HostManagesAccounts)
        {
            return ServiceResult.AccessDenied();
        }

        var userName = userNameOrEmail?.Trim();

        AspNetUsers user = null;

        if (userName.IsSet())
        {
            user = userName.Contains('@')
                       ? await this.Users.GetUserByEmailAsync(userName)
                       : await this.Users.GetUserByNameAsync(userName);
        }

        // over the limit nothing is sent (otherwise the inbox of the user could be flooded)
        if (user is null
            || !SendLimitHelper.TryCount(this.Get<IMemoryCache>(), $"AccountEmail_{user.Id}", MaxEmailsPerWindow, EmailWindow))
        {
            return ServiceResult.Ok();
        }

        if (user.IsApproved)
        {
            var code = HttpUtility.UrlEncode(await this.Users.GeneratePasswordResetTokenAsync(user), Encoding.UTF8);

            await this.Get<ISendNotification>().SendPasswordResetAsync(user, code);
        }
        else
        {
            await this.SendNewVerificationEmailAsync(actor, user);
        }

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<SignInOutcome>> ResetPasswordAsync(string email, string token, string newPassword)
    {
        if (this.HostManagesAccounts)
        {
            return ServiceResult<SignInOutcome>.From(ServiceResult.AccessDenied());
        }

        var user = await this.Users.GetUserByEmailAsync(email);

        if (user is null)
        {
            return SignInFailed("ACCOUNT_RESEST_PASSWORD", "USERNAME_FAILURE");
        }

        var result = await this.Users.ResetPasswordAsync(user, token, newPassword);

        if (!result.Succeeded)
        {
            return ServiceResult<SignInOutcome>.From(ServiceResult.FailText(result.Errors.FirstOrDefault()?.Description));
        }

        // Get User again to get updated Password Hash
        user = await this.Users.GetUserAsync(user.Id);

        // a disabled account is not logged in
        if (!user.IsApproved)
        {
            return ServiceResult.Ok(new SignInOutcome(SignInState.NotSignedIn, user));
        }

        // with two factor authentication the code is needed too (the e-mail alone must not be enough)
        if (user.TwoFactorEnabled)
        {
            return ServiceResult.Ok(new SignInOutcome(SignInState.TwoFactorRequired, user));
        }

        await this.Users.SignInAsync(user);

        this.Get<IRaiseEvent>().Raise(new UserSignedInEvent(user.UserName));

        return ServiceResult.Ok(new SignInOutcome(SignInState.SignedIn, user));
    }

    /// <inheritdoc />
    public async Task<ServiceResult> ChangePasswordAsync(IForumActor actor, string currentPassword, string newPassword)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (this.HostManagesAccounts || actor.IsGuest)
        {
            return ServiceResult.AccessDenied();
        }

        var user = await this.Users.GetMembershipUserByIdAsync(actor.UserId);

        if (user is null)
        {
            return ServiceResult.NotFound();
        }

        var result = await this.Users.ChangePasswordAsync(user, currentPassword, newPassword);

        if (!result.Succeeded)
        {
            return ServiceResult.FailText(result.Errors.FirstOrDefault()!.Description);
        }

        // the security stamp changed, the other logins end: this login gets the new stamp
        await this.Get<SignInManager<AspNetUsers>>().RefreshSignInAsync(user);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAccountAsync(IForumActor actor, string currentPassword, DeleteAccountMode mode)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (this.HostManagesAccounts || actor.IsGuest || actor.IsHostAdmin)
        {
            return ServiceResult.AccessDenied();
        }

        var membershipUser = await this.Users.GetMembershipUserByIdAsync(actor.UserId);

        if (membershipUser is null)
        {
            return ServiceResult.NotFound();
        }

        // the password is needed, a session alone can not remove the account
        if (!this.IsCurrentPassword(membershipUser, currentPassword))
        {
            return ServiceResult.Fail("EDIT_PROFILE", "WRONG_PASSWORD");
        }

        switch (mode)
        {
            case DeleteAccountMode.Suspend:
                await this.SuspendOwnAccountAsync(actor);
                break;
            case DeleteAccountMode.Delete:
                await this.DeleteOwnAccountAsync(actor, membershipUser);
                break;
        }

        await this.SignOutAsync(actor);

        return ServiceResult.Ok();
    }

    private static ServiceResult<SignInOutcome> SignInFailed(string page, string tag)
    {
        return ServiceResult<SignInOutcome>.From(Danger(page, tag));
    }

    /// <summary>
    /// Counts a wrong password or code: locked out for 15 minutes after 10 failed attempts.
    /// </summary>
    /// <returns><c>true</c> when the user is locked out now.</returns>
    private async Task<bool> CountFailedAttemptAsync(AspNetUsers user)
    {
        user.AccessFailedCount++;

        if (user.AccessFailedCount >= MaxFailedAttempts)
        {
            user.LockoutEndDateUtc = DateTime.UtcNow.AddMinutes(15);

            this.Get<ILogger<AccountService>>().Info(
                $"User: {user.UserName} has reached the Limit of 10 failed login attempts and is locked out until {user.LockoutEndDateUtc}");

            await this.Users.UpdateUserAsync(user);

            return true;
        }

        await this.Users.UpdateUserAsync(user);

        return false;
    }

    /// <summary>
    /// Signs in, or waits for the two factor code.
    /// </summary>
    private async Task<SignInOutcome> CompleteSignInAsync(AspNetUsers user, bool rememberMe)
    {
        if (user.TwoFactorEnabled)
        {
            return new SignInOutcome(SignInState.TwoFactorRequired, user);
        }

        await this.Users.SignInAsync(user, rememberMe);

        this.Get<IRaiseEvent>().Raise(new UserSignedInEvent(user.UserName));

        return new SignInOutcome(SignInState.SignedIn, user);
    }

    private async Task<ServiceResult<EmailConfirmation>> ConfirmEmailChangeAsync(
        IForumActor actor,
        CheckEmail checkEmail,
        string key)
    {
        var forumUser = await this.GetRepository<User>().GetByIdAsync(checkEmail.UserID);

        var user = forumUser is null ? null : await this.Users.GetUserAsync(forumUser.ProviderUserKey);

        if (user is null)
        {
            return ServiceResult<EmailConfirmation>.From(ServiceResult.Fail("APPROVE", "email_verify_failed"));
        }

        // the token is only valid for this user and this address
        var result = await this.Get<AspNetUsersManager>().ChangeEmailAsync(
                         user,
                         checkEmail.Email,
                         HttpUtility.UrlDecode(key, Encoding.UTF8));

        if (!result.Succeeded)
        {
            return ServiceResult<EmailConfirmation>.From(ServiceResult.FailText(result.Errors.FirstOrDefault()?.Description));
        }

        user.LoweredEmail = checkEmail.Email.ToLower();

        await this.Users.UpdateUserAsync(user);

        await this.GetRepository<User>().UpdateOnlyAsync(() => new User { Email = checkEmail.Email }, u => u.ID == forumUser.ID);

        await this.GetRepository<CheckEmail>().DeleteByIdAsync(checkEmail.ID);

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(forumUser.ID));

        if (actor.UserId == forumUser.ID)
        {
            // the security stamp changed, the other logins end: this login gets the new stamp
            await this.Get<SignInManager<AspNetUsers>>().RefreshSignInAsync(user);
        }

        return ServiceResult.Ok(new EmailConfirmation(true));
    }

    private async Task SendNewVerificationEmailAsync(IForumActor actor, AspNetUsers user)
    {
        var forumUser = await this.GetRepository<User>().GetUserByProviderKeyAsync(actor.BoardId, user.Id);

        if (forumUser is null || !await this.GetRepository<CheckEmail>().ExistsAsync(c => c.UserID == forumUser.ID))
        {
            return;
        }

        // the new code replaces the old one
        await this.GetRepository<CheckEmail>().DeleteAsync(c => c.UserID == forumUser.ID);

        await this.Get<ISendNotification>().SendVerificationEmailAsync(user, user.Email, forumUser.ID);
    }

    private bool IsCurrentPassword(AspNetUsers user, string currentPassword)
    {
        if (user.PasswordHash.IsNotSet())
        {
            return true;
        }

        return currentPassword.IsSet() && this.Users.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword) !=
               PasswordVerificationResult.Failed;
    }

    private async Task SuspendOwnAccountAsync(IForumActor actor)
    {
        // Suspend User for 30 Days
        // time until when user is suspended (UTC, it is compared with the UTC time)
        var suspend = DateTime.UtcNow.AddDays(30);

        await this.GetRepository<User>().SuspendAsync(actor.UserId, suspend, "User Suspended his own account", actor.UserId);

        var user = await this.GetRepository<User>().GetByIdAsync(actor.UserId);

        if (user is null)
        {
            return;
        }

        if (this.BoardSettings.LogUserSuspendedUnsuspended)
        {
            // the source of the entry is the page the code came from
            this.Get<ILogger<AccountService>>().Log(
                actor.UserId,
                "YAF.Pages.Profile.DeleteAccountModel",
                $"User {user.DisplayOrUserName()} Suspended his own account until: {suspend} (UTC)",
                EventLogTypes.UserSuspended);
        }

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(actor.UserId));
    }

    private async Task DeleteOwnAccountAsync(IForumActor actor, AspNetUsers membershipUser)
    {
        // (Soft) Delete User: Update IsApproved
        membershipUser.IsApproved = false;

        await this.Users.UpdateUserAsync(membershipUser);

        var userFlags = actor.User.UserFlags;

        userFlags.IsDeleted = true;
        userFlags.IsApproved = false;

        await this.GetRepository<User>().UpdateOnlyAsync(() => new User { Flags = userFlags.BitValue }, u => u.ID == actor.UserId);

        // delete posts...
        var messages = this.GetRepository<Message>().GetAllUserMessages(actor.UserId);

        foreach (var x in messages)
        {
            // only the own posts, not the replies of other users
            await this.GetRepository<Message>().DeleteAsync(x.Topic.ForumID, x.TopicID, x, true, string.Empty, false, true);
        }

        this.Get<ILogger<AccountService>>().UserDeleted(
            actor.UserId,
            $"User {actor.User.DisplayOrUserName()} Deleted his own account");

        this.Get<IRaiseEvent>().Raise(new UserDeletedEvent(actor.UserId));
    }
}
