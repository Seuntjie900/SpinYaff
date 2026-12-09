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

using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// The user is the owner of the resource (an <see cref="IHaveOwner"/>) or in one of the groups of the forum, e.g. a
/// declined submission is visible to its author and to the editors.
/// </summary>
/// <param name="groupNames">The names of the groups.</param>
public sealed class OwnerOrRoleRequirement(params string[] groupNames) : IForumRequirement
{
    /// <summary>
    /// Gets the names of the groups.
    /// </summary>
    public IReadOnlyList<string> GroupNames { get; } = groupNames ?? [];

    /// <inheritdoc />
    public Task<bool> IsMetAsync(ForumRequirementContext context)
    {
        return Task.FromResult(OwnerRequirement.IsOwner(context) || context.IsInAnyGroup(this.GroupNames));
    }
}
