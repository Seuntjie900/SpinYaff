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

using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The form for reported post complaint text.
/// </summary>
public class ReportPostModel : ForumPage
{
    /// <summary>
    /// Gets or sets the message author.
    /// </summary>
    /// <value>The message author.</value>
    [BindProperty]
    public User MessageAuthor { get; set; }

    /// <summary>
    /// Gets or sets the report.
    /// </summary>
    /// <value>The report.</value>
    [BindProperty]
    public string Report { get; set; }

    /// <summary>
    ///   Initializes a new instance of the ReportPost class.
    /// </summary>
    public ReportPostModel()
        : base("REPORTPOST", ForumPages.ReportPost)
    {
    }

    /// <summary>
    /// Create the Page links (the page only showed the board).
    /// </summary>
    public override void CreatePageLinks()
    {
        if (this.PageBoardContext.PageTopic is null)
        {
            return;
        }

        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);
        this.PageBoardContext.PageLinks.AddLink(this.GetText("REPORTPOST", "HEADER"));
    }

    /// <summary>
    /// Checks the access for all handlers: the post must exist, its forum must be readable (deleted posts
    /// only for moderators) and the user must be allowed to report posts.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        var message = this.PageBoardContext.PageMessage;

        // the page shows the message, deleted and not approved posts (of others) only for moderators
        if (message is null || !this.PageBoardContext.ForumReadAccess
                            || !MessageAccessHelper.CanViewMessage(
                                message,
                                this.PageBoardContext.PageUserID,
                                this.PageBoardContext.ForumModeratorAccess))
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            return;
        }

        if (!this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.ReportPostPermissions))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Report Message.
    /// </summary>
    public async Task<IActionResult> OnPostReportAsync()
    {
        this.Report ??= string.Empty;

        var result = await this.Get<IMessageReportService>().ReportAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageMessage.ID,
                         this.Report);

        if (!result.Succeeded)
        {
            if (result.Failure == ServiceFailure.Validation)
            {
                // the page is shown again with the author of the message
                this.MessageAuthor = await this.Get<IMemberQueryService>().GetUserAsync(
                                         this.PageBoardContext.PageMessage.UserID);
            }

            return this.FailureResult(result);
        }

        this.PageBoardContext.SessionNotify(this.GetText("MSG_REPORTED"), MessageTypes.success);

        // Redirect to reported post
        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Post,
            new {m = this.PageBoardContext.PageMessage.ID, name = this.PageBoardContext.PageTopic.TopicName});
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(int? m = null)
    {
        if (!m.HasValue)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        try
        {
            if (this.PageBoardContext.PageMessage.IsNullOrEmptyField())
            {
                return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            }

            this.MessageAuthor = this.Get<IMemberQueryService>().GetUser(this.PageBoardContext.PageMessage.UserID);
        }
        catch (Exception)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Moderated);
        }

        // We check here if the user have access to the option
        return !this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.ReportPostPermissions)
                   ? this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Moderated)
                   : this.Page();
    }
}