/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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

namespace SpinYaff.Pages.Moderate;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// Base root control for moderating, linking to other moderating controls/pages.
/// </summary>
public class ModerateModel : ModerateForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ModerateModel"/> class.
    /// </summary>
    public ModerateModel()
        : base("MODERATE_DEFAULT", ForumPages.Moderate_Moderate)
    {
    }

    /// <summary>
    /// Gets or sets the categories.
    /// </summary>
    public List<Category> Categories { get; set; }

    /// <summary>
    /// Gets or sets the forums.
    /// </summary>
    public List<ModerateForum> Forums { get; set; }

    /// <summary>
    /// Gets or sets the number of the open appeals the moderator can decide.
    /// </summary>
    public int Appeals { get; set; }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        // moderation index
        this.PageBoardContext.PageLinks.AddLink(this.GetText("MODERATE_DEFAULT", "MODERATEINDEX_TITLE"));
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        // bind data
        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Bind data for this control.
    /// </summary>
    private async Task BindDataAsync()
    {
        (this.Categories, this.Forums) = await this.Get<IModerationService>().GetOverviewAsync(this.Get<ICurrentForumUser>());

        this.Appeals = (await this.Get<IModerationLog>().GetDecidableAppealsAsync(this.Get<ICurrentForumUser>())).Actions.Count;
    }
}