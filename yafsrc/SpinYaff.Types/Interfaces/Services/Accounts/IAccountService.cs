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

namespace SpinYaff.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Accounts;

/// <summary>
/// The accounts of the forum: registration, e-mail verification, sign in (with two factor authentication),
/// sign out, password reset and change, deleting the own account.
/// The operations of the forum's own account management are denied
/// (<see cref="ServiceFailure.AccessDenied"/>) when the host application manages the accounts, like the pages
/// (sign in, sign out and the self registration stay available, the host redirects them).
/// </summary>
public interface IAccountService
{
    /// <summary>
    /// Registers a new account: the checks of the register (or admin) page, the identity and forum user, the
    /// roles, the custom profile and the verification mail, or the approval of an admin for a possible spam bot.
    /// Denied when registrations are disabled (unless an admin creates the account).
    /// </summary>
    /// <param name="actor">Who registers (the guest, or the admin).</param>
    /// <param name="command">The account.</param>
    /// <param name="options">The options (null: a self registration).</param>
    /// <returns>The new account.</returns>
    Task<ServiceResult<RegistrationOutcome>> RegisterAsync(
        IForumActor actor,
        RegisterCommand command,
        RegistrationOptions options = null);

    /// <summary>
    /// Gets the custom profile fields shown on the register page.
    /// </summary>
    /// <param name="actor">Who registers (the board).</param>
    /// <returns>The fields (new instances, the page can set their values).</returns>
    Task<List<ProfileDefinition>> GetRegistrationProfileFieldsAsync(IForumActor actor);

    /// <summary>
    /// Confirms a verification link: approves and signs in a new account, or changes the address of an e-mail
    /// change (and refreshes the sign in of the actor when it is the user).
    /// </summary>
    /// <param name="actor">The current user.</param>
    /// <param name="key">The key of the link (url encoded, as in the link).</param>
    /// <returns>What was confirmed.</returns>
    Task<ServiceResult<EmailConfirmation>> ConfirmEmailAsync(IForumActor actor, string key);

    /// <summary>
    /// Sends the verification mail of an unapproved account again (a new key, the old link is no longer valid).
    /// </summary>
    /// <param name="email">The e-mail address of the account.</param>
    /// <returns><c>false</c> when no verification is pending for the address.</returns>
    Task<bool> ResendVerificationAsync(string email);

    /// <summary>
    /// Signs in with the user name (or e-mail) and password: the lockout after 10 failed attempts, the not
    /// approved state, the two factor authentication.
    /// </summary>
    /// <param name="actor">The current user (the ip address of the failed attempts).</param>
    /// <param name="userName">The user name or e-mail.</param>
    /// <param name="password">The password.</param>
    /// <param name="rememberMe">Keep the login (one month).</param>
    /// <returns>The outcome.</returns>
    Task<ServiceResult<SignInOutcome>> SignInAsync(IForumActor actor, string userName, string password, bool rememberMe);

    /// <summary>
    /// Signs in with the two factor code of a user whose password was right.
    /// </summary>
    /// <param name="userId">The identity user id that waits for the code.</param>
    /// <param name="code">The code.</param>
    /// <param name="rememberMe">Keep the login (one month).</param>
    /// <returns>The result: not found for an unknown user, the lockout error (danger) or the wrong code (warning).</returns>
    Task<ServiceResult> VerifyTwoFactorAsync(string userId, string code, bool rememberMe);

    /// <summary>
    /// Signs out.
    /// </summary>
    /// <param name="actor">The current user.</param>
    /// <returns>The task.</returns>
    Task SignOutAsync(IForumActor actor);

    /// <summary>
    /// Sends the password reset mail (or a new verification mail to an unapproved account), at most 3 mails an
    /// hour. Always succeeds: whether the account exists is not told.
    /// </summary>
    /// <param name="actor">The current user (the board).</param>
    /// <param name="userNameOrEmail">The user name or e-mail.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> SendPasswordResetAsync(IForumActor actor, string userNameOrEmail);

    /// <summary>
    /// Resets the password with the token of the mail and signs in (approved accounts without two factor
    /// authentication).
    /// </summary>
    /// <param name="email">The e-mail address.</param>
    /// <param name="token">The token (decoded).</param>
    /// <param name="newPassword">The new password.</param>
    /// <returns>The outcome.</returns>
    Task<ServiceResult<SignInOutcome>> ResetPasswordAsync(string email, string token, string newPassword);

    /// <summary>
    /// Changes the password of the actor (the other logins end, this one gets the new security stamp).
    /// </summary>
    /// <param name="actor">The current user.</param>
    /// <param name="currentPassword">The current password.</param>
    /// <param name="newPassword">The new password.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> ChangePasswordAsync(IForumActor actor, string currentPassword, string newPassword);

    /// <summary>
    /// Suspends (30 days) or deletes the own account and signs out. Denied for host admins.
    /// </summary>
    /// <param name="actor">The current user.</param>
    /// <param name="currentPassword">The current password (not needed for an account without password).</param>
    /// <param name="mode">Suspend or delete.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> DeleteAccountAsync(IForumActor actor, string currentPassword, DeleteAccountMode mode);
}
