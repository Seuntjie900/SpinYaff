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

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Identity;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Accounts;

/// <summary>
/// Passkeys (upstream YAF.NET 28beace164 and f484eff4b2): the WebAuthn checks are the ones of ASP.NET Core Identity
/// (<see cref="SignInManager{TUser}"/>), the passkeys are kept by the <see cref="UserStore"/>.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class PasskeyService : IPasskeyService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PasskeyService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public PasskeyService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public bool IsAvailable
    {
        get
        {
            var config = this.Get<BoardConfiguration>();

            return config.AllowLoginAndLogoff && !config.HostManagesAccounts
                                             && this.Get<UserManager<AspNetUsers>>().SupportsUserPasskey;
        }
    }

    /// <summary>
    /// Gets the users of the identity.
    /// </summary>
    private IAspNetUsersHelper Users => this.Get<IAspNetUsersHelper>();

    /// <inheritdoc />
    public async Task<string> MakeSignInOptionsAsync()
    {
        return this.IsAvailable ? await this.Get<SignInManager<AspNetUsers>>().MakePasskeyRequestOptionsAsync(null) : null;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<SignInOutcome>> SignInAsync(IForumActor actor, string credentialJson, bool rememberMe)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!this.IsAvailable || credentialJson.IsNotSet())
        {
            return Failed("LOGIN", "PASSKEY_FAILED");
        }

        PasskeyAssertionResult<AspNetUsers> result = null;
        string failure;

        try
        {
            result = await this.Get<SignInManager<AspNetUsers>>().PerformPasskeyAssertionAsync(credentialJson);
            failure = result.Failure?.Message;
        }
        catch (InvalidOperationException x)
        {
            // the state of the sign-in (a cookie of the options) is missing or expired, it failed with an error
            failure = x.Message;
        }

        if (result is not { Succeeded: true })
        {
            this.Get<ILogger<PasskeyService>>().Log(
                null,
                "Login Failure: passkey",
                $"Login Failure with a passkey ({failure}) from the IP Address: {actor.IpAddress}",
                EventLogTypes.LoginFailure);

            return Failed("LOGIN", "PASSKEY_FAILED");
        }

        var user = result.User;
        var forumUser = await this.Users.GetUserFromProviderUserKeyAsync(user.Id);

        if (forumUser is null || forumUser.UserFlags.IsDeleted)
        {
            return Failed("LOGIN", "PASSKEY_FAILED");
        }

        if (!user.IsApproved)
        {
            return ServiceResult.Ok(new SignInOutcome(SignInState.NotApproved, user));
        }

        if (user.LockoutEndDateUtc > DateTime.UtcNow)
        {
            return Failed("LOGIN", "ERROR_LOCKEDOUT");
        }

        // the new sign count of the passkey, and when it was used
        await this.Get<UserManager<AspNetUsers>>().AddOrUpdatePasskeyAsync(user, result.Passkey);

        var hash = UserStore.HashCredentialId(result.Passkey.CredentialId);

        await this.GetRepository<AspNetUserPasskeys>().UpdateOnlyAsync(
            () => new AspNetUserPasskeys { LastUsed = DateTime.UtcNow },
            p => p.CredentialHash == hash);

        // a passkey with the PIN or the biometrics of the device is two factors itself, a security key without them
        // is one: then the two factor code is asked like after the password
        if (!result.Passkey.IsUserVerified && user.TwoFactorEnabled)
        {
            return ServiceResult.Ok(new SignInOutcome(SignInState.TwoFactorRequired, user));
        }

        await this.Users.SignInAsync(user, rememberMe);

        this.Get<IRaiseEvent>().Raise(new UserSignedInEvent(user.UserName));

        return ServiceResult.Ok(new SignInOutcome(SignInState.SignedIn, user));
    }

    /// <inheritdoc />
    public List<PasskeyInfo> GetOwnPasskeys(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // the identity id of the member is its provider user key
        if (!this.IsAvailable || actor.IsGuest || actor.User?.ProviderUserKey is not { } userId)
        {
            return [];
        }

        return
        [
            .. this.GetRepository<AspNetUserPasskeys>().Get(p => p.UserId == userId).OrderBy(p => p.Created)
                .Select(p => new PasskeyInfo(p.ID, p.Name, p.Created, p.LastUsed))
        ];
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> MakeCreationOptionsAsync(IForumActor actor)
    {
        var user = await this.GetIdentityUserAsync(actor);

        if (user is null)
        {
            return ServiceResult<string>.From(ServiceResult.NotFound());
        }

        var options = await this.Get<SignInManager<AspNetUsers>>().MakePasskeyCreationOptionsAsync(
                          new PasskeyUserEntity { Id = user.Id, Name = user.UserName, DisplayName = actor.DisplayName });

        return ServiceResult.Ok(options);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> AddAsync(IForumActor actor, string currentPassword, string credentialJson, string name)
    {
        var user = await this.GetIdentityUserAsync(actor);

        if (user is null)
        {
            return ServiceResult.NotFound();
        }

        // the password is needed, a session alone can not add a way to sign in
        if (user.PasswordHash.IsSet() && (currentPassword.IsNotSet() || this.Users.PasswordHasher.VerifyHashedPassword(
                                              user,
                                              user.PasswordHash,
                                              currentPassword) == PasswordVerificationResult.Failed))
        {
            return ServiceResult.Fail("EDIT_PROFILE", "WRONG_PASSWORD");
        }

        var userManager = this.Get<UserManager<AspNetUsers>>();

        if ((await userManager.GetPasskeysAsync(user)).Count >= IPasskeyService.MaxPasskeys)
        {
            return ServiceResult.Fail("EDIT_SETTINGS", "PASSKEY_LIMIT", IPasskeyService.MaxPasskeys);
        }

        PasskeyAttestationResult result = null;
        string failure = null;

        try
        {
            result = credentialJson.IsSet()
                         ? await this.Get<SignInManager<AspNetUsers>>().PerformPasskeyAttestationAsync(credentialJson)
                         : null;
            failure = result?.Failure?.Message;
        }
        catch (InvalidOperationException x)
        {
            // the state of the registration (a cookie of the options) is missing or expired, it failed with an error
            failure = x.Message;
        }

        if (result is not { Succeeded: true })
        {
            this.Get<ILogger<PasskeyService>>().Log(
                actor.UserId,
                "Passkey",
                $"A passkey was not added: {failure}",
                EventLogTypes.Warning);

            return Failed("EDIT_SETTINGS", "PASSKEY_FAILED");
        }

        var passkeyName = HtmlTagHelper.StripHtml(name ?? string.Empty).Trim();

        if (passkeyName.Length > 255)
        {
            passkeyName = passkeyName[..255];
        }

        result.Passkey.Name = passkeyName.IsSet() ? passkeyName : this.Get<ILocalization>().GetText("EDIT_SETTINGS", "PASSKEY");

        await userManager.AddOrUpdatePasskeyAsync(user, result.Passkey);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(IForumActor actor, int passkeyId)
    {
        var user = await this.GetIdentityUserAsync(actor);

        if (user is null)
        {
            return false;
        }

        var userId = user.Id;

        var passkey = (await this.GetRepository<AspNetUserPasskeys>().GetAsync(p => p.ID == passkeyId && p.UserId == userId))
            .FirstOrDefault();

        if (passkey is null)
        {
            return false;
        }

        await this.Get<UserManager<AspNetUsers>>().RemovePasskeyAsync(
            user,
            System.Buffers.Text.Base64Url.DecodeFromChars(passkey.CredentialId));

        return true;
    }

    /// <summary>
    /// The failure of a passkey (danger).
    /// </summary>
    /// <param name="page">The page of the text.</param>
    /// <param name="tag">The text.</param>
    /// <returns>The failure.</returns>
    private static ServiceResult<SignInOutcome> Failed(string page, string tag)
    {
        return ServiceResult<SignInOutcome>.From(ServiceResult.Fail(new ServiceError(page, tag, []), MessageTypes.danger));
    }

    /// <summary>
    /// The identity user of a member, when passkeys are available.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <returns>The user, or <c>null</c>.</returns>
    private async Task<AspNetUsers> GetIdentityUserAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!this.IsAvailable || actor.IsGuest || actor.User?.ProviderUserKey is not { } key)
        {
            return null;
        }

        return await this.Users.GetUserAsync(key);
    }
}
