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

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

namespace SpinYaff.Core.Controllers;

using System;
using System.Collections.Generic;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Model;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The Posts controller.
/// </summary>
[EnableRateLimiting("fixed")]
[Authorize]
[Route("[controller]")]
public class PostsController : ForumBaseController
{
    /// <summary>
    /// Remove or Mark Post as Answer
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("MarkAsAnswer/{m:int}")]
    public async Task<IActionResult> MarkAsAnswer(int m)
    {
        try
        {
            var messages = this.Get<ISessionService>().GetPageData<List<PagedMessage>>();

            var source = messages.Find(message => message.MessageID == m);

            if (source == null)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
            }

            // only the owner of the topic marks a post of another user (not a deleted post)
            if (this.PageBoardContext.MembershipUser != null)
            {
                await this.Get<ITopicService>().ToggleAnswerAsync(this.Get<ICurrentForumUser>(), source);
            }

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post,
                new { m, name = source.Topic });
        }
        catch (Exception)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
        }
    }

    /// <summary>
    /// Marks a topic as unread: all posts ("Mark topic as unread" in the tools of the topic), or a post and the posts
    /// after it ("Mark as unread from here" in the menu of the post); the member gets back to the topics of the forum
    /// (upstream YAF.NET 94c5534589).
    /// </summary>
    /// <param name="t">The topic (the page data of the request carries the access of its forum).</param>
    /// <param name="m">The first unread post, or none for all posts.</param>
    /// <returns>The topics of the forum.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("MarkUnread/{t:int}")]
    public async Task<IActionResult> MarkUnread(int t, int? m = null)
    {
        var topic = this.PageBoardContext.PageTopic;

        if (this.PageBoardContext.IsGuest || topic is null || topic.ID != t || !this.PageBoardContext.ForumReadAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (!await this.Get<IReadTrackCurrentUser>().MarkTopicUnreadAsync(topic.ForumID, t, m))
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new { t, name = topic.TopicName });
        }

        this.PageBoardContext.SessionNotify(this.GetText("POSTS", "MARKED_UNREAD"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Topics,
            new { f = topic.ForumID, name = this.PageBoardContext.PageForum.Name });
    }

    /// <summary>
    /// Makes a post a wiki post, or a normal post again (the author or a moderator).
    /// </summary>
    /// <param name="m">The post.</param>
    /// <returns>The post.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("ToggleWiki/{m:int}")]
    public async Task<IActionResult> ToggleWiki(int m)
    {
        var result = await this.Get<IPostingService>().ToggleWikiAsync(this.Get<ICurrentForumUser>(), m);

        if (!result.Succeeded)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
        }

        this.PageBoardContext.SessionNotify(
            this.GetText("POSTS", result.Value ? "WIKI_MADE" : "WIKI_REMOVED"),
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Post,
            new { m, name = this.PageBoardContext.PageTopic?.TopicName ?? "Topic" });
    }
}