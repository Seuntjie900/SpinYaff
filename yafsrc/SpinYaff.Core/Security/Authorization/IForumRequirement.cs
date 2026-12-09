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

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

/// <summary>
/// An authorization requirement that is checked with the user of the forum (<see cref="IForumActor"/>), handled by
/// <see cref="ForumAuthorizationHandler"/>. An extension writes its own requirements the same way.
/// </summary>
/// <example>
/// <code>
/// services.AddForumAuthorization(o => o.AddPolicy(
///     "Content.ViewDeclined",
///     p => p.AddRequirements(new OwnerOrRoleRequirement("Moderators", "Editors"))));
///
/// // the item is the resource
/// var result = await authorizationService.AuthorizeAsync(User, submission, "Content.ViewDeclined");
/// </code>
/// </example>
public interface IForumRequirement : IAuthorizationRequirement
{
    /// <summary>
    /// Checks the requirement.
    /// </summary>
    /// <param name="context">The user, the resource and the services.</param>
    /// <returns>True if the user meets the requirement.</returns>
    Task<bool> IsMetAsync(ForumRequirementContext context);
}
