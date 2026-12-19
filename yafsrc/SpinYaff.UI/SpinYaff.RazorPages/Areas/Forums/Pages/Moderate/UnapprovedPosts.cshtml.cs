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

namespace SpinYaff.Pages.Moderate;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// Moderating Page for Unapproved Posts.
/// </summary>
public class UnapprovedPostsModel : ModerateForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnapprovedPostsModel"/> class.
    /// </summary>
    public UnapprovedPostsModel()
        : base("MODERATE_FORUM", ForumPages.Moderate_UnapprovedPosts)
    {
    }

    /// <summary>
    /// Gets or sets the messages.
    /// </summary>
    public List<Tuple<Topic, Message, User>> Messages { get; set; }

    /// <summary>
    /// Gets or sets the number of moderator notes about the authors (only authors with notes).
    /// </summary>
    public Dictionary<int, int> NoteCounts { get; set; } = [];

    /// <summary>
    /// Only moderators of the forum and admins, and the forum must exist (the page failed without a forum).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        base.OnPageHandlerExecuting(context);

        if (context.Result is null && this.PageBoardContext.PageForum is null)
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        // moderation index
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("MODERATE_DEFAULT", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Moderate_Moderate));

        // current page (the page links are created before the checks of the page, the forum can be missing)
        if (this.PageBoardContext.PageForum is not null)
        {
            this.PageBoardContext.PageLinks.AddLink(this.PageBoardContext.PageForum.Name);
        }
    }

    /// <summary>
    /// The on get.
    /// </summary>
    /// <param name="f">
    /// The forum Id.
    /// </param>
    public Task<IActionResult> OnGetAsync(int f)
    {
        // bind data
        return this.BindDataAsync(f);
    }

    /// <summary>
    /// Delete message
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    public async Task<IActionResult> OnPostDeleteAsync(int messageId, int topicId)
    {
        var result = await this.Get<IModerationService>().RejectMessageAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageForumID,
                         messageId);

        if (!result.Succeeded)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // tell user message was deleted
        this.PageBoardContext.SessionNotify(this.GetText("DELETED"), MessageTypes.info);

        // redirect: the notice shows at once and a reload does not send the form again
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
    }

    /// <summary>
    /// approve post
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    public async Task<IActionResult> OnPostApproveAsync(int messageId)
    {
        // counted, the mentioned, quoted and watching users are notified
        var result = await this.Get<IModerationService>().ApproveMessageAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageForumID,
                         messageId);

        if (!result.Succeeded)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // approved once (by another moderator, the button sent twice): nothing is done again
        if (!result.Value)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
        }

        // tell user message was approved
        this.PageBoardContext.SessionNotify(this.GetText("APPROVED"), MessageTypes.success);

        // redirect: the notice shows at once and a reload does not send the form again
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
    }

    /// <summary>
    /// Format message.
    /// </summary>
    /// <param name="item">
    /// The item.
    /// </param>
    /// <returns>
    /// Formatted string with escaped HTML markup and formatted.
    /// </returns>
    /// <summary>
    /// Gets a value indicating whether the IP addresses of the posts are shown (admins, moderators if allowed).
    /// </summary>
    public bool ShowIPs => this.PageBoardContext.IsAdmin || this.PageBoardContext.BoardSettings.AllowModeratorsViewIPs;

    /// <summary>
    /// Approves the selected posts.
    /// </summary>
    /// <param name="selected">The selected posts.</param>
    /// <returns>The queue.</returns>
    public async Task<IActionResult> OnPostApproveSelectedAsync(int[] selected)
    {
        var result = await this.Get<IModerationService>().ApproveMessagesAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageForumID,
                         selected);

        this.PageBoardContext.SessionNotify(
            result.Succeeded ? this.GetTextFormatted("APPROVED_COUNT", result.Value) : this.GetText("NOTHING_SELECTED"),
            result.Succeeded ? MessageTypes.success : MessageTypes.warning);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
    }

    /// <summary>
    /// Deletes the selected posts.
    /// </summary>
    /// <param name="selected">The selected posts.</param>
    /// <returns>The queue.</returns>
    public async Task<IActionResult> OnPostDeleteSelectedAsync(int[] selected)
    {
        var result = await this.Get<IModerationService>().RejectMessagesAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageForumID,
                         selected);

        this.PageBoardContext.SessionNotify(
            result.Succeeded ? this.GetTextFormatted("DELETED_COUNT", result.Value) : this.GetText("NOTHING_SELECTED"),
            result.Succeeded ? MessageTypes.info : MessageTypes.warning);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
    }

    public async Task<string> FormatMessageAsync(Tuple<Topic, Message, User> item)
    {
        if (item.Item2.MessageFlags.NotFormatted)
        {
            // just encode it for HTML output
            return this.HtmlEncode(item.Item2.MessageText);
        }

        // fully format message
        return await this.Get<IFormatMessage>().FormatMessageWithAllBBCodesAsync(
            item.Item2.MessageText,
            item.Item2.ID,
            item.Item2.UserID,
            item.Item2.IsModeratorChanged.Value,
            messageFlags: item.Item2.MessageFlags);
    }

    /// <summary>
    /// Bind data for this control.
    /// </summary>
    /// <param name="f">
    /// The forum Id.
    /// </param>
    private async Task<IActionResult> BindDataAsync(int f)
    {
        // get reported posts for this forum
        var messages = await this.Get<IModerationService>().GetUnapprovedAsync(this.Get<ICurrentForumUser>(), f);

        if (messages.NullOrEmpty())
        {
            // nope -- redirect back to the moderate main...
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_Moderate);
        }

        this.Messages = messages;

        this.NoteCounts = await this.Get<IUserNoteService>().GetNoteCountsAsync(
            this.Get<ICurrentForumUser>(),
            messages.Select(m => m.Item2.UserID));

        return this.Page();
    }
}