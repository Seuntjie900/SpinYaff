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

namespace SpinYaff.Pages.Admin;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The control generates test data for different data layers.
/// </summary>
public class TestDataModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public TestDataInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the categories.
    /// </summary>
    /// <value>The categories.</value>
    public SelectList Categories { get; set; }

    /// <summary>
    /// Gets or sets the forums start masks.
    /// </summary>
    /// <value>The forums start masks.</value>
    public SelectList ForumsStartMasks { get; set; }

    /// <summary>
    /// Gets or sets the board list.
    /// </summary>
    /// <value>The board list.</value>
    public SelectList BoardList { get; set; }

    /// <summary>
    /// Gets or sets the forums parent list.
    /// </summary>
    /// <value>The forums parent list.</value>
    public SelectList ForumsParentList { get; set; }

    /// <summary>
    /// Gets or sets the topics forum list.
    /// </summary>
    /// <value>The topics forum list.</value>
    public SelectList TopicsForumList { get; set; }

    /// <summary>
    /// Gets or sets the posts forum list.
    /// </summary>
    /// <value>The posts forum list.</value>
    public SelectList PostsForumList { get; set; }

    /// <summary>
    /// Gets or sets the posts topics list.
    /// </summary>
    /// <value>The posts topics list.</value>
    public SelectList PostsTopicsList { get; set; }

    /// <summary>
    /// Gets or sets the topic priorities.
    /// </summary>
    /// <value>The topic priorities.</value>
    public List<SelectListItem> TopicPriorities { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="TestDataModel"/> class.
    /// </summary>
    public TestDataModel()
        : base("ADMIN_TESTDATA", ForumPages.Admin_TestData)
    {
    }

    /// <summary>
    /// The test data generator is only available in debug builds and only for the host admin
    /// (it creates boards and users, private messages and categories in any board), for all handlers.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
#if RELEASE
        context.Result = this.Get<ILinkBuilder>().AccessDenied();
#else
        if (!this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
#endif
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink("TEST DATA GENERATOR", string.Empty);

        this.PageTitle = "TEST DATA GENERATOR";
    }

    /// <summary>
    /// The create test data click.
    /// </summary>
    public async Task<IActionResult> OnPostCreateTestDataAsync()
    {
        // the password of the created users is typed twice, nothing is created if they differ
        if (this.Input.Password != this.Input.Password2)
        {
            await this.BindDataAsync();

            return this.PageBoardContext.Notify(this.GetText("ADMIN_EDITBOARD", "MSG_PASS_MATCH"), MessageTypes.warning);
        }

        // the home page of the users like on the profile: https:// is added to an address without a scheme
        if (this.Input.HomePage.IsSet())
        {
            this.Input.HomePage = this.Input.HomePage.Trim();

            if (!this.Input.HomePage.Contains("://"))
            {
                this.Input.HomePage = $"https://{this.Input.HomePage}";
            }

            if (!ValidationHelper.IsValidUrl(this.Input.HomePage))
            {
                await this.BindDataAsync();

                return this.PageBoardContext.Notify(this.GetText("PROFILE", "BAD_HOME"), MessageTypes.warning);
            }
        }

        var report = await this.Get<ITestDataService>().CreateAsync(this.Get<ICurrentForumUser>(), this.Input);

        // the lists are shown again (the selects were empty, a second launch used no board)
        await this.BindDataAsync();

        // the notices of the generator (e.g. an unknown 'from' user of the private messages) are shown with the
        // report, a notification of their own was replaced by the report
        return this.PageBoardContext.Notify(
            string.Concat(report.Text, string.Concat(report.Notices.Select(notice => notice.Text))),
            report.Notices.Exists(notice => notice.Type == MessageTypes.warning) ? MessageTypes.warning : MessageTypes.success);
    }

    /// <summary>
    /// The page load.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        this.Input = new TestDataInputModel {
                                        UsersBoardsList = this.PageBoardContext.PageBoardID,
                                        CategoriesBoardsList = this.PageBoardContext.PageBoardID,
                                        PMessagesBoardsList = this.PageBoardContext.PageBoardID,
                                        ForumsStartMask = this.PageBoardContext.BoardSettings.ForumDefaultAccessMask,
                                        From = this.PageBoardContext.PageUser.Name,
                                        To = this.PageBoardContext.PageUser.Name,
                                        TopicsPriorityList = 0
                                    };

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Called when [post].
    /// </summary>
    public Task OnPostAsync()
    {
        return this.BindDataAsync();
    }

    private async Task BindDataAsync()
    {
        var testData = this.Get<ITestDataService>();
        var host = this.Get<ICurrentForumUser>();

        this.Categories = new SelectList(
            testData.GetCategories(host),
            nameof(Category.ID),
            nameof(Category.Name));

        // Access Mask Lists
        this.ForumsStartMasks = new SelectList(
            await testData.GetAccessMasksAsync(host),
            nameof(AccessMask.ID),
            nameof(AccessMask.Name));

        // Board lists
        this.BoardList = new SelectList(await testData.GetBoardsAsync(host), nameof(Board.ID), nameof(Board.Name));

        this.TopicPriorities = [
            new SelectListItem("Normal", "0"),
            new SelectListItem("Sticky", "1"),
            new SelectListItem("Announcement", "2")
        ];

        if (this.Input.ForumsCategory != 0)
        {
            this.ForumsParentList = new SelectList(
                testData.GetForums(host, this.Input.ForumsCategory),
                nameof(ForumSorted.ForumID),
                nameof(ForumSorted.Forum));
        }

        if (this.Input.TopicsCategory != 0)
        {
            this.TopicsForumList = new SelectList(
                testData.GetForums(host, this.Input.TopicsCategory),
                nameof(ForumSorted.ForumID),
                nameof(ForumSorted.Forum));
        }

        if (this.Input.PostsCategory != 0)
        {
            this.PostsForumList = new SelectList(
                testData.GetForums(host, this.Input.PostsCategory),
                nameof(ForumSorted.ForumID),
                nameof(ForumSorted.Forum));
        }

        if (this.Input.PostsForum != 0)
        {
            var topics = testData.GetTopics(host, this.Input.PostsForum);

            this.PostsTopicsList = new SelectList(topics, nameof(PagedTopic.TopicID), nameof(PagedTopic.Subject));
        }
    }
}
