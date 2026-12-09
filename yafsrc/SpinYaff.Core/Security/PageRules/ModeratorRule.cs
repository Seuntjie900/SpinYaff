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

namespace SpinYaff.Core.Security.PageRules;

using System.Threading.Tasks;

/// <summary>
/// The moderator pages (<see cref="PageAudience.Moderator"/>) are for the moderators of the forum of the page (on a
/// page without a forum: of any forum) and the admins.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class ModeratorRule(IServiceLocator serviceLocator) : PageSecurityRule(serviceLocator)
{
    /// <inheritdoc />
    public override int Order => 520;

    /// <inheritdoc />
    public override Task<IActionResult> EvaluateAsync(PageSecurityContext context)
    {
        if (context.Security.Audience != PageAudience.Moderator)
        {
            return Task.FromResult<IActionResult>(null);
        }

        var board = context.Board;

        var isModerator = board.PageForumID > 0 ? board.ForumModeratorAccess : board.IsModeratorInAnyForum;

        return Task.FromResult(isModerator || board.IsAdmin ? null : this.Get<ILinkBuilder>().AccessDenied());
    }
}
