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

namespace SpinYaff.Pages;

using Microsoft.AspNetCore.Mvc.Filters;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// The page that merges a topic into another topic (moderators).
/// </summary>
public class MergeTopicModel : ForumPageRegistered
{
    /// <summary>
    /// The author of the first post.
    /// </summary>
    private User starter;

    /// <summary>
    /// Initializes a new instance of the <see cref="MergeTopicModel"/> class.
    /// </summary>
    public MergeTopicModel()
        : base("MERGETOPIC", ForumPages.MergeTopic)
    {
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public MergeTopicInputModel Input { get; set; } = new();

    /// <summary>
    /// Gets the member that started the topic.
    /// </summary>
    public User Starter =>
        this.starter ??= this.Get<IMemberQueryService>().GetUser(this.PageBoardContext.PageTopic.UserID);

    /// <inheritdoc />
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageTopic is null || this.PageBoardContext.PageTopic.TopicMovedID.HasValue
                                                    || !this.PageBoardContext.ForumModeratorAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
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
    /// The topic of this forum is preselected, a link is left when the board shows moved topics.
    /// </summary>
    public void OnGet()
    {
        this.Input = new MergeTopicInputModel
                     {
                         ForumListSelected = this.PageBoardContext.PageForumID,
                         LeavePointer = this.PageBoardContext.BoardSettings.ShowMoved
                     };
    }

    /// <summary>
    /// Merges the topic into the selected topic (not deleted, not a link, in a forum the user moderates).
    /// </summary>
    /// <returns>The other topic.</returns>
    public async Task<IActionResult> OnPostMergeAsync()
    {
        var result = await this.Get<ITopicMergeService>().MergeAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageTopicID,
                         this.Input.TopicListSelected,
                         this.Input.LeavePointer,
                         this.Input.LinkDays);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        this.PageBoardContext.SessionNotify(this.GetText("MERGED"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new { t = result.Value.ID, name = result.Value.TopicName });
    }
}
