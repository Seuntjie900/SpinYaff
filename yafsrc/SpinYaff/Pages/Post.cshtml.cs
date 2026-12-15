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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using System.Threading.Tasks;

namespace SpinYaff.Pages;

using System.Collections.Generic;
using System.Linq;
using System.Web;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Exceptions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The Posts list page
/// </summary>
public class PostModel : ForumPage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "PostsModel" /> class.
    /// </summary>
    public PostModel()
        : base("POSTS", ForumPages.Posts)
    {
    }

    /// <summary>
    /// Gets or sets the topic subject.
    /// </summary>
    /// <value>The topic subject.</value>
    [TempData]
    public string TopicSubject { get; set; }

    /// <summary>
    /// Gets or sets the announcements.
    /// </summary>
    [BindProperty]
    public List<PagedTopic> Announcements { get; set; }

    /// <summary>
    /// Gets or sets the topics.
    /// </summary>
    [BindProperty]
    public List<PagedMessage> Messages { get; set; }

    /// <summary>
    /// The create page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        if (this.PageBoardContext.PageTopic is null)
        {
            return;
        }

        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);

        this.PageBoardContext.PageLinks.AddLink(
            this.Get<IBadWordReplace>().Replace(HttpUtility.HtmlDecode(this.PageBoardContext.PageTopic.TopicName)),
            string.Empty);
    }

    /// <summary>
    /// The post handlers (watch, lock, delete, ...) need the topic and read access to the forum,
    /// the get handler checks it on its own (guests are sent to the login).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (!Microsoft.AspNetCore.Http.HttpMethods.IsPost(this.Request.Method))
        {
            return;
        }

        if (this.PageBoardContext.PageTopic is null)
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            return;
        }

        if (!this.PageBoardContext.ForumReadAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(string name, int m, int? p = null)
    {
        // in case topic is deleted or not existent
        if (this.PageBoardContext.PageTopic is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.Get<ISessionService>().SetPageData(new List<PagedMessage>());

        // the notifications of the topic are seen (members with the activity stream)
        this.Get<ITopicQueryService>().MarkTopicNotificationsSeen(this.Get<ICurrentForumUser>(), this.PageBoardContext.PageTopicID);

        if (this.PageBoardContext.IsGuest && !this.PageBoardContext.ForumReadAccess)
        {
            // attempt to get permission by redirecting to login...
            var result = this.Get<IPermissions>().HandleRequest(ViewPermissions.RegisteredUsers);

            if (result != null)
            {
                return result;
            }
        }
        else if (!this.PageBoardContext.ForumReadAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var slugRedirect = this.RedirectToCurrentSlug(this.Get<IBadWordReplace>().Replace(this.PageBoardContext.PageTopic.TopicName));

        if (slugRedirect is not null)
        {
            return slugRedirect;
        }

        // Clear Multi-quotes if topic is different
        if (this.Get<ISessionService>().MultiQuoteIds != null && !this.Get<ISessionService>().MultiQuoteIds
                .Exists(x => x.TopicID.Equals(this.PageBoardContext.PageTopicID)))
        {
            this.Get<ISessionService>().MultiQuoteIds = null;
        }

        var topicSubject = this.Get<IBadWordReplace>().ReplaceHtml(this.HtmlEncode(this.PageBoardContext.PageTopic.TopicName));

        this.TopicSubject = this.PageBoardContext.PageTopic.Description.IsSet()
                                ? $"{topicSubject} - <em>{this.Get<IBadWordReplace>().ReplaceHtml(this.HtmlEncode(this.PageBoardContext.PageTopic.Description))}</em>"
                                : topicSubject;

        return await this.BindDataAsync(m, p);
    }

    /// <summary>
    /// Creates the quick reply dialog: the watch option is checked for a watched topic and with "topics I post to"
    /// (the option of the dialog decides, an unchecked option removed the watch of the topic).
    /// </summary>
    /// <returns>Returns the quick reply dialog.</returns>
    public async Task<QuickReplyModal> CreateQuickReplyAsync()
    {
        // the draft the user saved for this topic (also on the reply page)
        var draft = this.Get<IDraftService>().GetReplyDraft(this.Get<ICurrentForumUser>(), this.PageBoardContext.PageTopicID);

        return new QuickReplyModal
        {
            TopicWatch = !this.PageBoardContext.IsGuest
                         && (this.PageBoardContext.PageUser.AutoWatchTopics
                             || await this.Get<ITopicService>().IsWatchingAsync(
                                 this.Get<ICurrentForumUser>(),
                                 this.PageBoardContext.PageTopicID)),
            QuickReplyEditor = draft?.MessageText,
            DraftRestored = draft?.Updated
        };
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task<IActionResult> BindDataAsync(int m, int? p = null)
    {
        var showDeleted = this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess ||
                          this.PageBoardContext.BoardSettings.ShowDeletedMessagesToAll;

        var (findMessageId, messagePosition) = await this.GetFindMessageIdAsync(p, m);

        // the first message is on the first page, whatever page the url contains
        if (findMessageId > 0 && messagePosition == 0)
        {
            this.PageBoardContext.PageData.Item4.PageIndex = 0;
        }

        // Mark topic read
        this.Get<IReadTrackCurrentUser>().SetTopicRead(this.PageBoardContext.PageTopicID);
        this.Size = this.PageBoardContext.BoardSettings.PostsPerPage;

        var postList = await this.Get<ITopicQueryService>().GetPostsAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageTopicID,
            this.PageBoardContext.PageIndex,
            this.Size,
            messagePosition,
            !this.PageBoardContext.IsCrawler,
            showDeleted);

        if (postList.Count == 0)
        {
            // the posts of the topic wait for a moderator: not an error (the starter gets the message of a post to a
            // moderated forum)
            if (await this.Get<ITopicQueryService>().IsAwaitingApprovalAsync(
                    this.Get<ICurrentForumUser>(),
                    this.PageBoardContext.PageTopicID))
            {
                return this.Get<ILinkBuilder>().RedirectInfoPage(
                    !this.PageBoardContext.IsGuest && this.PageBoardContext.PageTopic?.UserID == this.PageBoardContext.PageUserID
                        ? InfoMessage.Moderated
                        : InfoMessage.AwaitingApproval);
            }

            var topicException = new NoPostsFoundForTopicException(
                this.PageBoardContext.PageTopicID,
                this.PageBoardContext.PageUserID,
                !this.PageBoardContext.IsCrawler,
                showDeleted,
                DateTimeHelper.SqlDbMinTime(),
                DateTime.UtcNow,
                this.PageBoardContext.PageIndex,
                this.Size,
                messagePosition);

            this.Get<ILogger<PostsModel>>().Error(topicException, "No posts were found for topic");

            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var firstPost = postList.FirstOrDefault();

        if (findMessageId > 0)
        {
            // the page of the message is shown at the same url, the pager and the post numbers use the shown page
            this.PageBoardContext.PageData.Item4.PageIndex = firstPost!.PageIndex;

            // move to this message on load...
            if (!this.PageBoardContext.IsCrawler && this.PageBoardContext.BoardSettings.ScrollToPost)
            {
                this.PageBoardContext.RegisterJsBlock(
                    JavaScriptBlocks.LoadGotoAnchor($"post{findMessageId}"));
            }
        }
        else
        {
            // move to this message on load...
            if (!this.PageBoardContext.IsCrawler && this.PageBoardContext.BoardSettings.ScrollToPost)
            {
                this.PageBoardContext.RegisterJsBlock(JavaScriptBlocks.LoadGotoAnchor($"post{firstPost!.MessageID}"));
            }
        }

        this.Messages = postList;

        this.Get<ISessionService>().SetPageData(this.Messages);

        return this.Page();
    }

    /// <summary>
    /// Gets the message ID
    /// </summary>
    /// <param name="showDeleted">
    /// The show Deleted.
    /// </param>
    /// <param name="messagePosition">
    /// The message Position.
    /// </param>
    /// <param name="p">
    /// The page index
    /// </param>
    /// <param name="m">
    /// The Message Id
    /// </param>
    /// <returns>
    /// The get find message id.
    /// </returns>
    private async Task<(int FindMessageId, int MessagePosition)> GetFindMessageIdAsync(int? p = null, int? m = null)
    {
        var findMessageId = 0;
        var messagePosition = -1;

        var topicQuery = this.Get<ITopicQueryService>();
        var actor = this.Get<ICurrentForumUser>();

        try
        {
            if (p.HasValue && !m.HasValue)
            {
                return (findMessageId, messagePosition);
            }

            if (m.HasValue)
            {
                var unreadFirst = await topicQuery.FindMessageAsync(
                    actor,
                    this.PageBoardContext.PageTopicID,
                    m.Value,
                    DateTimeHelper.SqlDbMinTime());

                findMessageId = unreadFirst.MessageID;
                messagePosition = unreadFirst.MessagePosition;
            }
            else
            {
                if (!this.PageBoardContext.IsCrawler)
                {
                    // find first unread message
                    var lastRead = this.Get<IReadTrackCurrentUser>().GetForumTopicRead(
                        this.PageBoardContext.PageForumID,
                        this.PageBoardContext.PageTopicID,
                        null,
                        null);

                    var unreadFirst = await topicQuery.FindMessageAsync(
                        actor,
                        this.PageBoardContext.PageTopicID,
                        null,
                        lastRead);

                    findMessageId = unreadFirst.MessageID;
                    messagePosition = unreadFirst.MessagePosition;

                    topicQuery.MarkMessageNotificationSeen(actor, findMessageId);
                }
            }
        }
        catch (Exception x)
        {
            this.Get<ILogger<PostsModel>>().Log(this.PageBoardContext.PageUserID, this, x);
        }

        return (findMessageId, messagePosition);
    }

    /// <summary>
    /// The handle watch topic.
    /// </summary>
    /// <returns>
    /// Returns The handle watch topic.
    /// </returns>
    public Task<bool> HandleWatchTopicAsync()
    {
        // check if this topic is being watched by this user
        return this.Get<ITopicService>().IsWatchingAsync(this.Get<ICurrentForumUser>(), this.PageBoardContext.PageTopicID);
    }
}