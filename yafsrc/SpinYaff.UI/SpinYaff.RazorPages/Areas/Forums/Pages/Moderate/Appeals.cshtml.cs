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
/// The open appeals of the members against moderation actions that the moderator can decide (upstream YAF.NET
/// d143930f7e).
/// </summary>
public class AppealsModel : ModerateForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppealsModel"/> class.
    /// </summary>
    public AppealsModel()
        : base("MODERATION_LOG", ForumPages.Moderate_Appeals)
    {
    }

    /// <summary>
    /// Gets or sets the appeals the moderator can decide.
    /// </summary>
    public List<ModerationAction> Appeals { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of the open appeals other moderators decide.
    /// </summary>
    public long Others { get; set; }

    /// <summary>
    /// Gets or sets the users of the appeals by id.
    /// </summary>
    public Dictionary<int, User> Users { get; set; } = [];

    /// <summary>
    /// Gets or sets the topics of the appeals by id.
    /// </summary>
    public Dictionary<int, Topic> Topics { get; set; } = [];

    /// <inheritdoc />
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("MODERATE_DEFAULT", "MODERATEINDEX_TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Moderate_Moderate));

        this.PageBoardContext.PageLinks.AddLink(this.GetText("MODERATION_LOG", "APPEALS_TITLE"));
    }

    /// <summary>
    /// Shows the open appeals.
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync()
    {
        var page = await this.Get<IModerationLog>().GetDecidableAppealsAsync(this.Get<ICurrentForumUser>());

        this.Appeals = page.Actions;
        this.Others = page.Total - page.Actions.Count;
        this.Users = page.Users;
        this.Topics = page.Topics;

        return this.Page();
    }

    /// <summary>
    /// Accepts an appeal.
    /// </summary>
    /// <param name="id">The entry.</param>
    /// <param name="answer">The answer to the member.</param>
    /// <returns>The page.</returns>
    public Task<IActionResult> OnPostAcceptAsync(int id, string answer)
    {
        return this.DecideAsync(id, true, answer);
    }

    /// <summary>
    /// Rejects an appeal.
    /// </summary>
    /// <param name="id">The entry.</param>
    /// <param name="answer">The answer to the member.</param>
    /// <returns>The page.</returns>
    public Task<IActionResult> OnPostRejectAsync(int id, string answer)
    {
        return this.DecideAsync(id, false, answer);
    }

    /// <summary>
    /// Decides an appeal.
    /// </summary>
    /// <param name="id">The entry.</param>
    /// <param name="accept">Accept or reject.</param>
    /// <param name="answer">The answer.</param>
    /// <returns>The page.</returns>
    private async Task<IActionResult> DecideAsync(int id, bool accept, string answer)
    {
        var result = await this.Get<IModerationLog>().DecideAsync(this.Get<ICurrentForumUser>(), id, accept, answer);

        if (result.Failure is ServiceFailure.AccessDenied)
        {
            return this.FailureResult(result);
        }

        if (result.Succeeded)
        {
            this.PageBoardContext.SessionNotify(
                this.GetText("MODERATION_LOG", accept ? "ACCEPTED_DONE" : "REJECTED_DONE"),
                MessageTypes.success);
        }
        else
        {
            this.PageBoardContext.SessionNotify(this.Localization.GetErrorText(result.Error), MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_Appeals);
    }
}
