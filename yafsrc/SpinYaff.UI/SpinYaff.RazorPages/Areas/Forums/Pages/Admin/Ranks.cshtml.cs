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

using System.Collections.Generic;
using System.Linq;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// Admin Ranks Page
/// </summary>
public class RanksModel : AdminPage
{
    /// <summary>
    /// Gets or sets the attachments.
    /// </summary>
    [BindProperty]
    public IList<Rank> List { get; set; }

    /// <summary>
    /// Gets or sets the ranks of the ladder (by their minimum posts, the users are promoted from one to the next).
    /// </summary>
    public List<Rank> LadderRanks { get; set; } = [];

    /// <summary>
    /// Gets or sets the ranks outside the ladder (by their priority).
    /// </summary>
    public List<Rank> OtherRanks { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of users of each rank.
    /// </summary>
    public Dictionary<int, int> UserCounts { get; set; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="RanksModel"/> class.
    /// </summary>
    public RanksModel()
        : base("ADMIN_RANKS", ForumPages.Admin_Ranks)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_RANKS", "TITLE"));
    }

    /// <summary>
    /// Gets the style of the rank name (the style can be set for each theme).
    /// </summary>
    /// <param name="rank">The rank.</param>
    /// <returns>Returns the style</returns>
    public string GetStyle(Rank rank)
    {
        return rank.Style.IsSet() ? this.Get<IStyleTransform>().Decode(rank.Style) : string.Empty;
    }

    /// <summary>
    /// Gets the number of users of the rank.
    /// </summary>
    /// <param name="rank">The rank.</param>
    /// <returns>Returns the number of users</returns>
    public int GetUserCount(Rank rank)
    {
        return this.UserCounts.TryGetValue(rank.ID, out var count) ? count : 0;
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public Task OnGetAsync()
    {
        return this.BindDataAsync();
    }

    /// <summary>
    /// Called when [post delete].
    /// </summary>
    /// <param name="id">The identifier.</param>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var result = await this.Get<IRankAdminService>().DeleteAsync(this.Get<ICurrentForumUser>(), id);

        await this.BindDataAsync();

        return result.Succeeded
                   ? this.Page()
                   : this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
    }

    /// <summary>
    /// The bind data.
    /// </summary>
    private async Task BindDataAsync()
    {
        var ranks = await this.Get<IRankAdminService>().ListAsync(this.Get<ICurrentForumUser>());

        this.List = ranks.Ranks;
        this.UserCounts = ranks.UserCounts;

        this.LadderRanks = [.. this.List.Where(r => r.RankFlags.IsLadder).OrderBy(r => r.MinPosts ?? 0).ThenBy(r => r.SortOrder)];
        this.OtherRanks = [.. this.List.Where(r => !r.RankFlags.IsLadder).OrderBy(r => r.SortOrder).ThenBy(r => r.Name)];
    }
}