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
/// The user has the right in the forum of the resource: the id of a forum, a forum, a topic or a message (see
/// <see cref="ForumRequirementContext.GetForumIdAsync"/>). Without a forum the requirement is not met.
/// </summary>
/// <param name="right">The right.</param>
public sealed class ForumRightRequirement(ForumRight right) : IForumRequirement
{
    /// <summary>
    /// Gets the right.
    /// </summary>
    public ForumRight Right { get; } = right;

    /// <inheritdoc />
    public async Task<bool> IsMetAsync(ForumRequirementContext context)
    {
        if (context.Actor is null)
        {
            return false;
        }

        var forumId = await context.GetForumIdAsync();

        return forumId > 0 && await context.Get<IForumAccessService>().HasRightAsync(context.Actor, forumId, this.Right);
    }
}
