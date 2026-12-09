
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
using SpinYaff.Core.Model;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// Move Message Page
/// </summary>
public class MoveMessageModel : ForumPageRegistered
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public MoveMessageInputModel Input { get; set; }

    /// <summary>
    /// The author of the message.
    /// </summary>
    private User messageAuthor;

    /// <summary>
    /// Gets the author of the message (shown above the message).
    /// </summary>
    public User MessageAuthor =>
        this.messageAuthor ??= this.PageBoardContext.PageMessage is null
                                   ? null
                                   : this.Get<IMemberQueryService>().GetUser(this.PageBoardContext.PageMessage.UserID);

    /// <summary>
    ///   Initializes a new instance of the <see cref = "MoveMessageModel" /> class.
    /// </summary>
    public MoveMessageModel()
        : base("MOVEMESSAGE", ForumPages.MoveMessage)
    {
    }

    /// <summary>
    /// Restrict this page (both the initial GET and all POST handlers) to forum moderators/admins.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageMessage is null || !this.PageBoardContext.ForumModeratorAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        this.PageBoardContext.PageLinks.AddLink(this.GetText("MOVE_MESSAGE"));
    }

    /// <summary>
    /// Handles the Click event of the CreateAndMove control.
    /// </summary>
    public async Task<IActionResult> OnPostCreateAndMoveAsync()
    {
        // the new topic can only be created in a forum the user moderates (of this board)
        var result = await this.Get<IPostingService>().SplitToNewTopicAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageMessage.ID,
                         this.Input.ForumListSelected,
                         this.Input.TopicSubject);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Topics,
            new {f = this.PageBoardContext.PageForumID, name = this.PageBoardContext.PageForum.Name});
    }

    /// <summary>
    /// Move the message to the selected topic.
    /// </summary>
    public async Task<IActionResult> OnPostMoveAsync()
    {
        // a message can only be moved to another topic (not deleted, not the link of a moved topic)
        // in a forum the user moderates (of this board)
        var result = await this.Get<IPostingService>().MoveMessageAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageMessage.ID,
                         this.Input.TopicListSelected);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Post,
            new {m = this.PageBoardContext.PageMessage.ID, name = result.Value.TopicName});
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public void OnGet()
    {
        this.Input = new MoveMessageInputModel {
                                        ForumListSelected = this.PageBoardContext.PageForumID
                                    };
    }
}
