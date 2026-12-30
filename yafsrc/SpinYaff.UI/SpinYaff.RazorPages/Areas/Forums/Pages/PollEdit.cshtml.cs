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

/// <summary>
/// The Poll Edit Page.
/// </summary>
public class PollEditModel : ForumPage
{
    /// <summary>
    /// Gets a value indicating whether the topic should be approved (it is not shown yet,
    /// the user gets the info instead).
    /// </summary>
    public bool TopicUnapproved { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="PollEditModel"/> class.
    ///   Initializes a new instance of the ReportPost class.
    /// </summary>
    public PollEditModel()
        : base("POLLEDIT", ForumPages.PollEdit)
    {
    }

    /// <summary>
    /// Gets or sets PollID (the poll of the topic, null for a new poll).
    /// </summary>
    public int? PollId { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public PollEditInputModel Input { get; set; }

    /// <summary>
    /// The cancel_ click.
    /// </summary>
    public IActionResult OnPostCancel(int? ra = null)
    {
        this.TopicUnapproved = ra == 1;

        return this.ReturnToPage();
    }

    /// <summary>
    /// The page_ load.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(int? pollId = null, int? t = null, int? ra = null)
    {
        this.PollId = null;
        this.Input = new PollEditInputModel();

        // a new topic which should be approved (kept for the save)
        this.TopicUnapproved = ra == 1;

        if (t.HasValue)
        {
            this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);

            this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);
        }

        // Check if the user has the page access and variables are correct (before the poll id is kept for the save)
        var result = await this.Get<IPollService>().GetPollEditAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageTopicID,
            pollId);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        // handle poll
        if (pollId.HasValue)
        {
            // edit existing poll
            this.PollId = pollId.Value;

            this.PageBoardContext.PageLinks.AddLink(this.GetText("POLLEDIT", "EDITPOLL"), string.Empty);

            this.PageBoardContext.CurrentForumPage.PageTitle = this.GetText("POLLEDIT", "EDITPOLL");
        }
        else
        {
            this.PageBoardContext.PageLinks.AddLink(this.GetText("POLLEDIT", "CREATEPOLL"), string.Empty);

            this.PageBoardContext.CurrentForumPage.PageTitle = this.GetText("POLLEDIT", "CREATEPOLL");
        }

        // the poll, or empty values with as many choices as allowed
        this.Input = result.Value;

        return this.Page();
    }

    /// <summary>
    /// The save poll_ click.
    /// </summary>
    public async Task<IActionResult> OnPostSavePollAsync(int? ra = null)
    {
        this.TopicUnapproved = ra == 1;

        // the edited poll is the poll of the topic (a temp data value was lost when the page was shown
        // again with a warning)
        this.PollId = this.PageBoardContext.PageTopic?.PollID;

        // the same checks as for showing the page, the post can be sent without it
        var result = await this.Get<IPollService>().SavePollAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageTopicID,
            this.Input);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        return this.ReturnToPage();
    }

    /// <summary>
    /// The return to page.
    /// </summary>
    private IActionResult ReturnToPage()
    {
        // the topic was erased in the meantime (e.g. by a moderator)
        if (!this.TopicUnapproved && this.PageBoardContext.PageTopic is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        return this.TopicUnapproved
                   ?
                   // Tell user that his message will have to be approved by a moderator
                   this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Moderated)
                   : this.Get<ILinkBuilder>().Redirect(
                       ForumPages.Posts,
                       new {t = this.PageBoardContext.PageTopic.ID, name = this.PageBoardContext.PageTopic.TopicName});
    }
 }