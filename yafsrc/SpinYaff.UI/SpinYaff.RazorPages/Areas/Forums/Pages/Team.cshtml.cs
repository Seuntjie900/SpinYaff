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

using System.Linq;
using System.Threading.Tasks;

namespace SpinYaff.Pages;

using System.Collections.Generic;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The Team Page
/// </summary>
public class TeamModel : ForumPage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "TeamModel" /> class.
    /// </summary>
    public TeamModel()
        : base("TEAM", ForumPages.Team)
    {
    }

    /// <summary>
    /// Gets or sets the admins.
    /// </summary>
    [BindProperty]
    public List<User> Admins { get; set; }

    /// <summary>
    ///   Gets or sets the Moderators List
    /// </summary>
    [BindProperty]
    public List<SimpleModerator> CompleteMods { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.GetText("TEAM", "TITLE"), string.Empty);
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        if (!this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.ShowTeamTo))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Go to Selected Forum, if one is Selected
    /// </summary>
    public async Task<IActionResult> OnPostAsync()
    {
        // the post shows the team as well
        if (!this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.ShowTeamTo))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var item = this.CompleteMods?.Find(x => x.SelectedForumId.IsSet());

        // the id is sent by the client: only a forum the user can read (its name is in the link)
        if (item != null && int.TryParse(item.SelectedForumId, out var forumId))
        {
            var forum = await this.Get<IMemberQueryService>().GetReadableForumAsync(this.Get<ICurrentForumUser>(), forumId);

            if (forum != null)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Topics, new { f = forumId, name = forum.Name });
            }
        }

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// The bind data.
    /// </summary>
    private async Task BindDataAsync()
    {
        this.Admins = await this.GetAdminsAsync();

        this.CompleteMods = await this.GetModeratorsAsync();
    }

    /// <summary>
    /// Get all Admins.
    /// </summary>
    /// <returns>
    /// Moderators List
    /// </returns>
    private Task<List<User>> GetAdminsAsync()
    {
        // disabled or not approved accounts are not shown in the team
        return this.Get<IMemberQueryService>().GetTeamAdminsAsync();
    }

    /// <summary>
    /// Get all Moderators Without Groups.
    /// </summary>
    /// <returns>
    /// Moderators List
    /// </returns>
    private Task<List<SimpleModerator>> GetModeratorsAsync()
    {
        // only the forums the user can read (the names of hidden forums are not shown)
        return this.Get<IMemberQueryService>().GetTeamModeratorsAsync(this.Get<ICurrentForumUser>());
    }
}