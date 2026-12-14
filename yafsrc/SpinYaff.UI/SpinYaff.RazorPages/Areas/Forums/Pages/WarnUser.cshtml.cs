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
using System.Threading.Tasks;

namespace SpinYaff.Pages;

using Microsoft.AspNetCore.Mvc.Filters;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// The page that warns the author of a post (moderators).
/// </summary>
public class WarnUserModel : ForumPageRegistered
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WarnUserModel"/> class.
    /// </summary>
    public WarnUserModel()
        : base("WARNUSER", ForumPages.WarnUser)
    {
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public WarnUserInputModel Input { get; set; } = new();

    /// <summary>
    /// Gets the author of the post.
    /// </summary>
    public User Author { get; private set; }

    /// <summary>
    /// Gets the warnings of the author (newest first) with the moderators that gave them.
    /// </summary>
    public List<(UserWarning Warning, User Moderator)> Warnings { get; private set; } = [];

    /// <summary>
    /// Gets the active warning points of the author.
    /// </summary>
    public int ActivePoints { get; private set; }

    /// <inheritdoc />
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageMessage is null || !this.PageBoardContext.ForumModeratorAccess)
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
    /// The form with the days of the board.
    /// </summary>
    /// <returns>The page, or access denied if the author can't be warned.</returns>
    public async Task<IActionResult> OnGetAsync()
    {
        if (!await this.LoadAsync())
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.Input = new WarnUserInputModel { ExpireDays = this.PageBoardContext.BoardSettings.WarningExpireDays };

        return this.Page();
    }

    /// <summary>
    /// Warns the author; enough points suspend the author.
    /// </summary>
    /// <returns>The post.</returns>
    public async Task<IActionResult> OnPostWarnAsync()
    {
        if (!await this.LoadAsync())
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var message = this.PageBoardContext.PageMessage;

        var result = await this.Get<IUserWarningService>().WarnAsync(
                         this.Get<ICurrentForumUser>(),
                         message.ID,
                         this.Input.Reason,
                         this.Input.Points,
                         this.Input.ExpireDays,
                         this.Input.SendMessage);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        var notice = result.Value.SuspendedUntil is { } until
                         ? this.GetTextFormatted(
                             "SUSPENDED",
                             result.Value.ActivePoints,
                             this.Get<IDateTimeService>().FormatDateTime(until))
                         : this.GetText("WARNED");

        this.PageBoardContext.SessionNotify(notice, MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Post,
            new { m = message.ID, name = this.PageBoardContext.PageTopic.TopicName });
    }

    /// <summary>
    /// Removes a warning of the author.
    /// </summary>
    /// <param name="id">The warning.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostRemoveAsync(int id)
    {
        if (!await this.LoadAsync())
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var result = await this.Get<IUserWarningService>().RemoveAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageMessage.ID,
                         id);

        await this.LoadAsync();

        this.Input = new WarnUserInputModel { ExpireDays = this.PageBoardContext.BoardSettings.WarningExpireDays };

        return result.Succeeded
                   ? this.PageBoardContext.Notify(this.GetText("REMOVED"), MessageTypes.success)
                   : this.FailureResult(result);
    }

    /// <summary>
    /// Loads the author and the warnings.
    /// </summary>
    /// <returns><c>false</c> if the user can't warn the author of the post.</returns>
    private async Task<bool> LoadAsync()
    {
        var service = this.Get<IUserWarningService>();
        var actor = this.Get<ICurrentForumUser>();
        var messageId = this.PageBoardContext.PageMessage.ID;

        this.Author = await service.GetWarnableAuthorAsync(actor, messageId);

        if (this.Author is null)
        {
            return false;
        }

        (this.Warnings, this.ActivePoints) = await service.GetWarningsAsync(actor, messageId);

        return true;
    }
}
