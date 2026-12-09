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

namespace SpinYaff.Pages.Moderate;

using System.Collections.Generic;
using System.Linq;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// Forum Moderating Page.
/// </summary>
public class ForumsModel : ModerateForumPage
{
    /// <summary>
    /// Gets or sets the user list.
    /// </summary>
    /// <value>The user list.</value>
    [BindProperty]
    public List<Tuple<User, UserForum, AccessMask>> UserList { get; set; }

    /// <summary>
    /// Gets or sets the topic list.
    /// </summary>
    /// <value>The topic list.</value>
    [BindProperty]
    public List<PagedTopic> TopicList { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public ModerateForumsInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ForumsModel"/> class.
    /// </summary>
    public ForumsModel()
        : base("MODERATING", ForumPages.Moderate_Forums)
    {
    }

    /// <summary>
    /// Gets or sets the reported.
    /// </summary>
    public List<ReportedMessage> Reported { get; set; }

    /// <summary>
    /// Only moderators of the forum and admins, and the forum must exist (the page failed without a forum).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        base.OnPageHandlerExecuting(context);

        if (context.Result is null && this.PageBoardContext.PageForum is null)
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddLink(this.GetText("MODERATE", "TITLE"), string.Empty);
    }

    /// <summary>
    /// The on get.
    /// </summary>
    /// <param name="f">
    /// The forum Id.
    /// </param>
    public async Task OnGetAsync(int f)
    {
        this.Input = new ModerateForumsInputModel();

        await this.BindDataAsync();
    }

    /// <summary>
    /// Called when [get add user].
    /// </summary>
    /// <param name="f">The f.</param>
    /// <returns>PartialViewResult.</returns>
    public IActionResult OnGetAddUser(int f)
    {
        if (!this.PageBoardContext.IsAdmin)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        return new PartialViewResult
               {
                   ViewName = "Dialogs/ModForumUser",
                   ViewData = new ViewDataDictionary<ModForumUserModal>(
                       this.ViewData,
                       new ModForumUserModal
                       {
                           ForumId = f
                       })
               };
    }

    /// <summary>
    /// Called when [get edit user].
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="f">The f.</param>
    /// <returns>PartialViewResult.</returns>
    public async Task<IActionResult> OnGetEditUserAsync(int userId, int f)
    {
        if (!this.PageBoardContext.IsAdmin)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // Edit
        var userForum = (await this.Get<IModerationService>().GetForumUsersAsync(
                             this.Get<ICurrentForumUser>(),
                             this.PageBoardContext.PageForumID,
                             userId)).FirstOrDefault();

        if (userForum is null)
        {
            return this.NotFound();
        }

        return new PartialViewResult
               {
                   ViewName = "Dialogs/ModForumUser",
                   ViewData = new ViewDataDictionary<ModForumUserModal>(
                       this.ViewData,
                       new ModForumUserModal
                       {
                           ForumId = f,
                           UserID = userForum.Item1.ID,
                           UserName = userForum.Item1.DisplayOrUserName(),
                           AccessMaskID = userForum.Item2.AccessMaskID
                       })
               };
    }

    /// <summary>
    /// Called when [post].
    /// </summary>
    /// <param name="f">The f.</param>
    public async Task OnPostAsync(int f)
    {
        await this.BindDataAsync();
    }

    /// <summary>
    /// Called when [post remove user].
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <param name="f">The f.</param>
    public async Task OnPostRemoveUserAsync(int id, int f)
    {
        // only admins (nothing is done for the others)
        await this.Get<IModerationService>().RemoveUserForumAccessAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageForumID,
            id);

