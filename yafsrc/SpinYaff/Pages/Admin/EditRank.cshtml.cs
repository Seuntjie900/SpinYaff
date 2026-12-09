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

namespace SpinYaff.Pages.Admin;

using System.Linq;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// Add or Edit User Rank Page.
/// </summary>
public class EditRankModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditRankInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="EditRankModel"/> class.
    /// </summary>
    public EditRankModel()
        : base("ADMIN_EDITRANK", ForumPages.Admin_EditRank)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_RANKS", "TITLE"), this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Ranks));

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITRANK", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Gets the name of the start rank of the board when it is another rank (it loses the flag when this rank
    /// becomes the start rank).
    /// </summary>
    /// <returns>Returns the name or null</returns>
    public string GetOtherStartRankName()
    {
        return this.Get<IRankAdminService>().GetOtherStartRankName(this.Get<ICurrentForumUser>(), this.Input?.Id ?? 0);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(int? r = null)
    {
        this.Input = new EditRankInputModel();

        if (r is null or 0)
        {
            return this.Page();
        }

        var rankId = r.Value;
        var rank = this.Get<IRankAdminService>().Get(this.Get<ICurrentForumUser>(), rankId);


        this.Input.Id = rankId;
        this.Input.Name = rank.Name;
        this.Input.IsStart = rank.RankFlags.IsStart;
        this.Input.IsLadder = rank.RankFlags.IsLadder;
        this.Input.MinPosts = rank.MinPosts ?? 0;
        this.Input.Style = rank.Style;
        this.Input.RankPriority = rank.SortOrder;
        this.Input.UsrAlbums = rank.UsrAlbums;
        this.Input.UsrAlbumImages = rank.UsrAlbumImages;
        this.Input.UsrSigChars = rank.UsrSigChars;
        this.Input.UsrSigBBCodes = rank.UsrSigBBCodes;
        this.Input.Description = rank.Description;

        return this.Page();
    }

    /// <summary>
    /// Save (New) Rank
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // the name is saved without the spaces around it (the form shows it so)
        this.Input.Name = this.Input.Name?.Trim();

        var result = await this.Get<IRankAdminService>().SaveAsync(
            this.Get<ICurrentForumUser>(),
            new SaveRankCommand(
                this.Input.Id > 0 ? this.Input.Id : null,
                this.Input.Name,
                this.Input.IsStart,
                this.Input.IsLadder,
                this.Input.MinPosts,
                this.Input.Style,
                this.Input.RankPriority,
                this.Input.Description,
                this.Input.UsrSigChars,
                this.Input.UsrSigBBCodes,
                this.Input.UsrAlbums,
                this.Input.UsrAlbumImages));

        if (result.Succeeded)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Ranks);
        }

        // the start rank keeps the flag
        if (result.Error.Tag == "MSG_START_RANK")
        {
            this.Input.IsStart = true;
        }

        return this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
    }

    /// <summary>
    /// Only ranks of the current board can be edited (all handlers, the id is sent by the client).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        var id = context.HandlerArguments.TryGetValue("r", out var argument) && argument is int argumentId ? argumentId : this.Input?.Id;

        // a negative id is no new item either (it was not checked and the page failed)
        if (id is not (null or 0) && !this.Get<IRankAdminService>().IsBoardRank(this.Get<ICurrentForumUser>(), id.Value))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }
}