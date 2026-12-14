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
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// My Bookmarks: the bookmarked posts of the member with a note (upstream YAF.NET 25432c704c).
/// </summary>
public class MyBookmarksModel : ForumPageRegistered
{
    /// <summary>
    /// The number of bookmarks of a page.
    /// </summary>
    public const int PageSize = 20;

    /// <summary>
    /// The length of the excerpt of a post.
    /// </summary>
    private const int ExcerptLength = 250;

    /// <summary>
    /// Initializes a new instance of the <see cref="MyBookmarksModel"/> class.
    /// </summary>
    public MyBookmarksModel()
        : base("BOOKMARKS", ForumPages.MyBookmarks)
    {
    }

    /// <summary>
    /// Gets or sets the bookmarks of the page.
    /// </summary>
    public List<BookmarkItem> Bookmarks { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of all bookmarks.
    /// </summary>
    public int Count { get; set; }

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
    /// Shows the bookmarks.
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync()
    {
        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Removes a bookmark of the member.
    /// </summary>
    /// <param name="id">The bookmark.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await this.Get<IBookmarkService>().DeleteOwnAsync(this.Get<ICurrentForumUser>(), id);

        this.PageBoardContext.Notify(this.GetText("REMOVED"), MessageTypes.success);

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Saves the note of a bookmark of the member.
    /// </summary>
    /// <param name="id">The bookmark.</param>
    /// <param name="note">The note.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostNoteAsync(int id, string note)
    {
        await this.Get<IBookmarkService>().SetNoteAsync(this.Get<ICurrentForumUser>(), id, note);

        this.PageBoardContext.Notify(this.GetText("NOTE_SAVED"), MessageTypes.success);

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Loads the bookmarks of the page.
    /// </summary>
    private async Task BindDataAsync()
    {
        var linkBuilder = this.Get<ILinkBuilder>();

        var visible = await this.Get<IBookmarkService>().GetOwnBookmarksAsync(this.Get<ICurrentForumUser>());

        this.Count = visible.Count;

        var pageIndex = this.PageBoardContext.PageIndex;

        if (pageIndex * PageSize >= this.Count)
        {
            pageIndex = 0;
        }

        this.Bookmarks =
        [
            .. visible.Skip(pageIndex * PageSize).Take(PageSize).Select(
                row => new BookmarkItem
                       {
                           Bookmark = row.Bookmark,
                           Message = row.Message,
                           Topic = row.Topic,
                           ForumName = row.Forum.Name,
                           Author = row.Author,
                           MessageLink = linkBuilder.GetMessageLink(row.Topic, row.Message.ID),
                           TopicLink = linkBuilder.GetTopicLink(row.Topic),
                           Excerpt = this.GetExcerpt(row.Message.MessageText)
                       })
        ];
    }

    /// <summary>
    /// The beginning of the text of a post without bb code, html, hidden content and bad words.
    /// </summary>
    /// <param name="message">The text.</param>
    /// <returns>The excerpt.</returns>
    private string GetExcerpt(string message)
    {
        if (message.IsNotSet())
        {
            return string.Empty;
        }

        // hidden content and bad words are not shown in the list
        message = this.Get<IFormatMessage>().RemoveHiddenBBCodeContent(this.Get<IBadWordReplace>().Replace(message));

        var text = BBCodeHelper.StripBBCode(HtmlTagHelper.StripHtml(message)).RemoveMultipleWhitespace().Trim();

        return text.Length > ExcerptLength ? $"{text[..ExcerptLength].TrimEnd()}…" : text;
    }

    /// <summary>
    /// A bookmark of the list.
    /// </summary>
    public class BookmarkItem
    {
        /// <summary>
        /// Gets or sets the bookmark.
        /// </summary>
        public Bookmark Bookmark { get; set; }

        /// <summary>
        /// Gets or sets the post.
        /// </summary>
        public Message Message { get; set; }

        /// <summary>
        /// Gets or sets the topic.
        /// </summary>
        public Topic Topic { get; set; }

        /// <summary>
        /// Gets or sets the name of the forum.
        /// </summary>
        public string ForumName { get; set; }

        /// <summary>
        /// Gets or sets the author of the post.
        /// </summary>
        public User Author { get; set; }

        /// <summary>
        /// Gets or sets the link to the post.
        /// </summary>
        public string MessageLink { get; set; }

        /// <summary>
        /// Gets or sets the link to the topic.
        /// </summary>
        public string TopicLink { get; set; }

        /// <summary>
        /// Gets or sets the beginning of the text.
        /// </summary>
        public string Excerpt { get; set; }
    }
}
