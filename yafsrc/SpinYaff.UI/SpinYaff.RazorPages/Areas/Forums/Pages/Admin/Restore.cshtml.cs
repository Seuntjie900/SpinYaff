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

using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Objects.Model;

namespace SpinYaff.Pages.Admin;

using System.Collections.Generic;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Models;

/// <summary>
/// The Admin Restore Topics Page
/// </summary>
public class RestoreModel : AdminPage
{
    /// <summary>
    /// Gets or sets the filter.
    /// </summary>
    /// <value>The filter.</value>
    [BindProperty]
    public string Filter { get; set; }

    /// <summary>
    /// Gets or sets the shown tab (topics or posts), it stays open after a post.
    /// </summary>
    [BindProperty]
    public string Tab { get; set; }

    /// <summary>
    /// Gets a value indicating whether the tab of the deleted posts is shown.
    /// </summary>
    public bool ShowPosts => this.Tab == "posts";

    /// <summary>
    /// Gets or sets the deleted topics.
    /// </summary>
    /// <value>The deleted topics.</value>
    [BindProperty]
    public List<PagedTopic> DeletedTopics { get; set; }

    /// <summary>
    /// Gets or sets the deleted messages.
    /// </summary>
    /// <value>The deleted messages.</value>
    [BindProperty]
    public List<PagedMessage> DeletedMessages { get; set; }

    /// <summary>
    /// Gets or sets the size of the messages page.
    /// </summary>
    /// <value>The size of the messages page.</value>
    [BindProperty]
    public int MessagesPageSize { get; set; }

    /// <summary>
    /// Gets or sets the pageSize List.
    /// </summary>
    public SelectList MessagesPageSizeList { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RestoreModel"/> class.
    /// </summary>
    public RestoreModel()
        : base("ADMIN_RESTORE", ForumPages.Admin_Restore)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_RESTORE", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    public void OnGet(int p, int p2)
    {
        this.BindData(p, p2);
    }

    /// <summary>
    /// The page size on selected index changed.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    public void OnPost(int p, int p2)
    {
        this.BindData(p, p2);
    }

    /// <summary>
    /// The refresh click.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    public void OnPostRefresh(int p, int p2)
    {
        this.BindData(p, p2);
    }

    /// <summary>
    /// Restore topic.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    /// <param name="topicId">The topic identifier.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostRestoreTopicAsync(int p, int p2, int topicId, int forumId)
    {
        if (!await this.Get<IRecycleBinService>().RestoreTopicAsync(this.Get<ICurrentForumUser>(), topicId))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.BindData(p, p2);

        return this.PageBoardContext.Notify(this.GetText("MSG_RESTORED"), MessageTypes.success);
    }

    /// <summary>
    /// Delete topic.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    /// <param name="topicId">The topic identifier.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDeleteTopicAsync(int p, int p2, int topicId, int forumId)
    {
        if (!await this.Get<IRecycleBinService>().DeleteTopicAsync(this.Get<ICurrentForumUser>(), topicId))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.BindData(p, p2);

        return this.PageBoardContext.Notify(this.GetText("MSG_DELETED"), MessageTypes.success);
    }

    /// <summary>
    /// Delete all topics.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDeleteAllTopicsAsync(int p, int p2)
    {
        await this.Get<IRecycleBinService>().DeleteAllTopicsAsync(this.Get<ICurrentForumUser>(), this.Filter);

        this.BindData(0, p2);

        return this.PageBoardContext.Notify(this.GetText("MSG_DELETED"), MessageTypes.success);
    }

    /// <summary>
    /// Delete all topics with no posts.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDeleteZeroTopicsAsync(int p, int p2)
    {
        // only the topics of the board
        await this.Get<IRecycleBinService>().DeleteEmptyTopicsAsync(this.Get<ICurrentForumUser>());

        this.BindData(p, p2);

        return this.PageBoardContext.Notify(this.GetText("MSG_DELETED"), MessageTypes.success);
    }

    /// <summary>
    /// Restore post.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    /// <param name="topicId">The topic identifier.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostRestorePostAsync(int p, int p2, int topicId, int forumId, int messageId)
    {
        if (!await this.Get<IRecycleBinService>().RestorePostAsync(this.Get<ICurrentForumUser>(), messageId))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.BindData(p, p2);

        return this.PageBoardContext.Notify(this.GetText("MSG_RESTORED"), MessageTypes.success);
    }

    /// <summary>
    /// Delete post.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    /// <param name="topicId">The topic identifier.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDeletePostAsync(int p, int p2, int topicId, int forumId, int messageId)
    {
        if (!await this.Get<IRecycleBinService>().DeletePostAsync(this.Get<ICurrentForumUser>(), messageId))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.BindData(p, p2);

        return this.PageBoardContext.Notify(this.GetText("MSG_DELETED"), MessageTypes.success);
    }

    /// <summary>
    /// Delete all posts.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDeleteAllPostsAsync(int p, int p2)
    {
        await this.Get<IRecycleBinService>().DeleteAllPostsAsync(this.Get<ICurrentForumUser>());

        this.BindData(p, 0);

        return this.PageBoardContext.Notify(this.GetText("MSG_DELETED"), MessageTypes.success);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    /// <param name="p">The topics page index.</param>
    /// <param name="p2">The messages page index.</param>
    private void BindData(int p, int p2)
    {
        this.PageSizeList = new SelectList(
            StaticDataHelper.PageEntries(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        this.MessagesPageSizeList = new SelectList(
            StaticDataHelper.PageEntries(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        // the selected page size of the posts is kept (it was always reset to the page size of the user)
        if (this.MessagesPageSize is < 1 or > 100)
        {
            this.MessagesPageSize = this.PageBoardContext.PageUser.PageSize;
        }

        this.BindDeletedTopics(p);

        this.BindDeletedMessages(p2);
    }

    /// <summary>
    /// Binds the deleted topics.
    /// </summary>
    /// <param name="p">
    /// The page index.
    /// </param>
    private void BindDeletedTopics(int p)
    {
        var deletedTopics = this.Get<IRecycleBinService>().GetDeletedTopicsPaged(
            this.Get<ICurrentForumUser>(),
            this.Filter,
            p - 1,
            this.Size);

        this.DeletedTopics = deletedTopics;
    }

    /// <summary>
    /// Bind deleted Messages.
    /// </summary>
    /// <param name="p2">
    /// The page index.
    /// </param>
    private void BindDeletedMessages(int p2)
    {
        var deletedMessages = this.Get<IRecycleBinService>().GetDeletedMessagesPaged(
            this.Get<ICurrentForumUser>(),
            p2 - 1,
            this.MessagesPageSize);

        this.DeletedMessages = deletedMessages;
    }

    /// <summary>
    /// Gets the start of the text of a deleted post (without the codes and the html).
    /// </summary>
    /// <param name="message">The text of the post.</param>
    /// <returns>The start of the text.</returns>
    public static string GetExcerpt(string message)
    {
        var text = HtmlTagHelper.StripHtml(BBCodeHelper.StripBBCode(message ?? string.Empty)).Trim();

        return text.Length > 300 ? $"{text[..300]}…" : text;
    }
}
