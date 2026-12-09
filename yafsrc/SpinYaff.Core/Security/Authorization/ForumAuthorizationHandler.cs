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
/// Handles the requirements of the forum (<see cref="IForumRequirement"/>) of a policy, with the user of the forum
/// of the principal (<see cref="IForumAuthorization.GetActor"/>) and the resource.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class ForumAuthorizationHandler(IServiceLocator serviceLocator) : IAuthorizationHandler, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public async Task HandleAsync(AuthorizationHandlerContext context)
    {
        System.ArgumentNullException.ThrowIfNull(context);

        var requirements = context.PendingRequirements.OfType<IForumRequirement>().ToList();

        if (requirements.Count == 0)
        {
            return;
        }

        var actor = this.Get<IForumAuthorization>().GetActor(context.User);

        // one context for all requirements: the groups of the user are read once
        var requirementContext = new ForumRequirementContext(actor, context.Resource, this.ServiceLocator);

        foreach (var requirement in requirements)
        {
            if (await requirement.IsMetAsync(requirementContext))
            {
                context.Succeed(requirement);
            }
        }
    }
}
