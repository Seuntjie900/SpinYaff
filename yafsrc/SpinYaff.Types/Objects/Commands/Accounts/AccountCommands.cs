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

namespace SpinYaff.Types.Objects.Commands.Accounts;

using System.Collections.Generic;

using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;

/// <summary>
/// A new account (the register page or an admin).
/// </summary>
/// <param name="UserName">The user name (trimmed by the service).</param>
/// <param name="Email">The e-mail address (trimmed by the service).</param>
/// <param name="Password">The password (used as typed).</param>
/// <param name="DisplayName">The display name (optional).</param>
/// <param name="CustomProfile">The values of the custom profile fields (ID and Value), null for none.</param>
public record RegisterCommand(
    string UserName,
    string Email,
    string Password,
    string DisplayName = null,
    IReadOnlyList<ProfileDefinition> CustomProfile = null);

/// <summary>
/// The options of a registration.
/// </summary>
public class RegistrationOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether an admin creates the account (the checks of the admin page: no
    /// display name, custom profile or spam check, the e-mail is validated and must be unused; allowed when
    /// registrations are disabled, not when the host application manages the accounts).
    /// </summary>
    public bool CreatedByAdmin { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the account is approved at once (only with
    /// <see cref="CreatedByAdmin"/>: no verification mail).
    /// </summary>
    public bool Approve { get; set; }
}

/// <summary>
/// The state of a new account.
/// </summary>
public enum RegistrationState
{
    /// <summary>
    /// The verification mail was sent.
    /// </summary>
    VerificationSent,

    /// <summary>
    /// The account was created, but the verification mail could not be sent (see <see cref="RegistrationOutcome.MailError"/>).
    /// </summary>
    MailFailed,

    /// <summary>
    /// A possible spam bot: the account waits for the approval of an admin, no verification mail was sent.
    /// </summary>
    WaitsForApproval,

    /// <summary>
    /// Approved by the admin who created it.
    /// </summary>
    Approved
}

/// <summary>
/// The new account.
/// </summary>
/// <param name="UserId">The forum user id.</param>
/// <param name="User">The identity user.</param>
/// <param name="State">The state of the account.</param>
/// <param name="MailError">The error of the verification mail (<see cref="RegistrationState.MailFailed"/>).</param>
public record RegistrationOutcome(int UserId, AspNetUsers User, RegistrationState State, string MailError = null);

/// <summary>
/// The result of a sign in.
/// </summary>
public enum SignInState
{
    /// <summary>
    /// The user is signed in.
    /// </summary>
    SignedIn,

    /// <summary>
    /// The password was right, the two factor code is needed (<see cref="SignInOutcome.User"/> waits for it).
    /// </summary>
    TwoFactorRequired,

    /// <summary>
    /// The password was right, the account is not approved yet (the verification mail can be sent again).
    /// </summary>
    NotApproved,

    /// <summary>
    /// The password was right, the account is deleted (nothing is shown).
    /// </summary>
    Deleted,

    /// <summary>
    /// The account is not approved (disabled): not signed in.
    /// </summary>
    NotSignedIn
}

/// <summary>
/// The outcome of a sign in.
/// </summary>
/// <param name="State">The state.</param>
/// <param name="User">The identity user.</param>
public record SignInOutcome(SignInState State, AspNetUsers User);

/// <summary>
/// What a verification link confirmed.
/// </summary>
/// <param name="EmailChanged">The link confirmed the new address of an e-mail change (otherwise a new account was approved and signed in).</param>
public record EmailConfirmation(bool EmailChanged);

/// <summary>
/// How a user deletes the own account.
/// </summary>
public enum DeleteAccountMode
{
    /// <summary>
    /// Suspended for 30 days.
    /// </summary>
    Suspend,

    /// <summary>
    /// (Soft) deleted with the own posts.
    /// </summary>
    Delete
}

/// <summary>
/// The errors of the account service that the pages handle themselves.
/// </summary>
public static class AccountErrors
{
    /// <summary>
    /// The tag of <see cref="CreateFailed"/>.
    /// </summary>
    public const string CreateFailedTag = "ACCOUNT_CREATE_FAILED";

    /// <summary>
    /// Gets the error when the forum user of a new identity user could not be created (the pages show the failure
    /// info page).
    /// </summary>
    public static ServiceError CreateFailed => new("COMMON", CreateFailedTag, []);
}
