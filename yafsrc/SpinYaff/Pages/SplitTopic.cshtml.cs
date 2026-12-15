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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SpinYaff.Pages;

using Microsoft.AspNetCore.Mvc.Filters;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The page that splits posts of a topic into a new or another topic (moderators).
/// </summary>
public class SplitTopicModel : ForumPageRegistered
{
    /// <summary>
    /// The length of the excerpt of a post.
    /// </summary>
    private const int ExcerptLength = 200;

    /// <summary>
    /// Initializes a new instance of the <see cref="SplitTopicModel"/> class.
    /// </summary>
    public SplitTopicModel()
        : base("SPLITTOPIC", ForumPages.SplitTopic)
    {
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public SplitTopicInputModel Input { get; set; } = new();

    /// <summary>
    /// Gets or sets the posts of the topic.
    /// </summary>
    public List<SplitPost> Posts { get; set; } = [];

    /// <inheritdoc />
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageTopic is null || this.PageBoardContext.PageTopic.TopicMovedID.HasValue
                                                    || !this.PageBoardContext.ForumModeratorAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Loads the posts of the topic (for the page, also when it is shown again with a notice).
    /// </summary>
    /// <returns>A task.</returns>
    private async Task LoadPostsAsync()
    {
        var posts = await this.Get<ITopicMergeService>().GetTopicPostsAsync(
                        this.Get<ICurrentForumUser>(),
                        this.PageBoardContext.PageTopicID);

        this.Posts =
        [
            .. posts.Select(
                p => new SplitPost
                     {
                         Message = p.Message,
                         Author = p.Author,
                         Excerpt = ExcerptHelper.GetExcerpt(p.Message.MessageText, ExcerptLength)
                     })
        ];
    }

    /// <inheritdoc />
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        this.PageBoardContext.PageLinks.AddLink(this.GetText("TITLE"));
    }

    /// <summary>
    /// Opened from a post ("split from here"): that post and the posts after it are selected.
    /// </summary>
    /// <param name="m">The post to split from.</param>
    public async Task OnGetAsync(int? m = null)
    {
        await this.LoadPostsAsync();

        this.Input = new SplitTopicInputModel { ForumListSelected = this.PageBoardContext.PageForumID };

        if (m is not null && this.Posts.Find(p => p.Message.ID == m) is { Message.Position: > 0 } from)
        {
            this.Input.MessageIds =
                [.. this.Posts.Where(p => p.Message.Position >= from.Message.Position).Select(p => p.Message.ID)];
        }
    }

    /// <summary>
    /// Moves the selected posts into a new topic.
    /// </summary>
    /// <returns>The new topic.</returns>
    public async Task<IActionResult> OnPostNewAsync()
    {
        await this.LoadPostsAsync();

        var result = await this.Get<ITopicMergeService>().SplitToNewTopicAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageTopicID,
                         this.Input.MessageIds,
                         this.Input.ForumListSelected,
                         this.Input.TopicSubject);

        return this.SplitResult(result);
    }

    /// <summary>
    /// Moves the selected posts into another topic.
    /// </summary>
    /// <returns>The other topic.</returns>
    public async Task<IActionResult> OnPostExistingAsync()
    {
        await this.LoadPostsAsync();

        var result = await this.Get<ITopicMergeService>().SplitAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageTopicID,
                         this.Input.MessageIds,
                         this.Input.TopicListSelected);

        return this.SplitResult(result);
    }

    /// <summary>
    /// The topic the posts were moved to, or the reason they weren't.
    /// </summary>
    /// <param name="result">The result of the split.</param>
    /// <returns>The page.</returns>
    private IActionResult SplitResult(ServiceResult<(Topic Topic, int Moved)> result)
    {
        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        this.PageBoardContext.SessionNotify(this.GetTextFormatted("SPLIT_DONE", result.Value.Moved), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new { t = result.Value.Topic.ID, name = result.Value.Topic.TopicName });
    }

    /// <summary>
    /// A post of the topic.
    /// </summary>
    public class SplitPost
    {
        /// <summary>
        /// Gets or sets the post.
        /// </summary>
        public Message Message { get; set; }

        /// <summary>
        /// Gets or sets the author.
        /// </summary>
        public User Author { get; set; }

        /// <summary>
        /// Gets or sets the excerpt of the text.
        /// </summary>
        public string Excerpt { get; set; }
    }
}
