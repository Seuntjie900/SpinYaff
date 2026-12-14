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

namespace SpinYaff.Core.Controllers;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using SpinYaff.Core.BasePages;
using SpinYaff.Types.Attributes;

/// <summary>
/// The button of a read topic in the topic lists that marks it as unread (upstream YAF.NET 94c5534589).
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class ReadTrackingController : ForumBaseController
{
    /// <summary>
    /// Marks all posts of a topic as unread.
    /// </summary>
    /// <param name="t">The topic (the page data of the request carries the access of its forum).</param>
    /// <returns>Ok, or not found for a topic without read access.</returns>
    [ValidateAntiForgeryToken]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("MarkUnread/{t:int}")]
    public async Task<IActionResult> MarkUnread([FromRoute] int t)
    {
        var topic = this.PageBoardContext.PageTopic;

        if (this.PageBoardContext.IsGuest || topic is null || topic.ID != t || !this.PageBoardContext.ForumReadAccess)
        {
            // like the other requests of the forum: a topic without access is not found
            return this.NotFound();
        }

        return await this.Get<IReadTrackCurrentUser>().MarkTopicUnreadAsync(topic.ForumID, t, null)
                   ? this.Ok()
                   : this.NotFound();
    }
}
