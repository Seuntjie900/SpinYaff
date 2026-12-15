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

using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Accounts;

/// <summary>
/// Passkeys: members sign in without a password with the fingerprint, the face or the PIN of their device or with a
/// security key (WebAuthn through ASP.NET Core Identity); only when the forum manages the accounts itself.
/// </summary>
public interface IPasskeyService
{
    /// <summary>
    /// The most passkeys of a member.
    /// </summary>
    const int MaxPasskeys = 20;

    /// <summary>
    /// Gets a value indicating whether the forum offers passkeys: it signs in itself, does not leave the accounts
    /// to the host application, and the user store keeps passkeys.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Gets the options of the browser for a sign-in with a passkey (JSON; the browser asks for any passkey of the
    /// forum). The state of the sign-in is kept in a cookie of the request.
    /// </summary>
    /// <returns>The options, <c>null</c> when passkeys are not available.</returns>
    Task<string> MakeSignInOptionsAsync();

    /// <summary>
    /// Signs in with a passkey: the answer of the browser is checked, then the member is signed in like with the
    /// password. A passkey with the PIN or the biometrics of the device is two factors itself; a security key without
    /// them still asks for the two factor code.
    /// </summary>
    /// <param name="actor">The visitor.</param>
    /// <param name="credentialJson">The answer of the browser (JSON).</param>
    /// <param name="rememberMe">Keep the sign-in (one month).</param>
    /// <returns>The outcome like a sign-in with the password; fails (danger) for a wrong, unknown or expired passkey
    /// and a locked account.</returns>
    Task<ServiceResult<SignInOutcome>> SignInAsync(IForumActor actor, string credentialJson, bool rememberMe);

    /// <summary>
    /// Gets the own passkeys, the oldest first.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <returns>The passkeys; empty when passkeys are not available or for a guest.</returns>
    List<PasskeyInfo> GetOwnPasskeys(IForumActor actor);

    /// <summary>
    /// Gets the options of the browser to add a passkey of the member (JSON).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <returns>The options; not found when passkeys are not available or for a guest.</returns>
    Task<ServiceResult<string>> MakeCreationOptionsAsync(IForumActor actor);

    /// <summary>
    /// Adds a passkey: the current password is needed (a session alone can not add a way to sign in), at most
    /// <see cref="MaxPasskeys"/>; the name is cut to 255 characters.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="currentPassword">The current password (not needed for an account without a password).</param>
    /// <param name="credentialJson">The answer of the browser (JSON).</param>
    /// <param name="name">The name of the passkey, or empty for the default name.</param>
    /// <returns>The result: the wrong password and the limit warn, a failed passkey is danger.</returns>
    Task<ServiceResult> AddAsync(IForumActor actor, string currentPassword, string credentialJson, string name);

    /// <summary>
    /// Removes an own passkey.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="passkeyId">The passkey.</param>
    /// <returns><c>true</c> if it was removed.</returns>
    Task<bool> RemoveAsync(IForumActor actor, int passkeyId);
}
