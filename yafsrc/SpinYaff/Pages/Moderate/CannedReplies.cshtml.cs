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

namespace SpinYaff.Pages.Moderate;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The canned replies of the moderators (Moderate > Canned Replies).
/// </summary>
public class CannedRepliesModel : ModerateForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CannedRepliesModel"/> class.
    /// </summary>
    public CannedRepliesModel()
        : base("CANNED_REPLIES", ForumPages.Moderate_CannedReplies)
    {
    }

    /// <summary>
    /// Gets or sets the replies of the board.
    /// </summary>
    public List<CannedReply> Replies { get; set; } = [];

    /// <summary>
    /// Gets or sets the title of the reply to save.
    /// </summary>
    [BindProperty]
    public string Title { get; set; }

    /// <summary>
    /// Gets or sets the text of the reply to save.
    /// </summary>
    [BindProperty]
    public string Text { get; set; }

    /// <inheritdoc />
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("MODERATE_DEFAULT", "MODERATEINDEX_TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Moderate_Moderate));

        this.PageBoardContext.PageLinks.AddLink(this.GetText("CANNED_REPLIES", "TITLE"));
    }

    /// <summary>
    /// The list and the form of a new reply.
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync()
    {
        this.Replies = await this.Get<ICannedReplyService>().GetRepliesAsync(this.Get<ICurrentForumUser>());

        return this.Page();
    }

    /// <summary>
    /// Adds a reply, or changes one.
    /// </summary>
    /// <param name="id">The reply to change, none for a new one.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostSaveAsync(int? id)
    {
        var result = await this.Get<ICannedReplyService>().SaveAsync(this.Get<ICurrentForumUser>(), id, this.Title, this.Text);

        return this.Done(result, "SAVED", MessageTypes.success);
    }

    /// <summary>
    /// Deletes a reply.
    /// </summary>
    /// <param name="id">The reply.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var result = await this.Get<ICannedReplyService>().DeleteAsync(this.Get<ICurrentForumUser>(), id);

        return this.Done(result, "DELETED", MessageTypes.info);
    }

    /// <summary>
    /// Shows the notice of the result on the page again (a reload does not send the form again).
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="doneTag">The text when it succeeded.</param>
    /// <param name="type">The type of the notice when it succeeded.</param>
    /// <returns>The page.</returns>
    private IActionResult Done(ServiceResult result, string doneTag, MessageTypes type)
    {
        if (result.Failure is ServiceFailure.AccessDenied)
        {
            return this.FailureResult(result);
        }

        if (result.Succeeded)
        {
            this.PageBoardContext.SessionNotify(this.GetText("CANNED_REPLIES", doneTag), type);
        }
        else if (result.Failure is not ServiceFailure.NotFound)
        {
            this.PageBoardContext.SessionNotify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_CannedReplies);
    }
}
