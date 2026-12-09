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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using System.Threading.Tasks;

namespace SpinYaff.Pages;

using System.Collections.Generic;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Core.Services;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The topics list page
/// </summary>
public class TopicsModel : ForumPage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "TopicsModel" /> class.
    /// </summary>
    public TopicsModel()
        : base("TOPICS", ForumPages.Topics)
    {
    }

    /// <summary>
    /// Gets or sets the page size.
    /// </summary>
    public SelectList ShowList { get; set; }

    /// <summary>
    /// Gets or sets the sub forums.
    /// </summary>
    public List<ForumRead> SubForums { get; set; }

    /// <summary>
    /// Gets or sets the announcements.
    /// </summary>
    [BindProperty]
    public List<PagedTopic> Announcements { get; set; }

    /// <summary>
    /// Gets or sets the topics.
    /// </summary>
    [BindProperty]
    public List<PagedTopic> Topics { get; set; }

    /// <summary>
    /// Gets or sets the show topic list selected.
    /// </summary>
    [BindProperty]
    public int ShowTopicListSelected { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum, true);
    }

    /// <summary>
    /// The post handlers (page size, show list, watch, ...) need read access to the forum,
    /// the get handler checks it on its own (guests are sent to the login).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (Microsoft.AspNetCore.Http.HttpMethods.IsPost(this.Request.Method) && !this.PageBoardContext.ForumReadAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        // the filter is only sent by the post handlers, a page opened with get shows the default of the board
        this.ShowTopicListSelected = this.PageBoardContext.BoardSettings.ShowTopicsDefault;

        if (this.PageBoardContext.IsGuest && !this.PageBoardContext.ForumReadAccess)
        {
            // attempt to get permission by redirecting to login...
            var result = this.Get<IPermissions>().HandleRequest(ViewPermissions.RegisteredUsers);

            if (result != null)
            {
                return result;
            }
        }
        else if (!this.PageBoardContext.ForumReadAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (this.PageBoardContext.PageForum.RemoteURL.IsSet())
        {
            return this.Redirect(this.PageBoardContext.PageForum.RemoteURL);
        }

        var slugRedirect = this.RedirectToCurrentSlug(this.PageBoardContext.PageForum.Name);

        if (slugRedirect is not null)
        {
            return slugRedirect;
        }

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Loads more Topics for infinite scrolling.
    /// </summary>
    /// <param name="pageIndex">
    /// The zero-based page index to load ("page" is the route value of the razor page).
    /// </param>
    /// <param name="show">
    /// The date filter, mirrors <see cref="ShowTopicListSelected"/>.
    /// </param>
    /// <param name="size">
    /// The page size to load.
    /// </param>
    public async Task<IActionResult> OnGetLoadMoreTopicsAsync(int pageIndex, int show, int size)
    {
        if (!this.PageBoardContext.ForumReadAccess)
        {
            return this.NotFound();
        }
        // the values come from the client (the page offers at most 50 entries)
        // "page" is the route value of the razor page (its path), the query value of the page index is "pageIndex"
        var page = Math.Max(pageIndex, 0);
        size = Math.Clamp(size, 1, 100);


        // option 0 shows all topics, option n the topics of the last days[n - 1] days
        int[] days = [1, 2, 7, 14, 31, 2 * 31, 6 * 31, 365];

        var topics = await this.Get<ITopicQueryService>().GetTopicsAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageForumID,
            show <= 0 || show > days.Length ? DateTimeHelper.SqlDbMinTime() : DateTime.UtcNow.AddDays(-days[show - 1]),
            page,
            size);

        return new PartialViewResult
        {
            ViewName = "_TopicsListItems", ViewData = new ViewDataDictionary<List<PagedTopic>>(this.ViewData, topics)
        };
    }

    /// <summary>
    /// The announcements and the first page of topics with the current last posts (real-time updates).
    /// </summary>
    /// <param name="show">
    /// The date filter, mirrors <see cref="ShowTopicListSelected"/>.
    /// </param>
    /// <param name="size">
    /// The page size.
    /// </param>
    public async Task<IActionResult> OnGetLiveTopicsAsync(int show, int size)
    {
        if (!this.PageBoardContext.ForumReadAccess)
        {
            return this.NotFound();
        }

        var announcements = await this.Get<ITopicQueryService>().GetAnnouncementsAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageForumID,
            0,
            10);

        var result = await this.OnGetLoadMoreTopicsAsync(0, show, size);

        if (result is not PartialViewResult { ViewData.Model: List<PagedTopic> topics } partial)
        {
            return result;
        }

        var liveTopics = new List<PagedTopic>(announcements);

        liveTopics.AddRange(topics);

        partial.ViewData = new ViewDataDictionary<List<PagedTopic>>(this.ViewData, liveTopics);

        return partial;
    }

    /// <summary>
    /// Toggle Collapse State
    /// </summary>
    /// <param name="target">
    /// The target.
    /// </param>
    public Task OnPostToggleCollapseAsync(string target)
    {
        this.Get<ISessionService>().PanelState.TogglePanelState(target, this.PageBoardContext.BoardSettings.DefaultCollapsiblePanelState);

        return this.BindDataAsync();
    }

    /// <summary>
    /// Change Topics Count
    /// </summary>
    public Task OnPostPageSizeAsync()
    {
        return this.BindDataAsync();
    }

    /// <summary>
    /// Change Topics listed by x Date
    /// </summary>
    public Task OnPostShowListAsync()
    {
        return this.BindDataAsync();
    }

    /// <summary>
    /// Search Current Forum
    /// </summary>
    /// <param name="forumSearch">
    /// The forum search.
    /// </param>
    public async Task<IActionResult> OnPostForumSearchAsync(string forumSearch)
    {
        if (forumSearch.IsSet())
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Search,
                new { search = forumSearch, forum = this.PageBoardContext.PageForumID });
        }

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Add / Remove Watch Forum
    /// </summary>
    public async Task OnPostWatchForumAsync()
    {
        if (!this.PageBoardContext.ForumReadAccess)
        {
            return;
        }

        if (this.PageBoardContext.IsGuest)
        {
            this.PageBoardContext.Notify(this.GetText("WARN_LOGIN_FORUMWATCH"), MessageTypes.warning);
            return;
        }

        // toggles the watch of the forum
        var forumQuery = this.Get<IForumQueryService>();
        var actor = this.Get<ICurrentForumUser>();

        var watching = await forumQuery.IsWatchingForumAsync(actor, this.PageBoardContext.PageForumID);

        await forumQuery.SetForumWatchAsync(actor, this.PageBoardContext.PageForumID, !watching);

        this.PageBoardContext.Notify(this.GetText(watching ? "INFO_UNWATCH_FORUM" : "INFO_WATCH_FORUM"), MessageTypes.success);

        await this.BindDataAsync();
    }

    /// <summary>
    /// Mark Forum as Read
    /// </summary>
    public Task OnPostMarkReadAsync()
    {
        this.Get<IReadTrackCurrentUser>().SetForumRead(this.PageBoardContext.PageForumID);

        return this.BindDataAsync();
    }

    /// <summary>
    /// The bind data.
    /// </summary>
    private async Task BindDataAsync()
    {
        this.ShowList = new SelectList(
            StaticDataHelper.TopicTimes(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        this.PageSizeList = new SelectList(StaticDataHelper.PageEntries(), nameof(SelectListItem.Value), nameof(SelectListItem.Text));

        var forums = await this.Get<DataBroker>().BoardLayoutAsync(
            this.PageBoardContext.PageBoardID,
            this.PageBoardContext.PageUserID,
            0,
            20000,
            this.PageBoardContext.PageCategoryID,
            this.PageBoardContext.PageForumID);

        // Render Sub forum(s)
        if (forums.Count != 0)
        {
            this.SubForums = forums;
        }

        this.Announcements = await this.Get<ITopicQueryService>().GetAnnouncementsAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageForumID,
            0,
            10);

        // option 0 shows all topics, option n the topics of the last days[n - 1] days
        int[] days = [1, 2, 7, 14, 31, 2 * 31, 6 * 31, 365];

        this.Topics = await this.Get<ITopicQueryService>().GetTopicsAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageForumID,
            this.ShowTopicListSelected <= 0 || this.ShowTopicListSelected > days.Length ? DateTimeHelper.SqlDbMinTime() : DateTime.UtcNow.AddDays(-days[this.ShowTopicListSelected - 1]),
            this.PageBoardContext.PageIndex,
            this.Size);
    }
}