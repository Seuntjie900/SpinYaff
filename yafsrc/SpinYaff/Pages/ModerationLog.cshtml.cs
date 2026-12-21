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

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The moderation log (upstream YAF.NET d143930f7e): the decisions of the moderators, the own ones with the appeal.
/// </summary>
public class ModerationLogModel : ForumPage
{
    /// <summary>
    /// The entries of a page.
    /// </summary>
    public const int PageSize = 25;

    /// <summary>
    /// Initializes a new instance of the <see cref="ModerationLogModel"/> class.
    /// </summary>
    public ModerationLogModel()
        : base("MODERATION_LOG", ForumPages.ModerationLog)
    {
    }

    /// <summary>
    /// Gets or sets the entries.
    /// </summary>
    public List<ModerationAction> Actions { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of all entries.
    /// </summary>
    public long Count { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only the entries about the user are shown.
    /// </summary>
    public bool Mine { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only the open appeals are shown.
    /// </summary>
    public bool OpenAppeals { get; set; }

    /// <summary>
    /// Gets or sets the users of the entries by id.
    /// </summary>
    public Dictionary<int, User> Users { get; set; } = [];

    /// <summary>
    /// Gets or sets the topics of the entries by id.
    /// </summary>
    public Dictionary<int, Topic> Topics { get; set; } = [];

    /// <summary>
    /// Gets or sets the entries with an open appeal the user can decide.
    /// </summary>
    public HashSet<int> Decidable { get; set; } = [];

    /// <summary>
    /// Gets a value indicating whether the user is an admin or a moderator.
    /// </summary>
    public bool IsModerator => this.PageBoardContext.IsAdmin || this.PageBoardContext.IsModeratorInAnyForum;

    /// <summary>
    /// Gets a value indicating whether the user can see the log (not only the own entries).
    /// </summary>
    public bool CanSeeLog =>
        this.IsModerator || this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.ShowModerationLogTo);

    /// <inheritdoc />
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.GetText("MODERATION_LOG", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Gets whether the moderator of the entry is shown.
    /// </summary>
    /// <param name="action">The entry.</param>
    /// <returns>If the name is shown.</returns>
    public bool ShowModerator(ModerationAction action)
    {
        return this.IsModerator || this.PageBoardContext.BoardSettings.ShowModeratorNamesInLog
                                || action.ModeratorID == this.PageBoardContext.PageUserID;
    }

    /// <summary>
    /// Gets whether the appeal of the entry is shown.
    /// </summary>
    /// <param name="action">The entry.</param>
    /// <returns>If the appeal is shown.</returns>
    public bool ShowAppeal(ModerationAction action)
    {
        return this.IsModerator || action.UserID == this.PageBoardContext.PageUserID;
    }

    /// <summary>
    /// Gets whether the user can appeal against the entry.
    /// </summary>
    /// <param name="action">The entry.</param>
    /// <returns>If the user can appeal.</returns>
    public bool CanAppeal(ModerationAction action)
    {
        return !this.PageBoardContext.IsGuest && this.Get<IModerationLog>().CanAppeal(action, this.PageBoardContext.PageUserID);
    }

    /// <summary>
    /// Shows the log.
    /// </summary>
    /// <param name="mine">Only the entries about the user.</param>
    /// <param name="open">Only the open appeals (moderators).</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync(bool mine = false, bool open = false)
    {
        if (!this.CanSeeLog)
        {
            // every member sees the entries about the own posts and account
            if (this.PageBoardContext.IsGuest)
            {
                return this.Get<IPermissions>().HandleRequest(
                    (ViewPermissions)this.PageBoardContext.BoardSettings.ShowModerationLogTo);
            }

            mine = true;
        }

        this.Mine = mine && !this.PageBoardContext.IsGuest;
        this.OpenAppeals = open && this.IsModerator && !this.Mine;

        var actor = this.Get<ICurrentForumUser>();

        // the user has seen the actions and decided appeals
        if (this.Mine)
        {
            await this.Get<IModerationLog>().MarkNotificationsReadAsync(actor);
        }

        var page = await this.Get<IModerationLog>().GetLogAsync(
                       actor,
                       this.Mine,
                       this.OpenAppeals,
                       this.PageBoardContext.PageIndex,
                       PageSize);

        this.Actions = page.Actions;
        this.Count = page.Total;
        this.Users = page.Users;
        this.Topics = page.Topics;
        this.Decidable = page.Decidable;

        return this.Page();
    }

    /// <summary>
    /// Appeals against an entry.
    /// </summary>
    /// <param name="id">The entry.</param>
    /// <param name="appealText">Why the member disagrees.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostAppealAsync(int id, string appealText)
    {
        var result = await this.Get<IModerationLog>().AppealAsync(this.Get<ICurrentForumUser>(), id, appealText);

        if (result.Failure is ServiceFailure.AccessDenied)
        {
            return this.FailureResult(result);
        }

        this.PageBoardContext.SessionNotify(
            result.Succeeded ? this.GetText("MODERATION_LOG", "APPEAL_SENT") : this.Localization.GetErrorText(result.Error),
            result.Succeeded ? MessageTypes.success : MessageTypes.warning);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.ModerationLog, new { mine = true });
    }
}
