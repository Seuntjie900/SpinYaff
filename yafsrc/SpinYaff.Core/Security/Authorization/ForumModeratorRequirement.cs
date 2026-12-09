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
/// The user is a moderator: of the given forum, else of the forum of the resource (see
/// <see cref="ForumRequirementContext.GetForumIdAsync"/>), else of any forum. An admin is a moderator.
/// </summary>
/// <param name="forumId">The forum, null for the forum of the resource.</param>
public sealed class ForumModeratorRequirement(int? forumId = null) : IForumRequirement
{
    /// <summary>
    /// Gets the forum, null for the forum of the resource.
    /// </summary>
    public int? ForumId { get; } = forumId;

    /// <inheritdoc />
    public async Task<bool> IsMetAsync(ForumRequirementContext context)
    {
        var actor = context.Actor;

        if (actor is null || actor.IsGuest)
        {
            return false;
        }

        if (actor.IsAdmin)
        {
            return true;
        }

        var moderatedForumId = this.ForumId ?? await context.GetForumIdAsync();

        return moderatedForumId > 0
                   ? await context.Get<IForumAccessService>().HasRightAsync(actor, moderatedForumId, ForumRight.Moderate)
                   : actor.IsModeratorInAnyForum;
    }
}
