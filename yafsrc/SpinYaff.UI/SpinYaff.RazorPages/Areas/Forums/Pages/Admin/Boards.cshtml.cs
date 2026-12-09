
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
using System.Net;
using System.Threading.Tasks;

namespace SpinYaff.Pages.Admin;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;


/// <summary>
/// Admin Page for managing Boards
/// </summary>
public class BoardsModel : AdminPage
{
    /// <summary>
    /// Gets or sets the list.
    /// </summary>
    /// <value>The list.</value>
    public List<Board> List { get; set; }

    /// <summary>
    /// Gets or sets the key figures of the boards (by board id).
    /// </summary>
    public Dictionary<int, BoardStat> Stats { get; set; } = [];

    /// <summary>
    /// Gets or sets the cultures of the boards (by board id), the native name of the culture.
    /// </summary>
    public Dictionary<int, string> Cultures { get; set; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="BoardsModel"/> class.
    /// </summary>
    public BoardsModel()
        : base("ADMIN_BOARDS", ForumPages.Admin_Boards)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_BOARDS", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        return !this.PageBoardContext.PageUser.UserFlags.IsHostAdmin
            ? this.Get<ILinkBuilder>().AccessDenied()
            : await this.BindDataAsync();
    }

    /// <summary>
    /// Deletes a board (only an other board than the current one).
    /// </summary>
    /// <param name="id">The board id.</param>
    /// <param name="confirmName">The name of the board typed in by the user.</param>
    public async Task<IActionResult> OnPostDeleteAsync(int id, string confirmName)
    {
        var result = await this.Get<IBoardAdminService>().DeleteAsync(this.Get<ICurrentForumUser>(), id, confirmName);

        if (result.Failure == ServiceFailure.AccessDenied)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (result.Failure == ServiceFailure.NotFound)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Boards);
        }

        if (!result.Succeeded)
        {
            return this.PageBoardContext.SessionNotify(
                this.Localization.GetErrorText(result.Error),
                result.Severity,
                ForumPages.Admin_Boards);
        }

        return this.PageBoardContext.SessionNotify(
            // the notification shows the message as html
            this.GetTextFormatted("BOARD_DELETED", WebUtility.HtmlEncode(result.Value)),
            MessageTypes.success,
            ForumPages.Admin_Boards);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task<IActionResult> BindDataAsync()
    {
        var result = await this.Get<IBoardAdminService>().ListAsync(this.Get<ICurrentForumUser>());

        if (!result.Succeeded)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.List = result.Value.Boards;
        this.Stats = result.Value.Stats;
        this.Cultures = result.Value.Cultures;

        return this.Page();
    }
}