        await this.BindDataAsync();
    }

    /// <summary>
    /// Called when [post move].
    /// </summary>
    /// <param name="f">The f.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostMoveAsync(int f)
    {
        // a pointer needs the number of days it is shown
        if (this.Input.LeavePointer && this.Input.LinkDays < 1)
        {
            // the page is shown again with the topics
            await this.BindDataAsync();

            return this.PageBoardContext.Notify(this.GetText("POINTER_DAYS_INVALID"), MessageTypes.warning);
        }

        if (this.Input.ForumListSelected <= 0)
        {
            await this.BindDataAsync();

            return this.PageBoardContext.Notify(this.GetText("CANNOT_MOVE_TO_CATEGORY"), MessageTypes.warning);
        }

        // only move if it's a destination is a different forum.
        if (this.Input.ForumListSelected != this.PageBoardContext.PageForumID)
        {
            // ... the user moderates (of this board)
            if (!await this.Get<IForumAccessService>().CanModerateAsync(
                    this.Get<ICurrentForumUser>(),
                    this.Input.ForumListSelected))
            {
                return this.Get<ILinkBuilder>().AccessDenied();
            }

            var list = await this.SelectedForumTopicsAsync();

            if (list.NullOrEmpty())
            {
                await this.BindDataAsync();
                return this.PageBoardContext.Notify(this.GetText("MODERATE", "NOTHING"), MessageTypes.warning);
            }

            foreach (var x in list)
            {
                await this.Get<ITopicService>().MoveTopicAsync(
                    this.Get<ICurrentForumUser>(),
                    x.TopicID,
                    this.Input.ForumListSelected,
                    this.Input.LeavePointer,
                    this.Input.LinkDays);
            }

            await this.BindDataAsync();

            return this.PageBoardContext.Notify(this.GetText("MODERATE", "MOVED"), MessageTypes.success);
        }

        await this.BindDataAsync();

        return this.PageBoardContext.Notify(this.GetText("MODERATE", "MOVE_TO_DIFFERENT"), MessageTypes.danger);
    }

    /// <summary>
    /// Locks the selected topics.
    /// </summary>
    /// <returns>The <see cref="IActionResult"/>.</returns>
    public Task<IActionResult> OnPostLockTopicsAsync()
    {
        return this.SetLockedAsync(true);
    }

    /// <summary>
    /// Unlocks the selected topics.
    /// </summary>
    /// <returns>The <see cref="IActionResult"/>.</returns>
    public Task<IActionResult> OnPostUnlockTopicsAsync()
    {
        return this.SetLockedAsync(false);
    }

    /// <summary>
    /// Deletes all the Selected Topics
    /// </summary>
    public async Task<IActionResult> OnPostDeleteTopicsAsync()
    {
        var list = await this.SelectedForumTopicsAsync();

        if (list.NullOrEmpty())
        {
            await this.BindDataAsync();

            return this.PageBoardContext.Notify(this.GetText("MODERATE", "NOTHING"), MessageTypes.warning);
        }

        foreach (var x in list)
        {
            await this.Get<ITopicService>().DeleteTopicAsync(this.Get<ICurrentForumUser>(), x.TopicID, false);
        }

        this.PageBoardContext.SessionNotify(this.GetText("moderate", "deleted"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_Forums, new { f = this.PageBoardContext.PageForumID });
    }

    /// <summary>
    /// Locks or unlocks the selected topics (like the lock of a topic on its page).
    /// </summary>
    /// <param name="locked">Lock (true) or unlock (false).</param>
    /// <returns>The <see cref="IActionResult"/>.</returns>
    private async Task<IActionResult> SetLockedAsync(bool locked)
    {
        var list = await this.SelectedForumTopicsAsync();

        if (list.NullOrEmpty())
        {
            await this.BindDataAsync();

            return this.PageBoardContext.Notify(this.GetText("MODERATE", "NOTHING"), MessageTypes.warning);
        }

        var count = 0;

        foreach (var item in list)
        {
            var result = await this.Get<ITopicService>().SetLockedAsync(this.Get<ICurrentForumUser>(), item.TopicID, locked);

            // only the topics that changed are counted
            if (result.Succeeded && result.Value)
            {
                count++;
            }
        }

        this.PageBoardContext.SessionNotify(
            this.GetTextFormatted(locked ? "TOPICS_LOCKED" : "TOPICS_UNLOCKED", count),
            MessageTypes.success);

        // the list is shown again with the new state (the selection is not kept)
        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Moderate_Forums,
            new { f = this.PageBoardContext.PageForumID, p = this.PageBoardContext.PageIndex + 1 });
    }

    /// <summary>
    /// Bind data for this control.
    /// </summary>
    private async Task BindDataAsync()
    {
        this.PageSizeList = new SelectList(StaticDataHelper.PageEntries(), nameof(SelectListItem.Value), nameof(SelectListItem.Text));

        var baseSize = this.Size;
        var currentPageIndex = this.PageBoardContext.PageIndex;

        this.TopicList = await this.Get<IModerationService>().GetForumTopicsAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageForumID,
            currentPageIndex,
            baseSize);

        this.ClearPostedList(nameof(this.TopicList));

        this.UserList = await this.Get<IModerationService>().GetForumUsersAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageForumID);

        this.Input.ForumListSelected = 0;
    }

    /// <summary>
    /// Gets the selected topics, only the topics of the moderated forum (the list is sent by the client).
    /// </summary>
    /// <returns>Returns the selected topics</returns>
    private async Task<List<PagedTopic>> SelectedForumTopicsAsync()
    {
        var selected = new List<PagedTopic>();

        foreach (var topic in (this.TopicList ?? []).Where(x => x.Selected))
        {
            if (await this.Get<IModerationService>().IsTopicInForumAsync(this.PageBoardContext.PageForumID, topic.TopicID))
            {
                selected.Add(topic);
            }
        }

        return selected;
    }
}
