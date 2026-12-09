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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using Microsoft.AspNetCore.Mvc.RazorPages;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Core.Utilities.StringUtils;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// Post Message History Page.
/// </summary>
public class MessageHistoryModel : ForumPageRegistered
{
    /// <summary>
    /// Gets or sets the revisions list.
    /// </summary>
    /// <value>The revisions list.</value>
    [BindProperty]
    public List<MessageHistoryTopic> RevisionsList { get; set; }

    /// <summary>
    /// Gets or sets the difference text.
    /// </summary>
    /// <value>The difference text.</value>
    [BindProperty]
    public string DiffText { get; set; }

    /// <summary>
    ///   Initializes a new instance of the <see cref = "MessageHistoryModel" /> class.
    /// </summary>
    public MessageHistoryModel()
        : base("MESSAGEHISTORY", ForumPages.MessageHistory)
    {
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="m">The message ID.</param>
    /// <returns>IActionResult.</returns>
    public IActionResult OnGet(int m)
    {
        return this.CheckAccess() ?? this.BindData();
    }

    /// <summary>
    /// Redirect to the changed post
    /// </summary>
    public IActionResult OnPostReturn()
    {
        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Post,
            new {m = this.PageBoardContext.PageMessage.ID, name = this.PageBoardContext.PageTopic.TopicName});
    }

    /// <summary>
    /// Redirect to the reported posts page
    /// </summary>
    public IActionResult OnPostReturnForum(int f)
    {
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_ReportedPosts, new {f});
    }

    /// <summary>
    /// Handle Commands for restoring an old Message Version
    /// </summary>
    public async Task<IActionResult> OnPostRestoreAsync(string edited)
    {
        // only admins and moderators of the post's forum can restore an old version
        if (this.PageBoardContext.PageMessage is null)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var result = await this.Get<IPostingService>().RestoreHistoryAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageMessage.ID,
                         edited);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        this.BindData();

        return this.PageBoardContext.Notify(this.GetText("MESSAGE_RESTORED"), MessageTypes.success);
    }

    /// <summary>
    /// The get IP address.
    /// </summary>
    /// <param name="dataItem">
    /// The data item.
    /// </param>
    /// <returns>
    /// The <see cref="string"/>.
    /// </returns>
    public string GetIpAddress(MessageHistoryTopic dataItem)
    {
        var ip = IPHelper.GetIpAddressAsString(dataItem.IP);

        return ip.IsSet() ? ip : IPHelper.GetIpAddressAsString(dataItem.MessageIP);
    }

    /// <summary>
    /// Render Diff Message
    /// </summary>
    public IActionResult OnPostShowDiff()
    {
        var denied = this.CheckAccess();

        if (denied is not null)
        {
            return denied;
        }

        // the form only contains the check boxes: the versions are loaded again (the list is ordered by
        // the edit time, new versions are added at the end)
        var selected = this.RevisionsList ?? [];

        var result = this.BindData();

        if (result is not PageResult)
        {
            return result;
        }

        for (var i = 0; i < this.RevisionsList.Count && i < selected.Count; i++)
        {
            this.RevisionsList[i].Selected = selected[i].Selected;
        }

        var dmp = new DiffMatchPatch();

        var messages = this.RevisionsList.Where(item => item.Selected).ToList();

        if (messages.NullOrEmpty())
        {
            return this.PageBoardContext.Notify(
                this.GetText("MESSAGEHISTORY", "NOTHING_SELECTED"),
                MessageTypes.warning);
        }

        if (messages.Count == 1)
        {
            return this.PageBoardContext.Notify(this.GetText("MESSAGEHISTORY", "SELECT_BOTH"), MessageTypes.warning);
        }

        var message1 = messages[0];
        var message2 = messages[1];

        try
        {
            var diff = dmp.DiffMain(message1.Message, message2.Message, true);

            dmp.CleanupSemantic(diff);

           this.DiffText = DiffMatchPatch.PrettyHtml(diff);
        }
        catch (Exception)
        {
            this.DiffText = string.Empty;
        }

        return this.Page();
    }

    /// <summary>
    /// Gets the edit reason.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="index">The position of the version, the oldest is the first (the current message is the last).</param>
    /// <returns>System.String.</returns>
    public string GetEditReason(MessageHistoryTopic message, int index)
    {
        // only the oldest version can be the original: the time alone is not enough, MySQL stores whole seconds
        // and an edit in the second of the post looked like the original (its reason was not shown)
        if (index > 0 || message.Edited != message.Posted)
        {
            // the reason is stored html encoded, the view encodes it (once)
            return message.EditReason.IsNotSet() ? this.GetText("EDIT_REASON_NA") : System.Net.WebUtility.HtmlDecode(message.EditReason);
        }

        return this.GetText("ORIGINALMESSAGE");
    }

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        this.PageBoardContext.PageLinks.AddLink(this.GetText("TITLE"), string.Empty);
    }

    /// <summary>
    /// Checks that the user can view the history of the message.
    /// </summary>
    /// <returns>The redirect when the access is denied, otherwise <c>null</c>.</returns>
    private IActionResult CheckAccess()
    {
        if (this.PageBoardContext.IsGuest)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // the history contains the current text, deleted and not approved posts (of others) only for moderators
        if (this.PageBoardContext.PageMessage is null || !MessageAccessHelper.CanViewMessage(
                this.PageBoardContext.PageMessage,
                this.PageBoardContext.PageUserID,
                this.PageBoardContext.ForumModeratorAccess))
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        return null;
    }

    /// <summary>
    /// Binds data to data source
    /// </summary>
    private IActionResult BindData()
    {
        // Fill revisions list repeater.
        this.RevisionsList = this.Get<ITopicQueryService>().GetMessageRevisions(
            this.PageBoardContext.PageMessage.ID,
            this.PageBoardContext.BoardSettings.MessageHistoryDaysToLog);

        if (this.RevisionsList.NullOrEmpty())
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var canRead = this.Get<ITopicQueryService>().CanReadMessage(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageMessage.ID);

        return !canRead ? this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid) : this.Page();
    }
}