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
using SpinYaff.Types.Objects;

/// <summary>
/// The bookmark button of a post (upstream YAF.NET 25432c704c).
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class BookmarkController : ForumBaseController
{
    /// <summary>
    /// Bookmarks a post or removes the bookmark.
    /// </summary>
    /// <param name="messageId">The post.</param>
    /// <returns>The new state with the text of the button and the notification, or not found.</returns>
    [ValidateAntiForgeryToken]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BookmarkInfo))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("Toggle/{messageId:int}")]
    public async Task<ActionResult<BookmarkInfo>> Toggle([FromRoute] int messageId)
    {
        var bookmarked = await this.Get<IBookmarkService>().ToggleAsync(this.Get<ICurrentForumUser>(), messageId);

        if (!bookmarked.HasValue)
        {
            return this.NotFound();
        }

        var localization = this.Get<ILocalization>();

        return this.Ok(
            new BookmarkInfo
            {
                Bookmarked = bookmarked.Value,
                Text = localization.GetText("BOOKMARKS", bookmarked.Value ? "REMOVE" : "ADD"),
                Message = localization.GetText("BOOKMARKS", bookmarked.Value ? "ADDED" : "REMOVED")
            });
    }
}
