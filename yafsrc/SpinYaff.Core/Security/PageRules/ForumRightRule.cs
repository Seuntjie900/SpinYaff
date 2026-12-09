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
/// The user needs a right in the forum of the page (<see cref="PageSecurity.RequiredForumRight"/>; the forum of the
/// forum, topic or message in the route or query). A page without a forum is denied.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class ForumRightRule(IServiceLocator serviceLocator) : PageSecurityRule(serviceLocator)
{
    /// <inheritdoc />
    public override int Order => 850;

    /// <inheritdoc />
    public override async Task<IActionResult> EvaluateAsync(PageSecurityContext context)
    {
        if (context.Security.RequiredForumRight is not { } right)
        {
            return null;
        }

        var forumId = context.Board.PageForumID;

        var hasRight = forumId > 0
                       && await this.Get<IForumAccessService>().HasRightAsync(this.Get<ICurrentForumUser>(), forumId, right);

        return hasRight ? null : this.Deny(context);
    }
}
