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

namespace SpinYaff.Pages;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// My Drafts: the drafts of new topics and replies of the member (upstream YAF.NET 368e55a89b).
/// </summary>
public class MyDraftsModel : ForumPageRegistered
{
    /// <summary>
    /// The length of the excerpt of a draft.
    /// </summary>
    private const int ExcerptLength = 200;

    /// <summary>
    /// Initializes a new instance of the <see cref="MyDraftsModel"/> class.
    /// </summary>
    public MyDraftsModel()
        : base("DRAFTS", ForumPages.MyDrafts)
    {
    }

    /// <summary>
    /// Gets or sets the drafts.
    /// </summary>
    public List<DraftItem> Drafts { get; set; } = [];

    /// <summary>
    /// Gets or sets the own scheduled topics with their forums, the next first.
    /// </summary>
    public List<(ScheduledTopic Scheduled, Forum Forum)> Scheduled { get; set; } = [];

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));

        this.PageBoardContext.PageLinks.AddLink(this.GetText("TITLE"), string.Empty);
    }

    /// <summary>
    /// Shows the drafts.
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync()
    {
        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Deletes an own draft.
    /// </summary>
    /// <param name="id">The draft.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await this.Get<IDraftService>().DeleteOwnAsync(this.Get<ICurrentForumUser>(), id);

        this.PageBoardContext.Notify(this.GetText("DELETED"), MessageTypes.success);

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Publishes an own scheduled topic now.
    /// </summary>
    /// <param name="id">The scheduled topic.</param>
    /// <returns>The new topic.</returns>
    public async Task<IActionResult> OnPostPublishAsync(int id)
    {
        var result = await this.Get<IScheduledTopicService>().PublishNowAsync(this.Get<ICurrentForumUser>(), id);

        if (!result.Succeeded)
        {
            await this.BindDataAsync();

            return this.PageBoardContext.Notify(this.GetText("PUBLISH_FAILED"), MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new { t = result.Value.ID, name = result.Value.TopicName });
    }

    /// <summary>
    /// Makes an own scheduled topic the draft of a new topic again, and opens it.
    /// </summary>
    /// <param name="id">The scheduled topic.</param>
    /// <returns>The new topic page.</returns>
    public async Task<IActionResult> OnPostEditAsync(int id)
    {
        var result = await this.Get<IScheduledTopicService>().EditAsDraftAsync(this.Get<ICurrentForumUser>(), id);

        if (!result.Succeeded)
        {
            await this.BindDataAsync();

            return this.Page();
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.PostTopic, new { f = result.Value });
    }

    /// <summary>
    /// Deletes an own scheduled topic.
    /// </summary>
    /// <param name="id">The scheduled topic.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteScheduledAsync(int id)
    {
        await this.Get<IScheduledTopicService>().DeleteOwnAsync(this.Get<ICurrentForumUser>(), id);

        await this.BindDataAsync();

        return this.PageBoardContext.Notify(this.GetText("SCHEDULED_DELETED"), MessageTypes.success);
    }

    /// <summary>
    /// Loads the drafts with the links to continue them.
    /// </summary>
    private async Task BindDataAsync()
    {
        this.Scheduled = await this.Get<IScheduledTopicService>().GetOwnScheduledAsync(this.Get<ICurrentForumUser>());

        var linkBuilder = this.Get<ILinkBuilder>();

        this.Drafts = [];

        foreach (var (draft, forum, topic) in await this.Get<IDraftService>().GetOwnDraftsAsync(this.Get<ICurrentForumUser>()))
        {
            var item = new DraftItem { Draft = draft, Excerpt = GetExcerpt(draft.MessageText) };

            if (topic is not null)
            {
                item.IsReply = true;
                item.Title = topic.TopicName;
                item.ContextName = topic.TopicName;
                item.ContextLink = linkBuilder.GetTopicLink(topic);
                item.ContinueLink = linkBuilder.GetLink(ForumPages.PostMessage, new { t = topic.ID, f = topic.ForumID });
            }
            else
            {
                item.Title = draft.Subject;
                item.ContextName = forum.Name;
                item.ContextLink = linkBuilder.GetForumLink(forum);
                item.ContinueLink = linkBuilder.GetLink(ForumPages.PostTopic, new { f = forum.ID });
            }

            this.Drafts.Add(item);
        }
    }

    /// <summary>
    /// The beginning of the text of a draft without bb code and html.
    /// </summary>
    /// <param name="message">The text.</param>
    /// <returns>The excerpt.</returns>
    private static string GetExcerpt(string message)
    {
        if (message.IsNotSet())
        {
            return string.Empty;
        }

        var text = BBCodeHelper.StripBBCode(HtmlTagHelper.StripHtml(message)).RemoveMultipleWhitespace().Trim();

        return text.Length > ExcerptLength ? $"{text[..ExcerptLength].TrimEnd()}…" : text;
    }

    /// <summary>
    /// A draft of the list.
    /// </summary>
    public class DraftItem
    {
        /// <summary>
        /// Gets or sets the draft.
        /// </summary>
        public Draft Draft { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the draft is a reply.
        /// </summary>
        public bool IsReply { get; set; }

        /// <summary>
        /// Gets or sets the title (the subject, or the topic of a reply).
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Gets or sets the name of the forum or topic.
        /// </summary>
        public string ContextName { get; set; }

        /// <summary>
        /// Gets or sets the link to the forum or topic.
        /// </summary>
        public string ContextLink { get; set; }

        /// <summary>
        /// Gets or sets the link that opens the editor with the draft.
        /// </summary>
        public string ContinueLink { get; set; }

        /// <summary>
        /// Gets or sets the beginning of the text.
        /// </summary>
        public string Excerpt { get; set; }
    }
}
