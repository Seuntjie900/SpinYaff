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

namespace SpinYaff.Core.Security.Authorization;

using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;

/// <summary>
/// Adds the claims of the forum to a signed-in user: the user (<see cref="ForumClaimTypes.UserId"/>), the board
/// (<see cref="ForumClaimTypes.BoardId"/>) and the groups of the forum as roles. It also works when the host
/// manages the accounts (the user is found by name through the user manager). The claims are read once per request.
/// A host that has its own claims transformation keeps it.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class ForumClaimsTransformation(IServiceLocator serviceLocator) : IClaimsTransformation, IHaveServiceLocator
{
    /// <summary>
    /// The key of the claims of the request.
    /// </summary>
    private const string ItemKey = "yaf:claims";

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal?.Identity is not { IsAuthenticated: true, Name: { } name }
            || principal.HasClaim(c => c.Type == ForumClaimTypes.UserId))
        {
            return principal;
        }

        var items = this.Get<IHttpContextAccessor>().HttpContext?.Items;
        var key = $"{ItemKey}:{name}";

        ClaimsIdentity identity;

        if (items is not null && items.TryGetValue(key, out var cached))
        {
            identity = cached as ClaimsIdentity;
        }
        else
        {
            identity = await this.CreateIdentityAsync(name);

            if (items is not null)
            {
                items[key] = identity;
            }
        }

        if (identity is null)
        {
            return principal;
        }

        var transformed = principal.Clone();

        transformed.AddIdentity(identity.Clone());

        return transformed;
    }

    /// <summary>
    /// The identity with the claims of the forum of a user.
    /// </summary>
    /// <param name="name">The name of the user.</param>
    /// <returns>The identity, null if the user is no user of the forum (or the forum is not installed).</returns>
    protected virtual async Task<ClaimsIdentity> CreateIdentityAsync(string name)
    {
        try
        {
            var usersHelper = this.Get<IAspNetUsersHelper>();

            var aspNetUser = await usersHelper.GetUserByNameAsync(name);

            if (aspNetUser is null)
            {
                return null;
            }

            var user = await usersHelper.GetUserFromProviderUserKeyAsync(aspNetUser.Id);

            if (user is null)
            {
                return null;
            }

            var claims = new List<Claim>
                             {
                                 new(ForumClaimTypes.UserId, user.ID.ToString(CultureInfo.InvariantCulture)),
                                 new(ForumClaimTypes.BoardId, user.BoardID.ToString(CultureInfo.InvariantCulture))
                             };

            claims.AddRange(this.GetRepository<UserGroup>().List(user.ID).Select(g => new Claim(ClaimTypes.Role, g.Name)));

            return new ClaimsIdentity(claims, ForumClaimTypes.AuthenticationType, ClaimTypes.Name, ClaimTypes.Role);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // the database is not installed or not reachable: the user keeps the claims of the sign-in
            this.Get<ILogger<ForumClaimsTransformation>>().LogDebug(ex, "The claims of the forum were not added");

            return null;
        }
    }
}
