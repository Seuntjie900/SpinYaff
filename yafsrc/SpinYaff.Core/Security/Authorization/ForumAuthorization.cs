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
using System.Security.Claims;
using System.Threading.Tasks;

using SpinYaff.Types.Attributes;

/// <summary>
/// Checks the requirements of the forum for a user of the forum.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ForumAuthorization(IServiceLocator serviceLocator) : IForumAuthorization, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public IForumActor GetActor(ClaimsPrincipal principal)
    {
        var current = this.Get<ICurrentForumUser>();

        var userClaim = principal?.FindFirst(ForumClaimTypes.UserId)?.Value;

        if (int.TryParse(userClaim, NumberStyles.Integer, CultureInfo.InvariantCulture, out var userId))
        {
            if (!current.IsGuest && current.UserId == userId)
            {
                return current;
            }

            int? boardId = int.TryParse(
                               principal.FindFirst(ForumClaimTypes.BoardId)?.Value,
                               NumberStyles.Integer,
                               CultureInfo.InvariantCulture,
                               out var board)
                               ? board
                               : null;

            return this.Get<IForumActorFactory>().ForUser(userId, boardId);
        }

        // the user of the request: as the page load found it
        if (principal is null || ReferenceEquals(principal, this.Get<IHttpContextAccessor>().HttpContext?.User))
        {
            return current;
        }

        if (principal.Identity?.IsAuthenticated == true)
        {
            // a signed-in user without the claims of the forum: only the user of the request is known
            return !current.IsGuest && string.Equals(principal.Identity.Name, current.User?.Name, StringComparison.Ordinal)
                       ? current
                       : null;
        }

        return current.IsGuest ? current : this.Get<IForumActorFactory>().ForUser(BoardContext.Current.GuestUserID);
    }

    /// <inheritdoc />
    public Task<bool> IsMetAsync(IForumActor actor, IForumRequirement requirement, object resource = null)
    {
        ArgumentNullException.ThrowIfNull(requirement);

        return requirement.IsMetAsync(new ForumRequirementContext(actor, resource, this.ServiceLocator));
    }
}
