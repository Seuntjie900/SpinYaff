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

/// <summary>
/// The user is the owner (author) of the resource, an <see cref="IHaveOwner"/>. A guest owns nothing.
/// </summary>
public sealed class OwnerRequirement : IForumRequirement
{
    /// <summary>
    /// Checks if the user owns the resource.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>True if the user owns the resource.</returns>
    public static bool IsOwner(ForumRequirementContext context)
    {
        return context.Actor is { IsGuest: false } actor && context.Resource is IHaveOwner owned
                                                       && owned.OwnerUserId == actor.UserId;
    }

    /// <inheritdoc />
    public Task<bool> IsMetAsync(ForumRequirementContext context)
    {
        return Task.FromResult(IsOwner(context));
    }
}
