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

namespace SpinYaff.ViewComponents;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The discussion of a topic: the posts of a page, the quick reply and (optional) the pager.
/// The topic page renders it; a custom page can embed the discussion of any topic with it.
/// </summary>
public class TopicDiscussionViewComponent : ViewComponent
{
    private readonly BoardContext boardContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="TopicDiscussionViewComponent"/> class.
    /// </summary>
    /// <param name="boardContext">The board context.</param>
    public TopicDiscussionViewComponent(BoardContext boardContext)
    {
        this.boardContext = boardContext;
    }

    /// <summary>
    /// Creates the quick reply box of a topic: the watch option is checked for a watched topic and with
    /// "topics I post to" (the option decides, an unchecked option removes the watch of the topic).
    /// </summary>
    /// <param name="boardContext">The board context.</param>
    /// <param name="topicId">The topic id.</param>
    /// <returns>The quick reply box.</returns>
    public static async Task<QuickReplyModal> CreateQuickReplyAsync(BoardContext boardContext, int topicId)
    {
        // the draft the user saved for this topic (also on the reply page)
        var draft = boardContext.Get<IDraftService>().GetReplyDraft(boardContext.Get<ICurrentForumUser>(), topicId);

        return new QuickReplyModal
               {
                   TopicWatch = !boardContext.IsGuest
                                && (boardContext.PageUser.AutoWatchTopics
                                    || await boardContext.Get<ITopicService>().IsWatchingAsync(
                                        boardContext.Get<ICurrentForumUser>(),
                                        topicId)),
                   QuickReplyEditor = draft?.MessageText,
                   DraftRestored = draft?.Updated
               };
    }

    /// <summary>
    /// Renders the discussion of a topic.
    /// </summary>
    /// <param name="topicId">The topic id.</param>
    /// <param name="pageIndex">The page (zero based).</param>
    /// <param name="showQuickReply">Show the quick reply box (when the user can reply).</param>
    /// <param name="returnUrl">The local url shown after a quick reply (null: the new post).</param>
    /// <param name="messages">The posts the page loaded already (null: the posts are loaded here).</param>
    /// <param name="showPager">Show the pager below the posts.</param>
    /// <returns>The discussion, nothing when the user cannot read the topic.</returns>
    public async Task<IViewComponentResult> InvokeAsync(
        int topicId,
        int pageIndex,
        bool showQuickReply,
        string returnUrl,
        List<PagedMessage> messages,
        bool showPager)
    {
        var context = this.boardContext;
        var actor = context.Get<ICurrentForumUser>();
        var isPageTopic = topicId == context.PageTopicID;

        var topic = isPageTopic ? context.PageTopic : await context.Get<ITopicQueryService>().GetTopicAsync(actor, topicId);

        if (topic is null)
        {
            return this.Content(string.Empty);
        }

        var pageSize = context.BoardSettings.PostsPerPage;

        messages ??= await context.Get<ITopicQueryService>().GetPostsAsync(
                         actor,
                         topicId,
                         pageIndex,
                         pageSize,
                         countView: !context.IsCrawler);

        var model = new TopicDiscussionModel
                    {
                        TopicId = topicId,
                        ForumId = topic.ForumID,
                        TopicName = topic.TopicName,
                        PageIndex = pageIndex,
                        PageSize = pageSize,
                        Messages = messages,
                        ShowPager = showPager
                    };

        // only a local url, the reply action checks it again
        var localReturnUrl = returnUrl.IsSet() && this.Url.IsLocalUrl(returnUrl) ? returnUrl : null;

        if (!isPageTopic)
        {
            // the posts use this topic and the rights in its forum, not the topic and forum of the page
            model.Discussion = new TopicDiscussionContext
                               {
                                   Topic = topic,
                                   ForumId = topic.ForumID,
                                   PageIndex = pageIndex,
                                   Rights = await context.Get<IForumAccessService>().GetRightsAsync(actor, topic.ForumID),
                                   ReturnUrl = localReturnUrl
                               };
        }

        if (showQuickReply && await this.CanQuickReplyAsync(actor, topic, isPageTopic))
        {
            model.QuickReply = await CreateQuickReplyAsync(context, topicId);

            if (!isPageTopic)
            {
                model.QuickReply.TopicId = topicId;
                model.QuickReply.ForumId = topic.ForumID;
            }

            model.QuickReply.ReturnUrl = localReturnUrl;
        }

        return this.View(model);
    }

    /// <summary>
    /// Can the user reply with the quick reply box: the board shows it, the user can reply and the topic and
    /// forum are not locked (moderators can reply to locked topics).
    /// </summary>
    private async Task<bool> CanQuickReplyAsync(ICurrentForumUser actor, Topic topic, bool isPageTopic)
    {
        var context = this.boardContext;

        if (!context.BoardSettings.ShowQuickAnswer)
        {
            return false;
        }

        var access = context.Get<IForumAccessService>();

        if (!await access.HasRightAsync(actor, topic.ForumID, ForumRight.Reply))
        {
            return false;
        }

        var forumLocked = isPageTopic
                              ? context.PageForum.ForumFlags.IsLocked
                              : context.Get<IForumQueryService>().GetForum(topic.ForumID)?.ForumFlags.IsLocked ?? true;

        return !topic.TopicFlags.IsLocked && !forumLocked
               || await access.HasRightAsync(actor, topic.ForumID, ForumRight.Moderate);
    }
}
