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

using System.Security.Claims;
using System.Threading.Tasks;

/// <summary>
/// Checks the requirements of the forum (<see cref="IForumRequirement"/>) for a user of the forum, without a policy.
/// </summary>
public interface IForumAuthorization
{
    /// <summary>
    /// The user of the forum of a principal: the user of the <see cref="ForumClaimTypes.UserId"/> claim; the user of
    /// the request (as the page load found it, a guest when not signed in) for the principal of the request without
    /// the claim; a guest for a principal that is not signed in. Null for an unknown principal.
    /// </summary>
    /// <param name="principal">The principal.</param>
    /// <returns>The user of the forum, or null.</returns>
    IForumActor GetActor(ClaimsPrincipal principal);

    /// <summary>
    /// Checks a requirement.
    /// </summary>
    /// <param name="actor">The user of the forum.</param>
    /// <param name="requirement">The requirement.</param>
    /// <param name="resource">The resource, may be null.</param>
    /// <returns>True if the user meets the requirement.</returns>
    Task<bool> IsMetAsync(IForumActor actor, IForumRequirement requirement, object resource = null);
}
