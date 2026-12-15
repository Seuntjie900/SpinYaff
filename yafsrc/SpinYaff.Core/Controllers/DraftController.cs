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

using System;
using System.Globalization;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using SpinYaff.Core.BasePages;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Objects;

/// <summary>
/// Saves and discards the draft of the editor of a new topic (<c>?f=</c>) or a reply (<c>?t=</c>) while the member
/// writes (upstream YAF.NET 368e55a89b).
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class DraftController : ForumBaseController
{
    /// <summary>
    /// Saves the draft of the page (only where the member may post: the forum or topic is not locked, the member has
    /// the post or reply access).
    /// </summary>
    /// <param name="draft">The text of the editor.</param>
    /// <returns>The text "draft saved at", or not found.</returns>
    [ValidateAntiForgeryToken]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("Save")]
    public async Task<ActionResult<string>> Save([FromBody] DraftData draft)
    {
        if (draft is null || !this.CanWrite(out var forumId, out var topicId))
        {
            return this.NotFound();
        }

        await this.Get<IDraftService>().SaveAsync(this.Get<ICurrentForumUser>(), forumId, topicId, draft);

        return this.Ok(
            string.Format(
                CultureInfo.CurrentCulture,
                this.Get<ILocalization>().GetText("POSTMESSAGE", "DRAFT_SAVED"),
                this.Get<IDateTimeService>().FormatTime(DateTime.UtcNow)));
    }

    /// <summary>
    /// Discards the draft of the page (also without the access to the forum, e.g. after the access was removed).
    /// </summary>
    /// <returns>The text "draft discarded", or not found.</returns>
    [ValidateAntiForgeryToken]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("Delete")]
    public async Task<ActionResult<string>> Delete()
    {
        if (this.PageBoardContext.IsGuest)
        {
            return this.NotFound();
        }

        var actor = this.Get<ICurrentForumUser>();

        if (this.PageBoardContext.PageTopicID > 0)
        {
            await this.Get<IDraftService>().DeleteReplyDraftAsync(actor, this.PageBoardContext.PageTopicID);
        }
        else if (this.PageBoardContext.PageForumID > 0)
        {
            await this.Get<IDraftService>().DeleteTopicDraftAsync(actor, this.PageBoardContext.PageForumID);
        }
        else
        {
            return this.NotFound();
        }

        return this.Ok(this.Get<ILocalization>().GetText("POSTMESSAGE", "DRAFT_DISCARDED"));
    }

    /// <summary>
    /// Whether the member may write in the forum or topic of the request.
    /// </summary>
    /// <param name="forumId">The forum of a new topic.</param>
    /// <param name="topicId">The topic of a reply.</param>
    /// <returns>True if the member may write.</returns>
    private bool CanWrite(out int? forumId, out int? topicId)
    {
        forumId = null;
        topicId = null;

        if (this.PageBoardContext.IsGuest)
        {
            return false;
        }

        var forum = this.PageBoardContext.PageForum;

        if (forum is null || forum.ID == 0)
        {
            return false;
        }

        var forumLocked = forum.ForumFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess;

        if (this.PageBoardContext.PageTopicID > 0)
        {
            var topic = this.PageBoardContext.PageTopic;

            if (topic is null || topic.ForumID != forum.ID || topic.TopicFlags.IsDeleted
                || !this.PageBoardContext.ForumReplyAccess || forumLocked
                || topic.TopicFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess)
            {
                return false;
            }

            topicId = topic.ID;
            return true;
        }

        if (!this.PageBoardContext.ForumPostAccess || forumLocked)
        {
            return false;
        }

        forumId = forum.ID;
        return true;
    }
}
