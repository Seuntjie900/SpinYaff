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

using Microsoft.AspNetCore.Mvc.Filters;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The Admin Edit Achievement page.
/// </summary>
public class EditAchievementModel : AdminPage
{
    /// <summary>
    /// The highest goal and the most points.
    /// </summary>
    public const int MaxValue = SaveAchievementCommand.MaxValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="EditAchievementModel"/> class.
    /// </summary>
    public EditAchievementModel()
        : base("ADMIN_EDITACHIEVEMENT", ForumPages.Admin_EditAchievement)
    {
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditAchievementInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the number of the users that have unlocked the achievement.
    /// </summary>
    public int UserCount { get; set; }

    /// <summary>
    /// Gets the types (value, name).
    /// </summary>
    public List<(int Value, string Name)> Types =>
    [
        .. Enum.GetValues<AchievementType>().Select(
            t => ((int)t, this.Get<IAchievementService>().GetTypeName(t)))
    ];

    /// <summary>
    /// Gets the rarities (value, name, class).
    /// </summary>
    public List<(int Value, string Name, string Class)> Rarities =>
    [
        .. Enum.GetValues<AchievementRarity>().Select(
            r => ((int)r, this.Get<IAchievementService>().GetRarityName(r), $"rarity-{r.ToString().ToLowerInvariant()}"))
    ];

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        // administration index
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_ACHIEVEMENTS", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Achievements));

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITACHIEVEMENT", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Only the achievements of the board can be edited.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        var id = context.HandlerArguments.TryGetValue("achievementId", out var argument) && argument is int argumentId
                     ? argumentId
                     : this.Input?.Id;

        if (id is not (null or 0)
            && !this.Get<IAchievementAdminService>().IsBoardAchievement(this.Get<ICurrentForumUser>(), id.Value))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Shows a new or an existing achievement.
    /// </summary>
    /// <param name="achievementId">The achievement id (none for a new achievement).</param>
    public async Task OnGetAsync(int? achievementId = null)
    {
        this.Input = new EditAchievementInputModel();

        if (!achievementId.HasValue)
        {
            return;
        }

        var admin = this.Get<ICurrentForumUser>();

        var achievement = this.Get<IAchievementAdminService>().Get(admin, achievementId.Value);

        if (achievement is null)
        {
            return;
        }

        var service = this.Get<IAchievementService>();

        this.Input.Id = achievement.ID;
        this.Input.Name = service.GetName(achievement);
        this.Input.Description = service.GetDescription(achievement);
        this.Input.Icon = achievement.Icon;
        this.Input.Type = achievement.Type;
        this.Input.Threshold = achievement.Threshold;
        this.Input.HasExtraGoal = achievement.HasExtraGoal;
        this.Input.ExtraType = achievement.ExtraType ?? (int)AchievementType.ReactionsReceived;
        this.Input.ExtraThreshold = achievement.ExtraThreshold ?? 1;
        this.Input.Points = achievement.Points;
        this.Input.Rarity = achievement.Rarity;
        this.Input.IsActive = achievement.IsActive;

        this.UserCount = await this.Get<IAchievementAdminService>().GetUserCountAsync(admin, achievement.ID);
    }

    /// <summary>
    /// Saves the achievement.
    /// </summary>
    /// <returns>The achievements page, or the page again with a message.</returns>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // a name of spaces is no name (the form shows the values without the spaces around them)
        this.Input.Name = this.Input.Name?.Trim();
        this.Input.Description = this.Input.Description?.Trim();

        var admin = this.Get<ICurrentForumUser>();

        var result = await this.Get<IAchievementAdminService>().SaveAsync(
            admin,
            new SaveAchievementCommand(
                this.Input.Id,
                this.Input.Name,
                this.Input.Description,
                this.Input.Icon,
                this.Input.Type,
                this.Input.Threshold,
                this.Input.HasExtraGoal,
                this.Input.ExtraType,
                this.Input.ExtraThreshold,
                this.Input.Points,
                this.Input.Rarity,
                this.Input.IsActive));

        if (result.Failure == ServiceFailure.AccessDenied)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (!result.Succeeded)
        {
            // an unknown icon is replaced by the default icon
            if (result.Error.Tag == "MSG_ICON")
            {
                this.Input.Icon = AchievementIcons.Default;
            }

            if (this.Input.Id > 0)
            {
                this.UserCount = await this.Get<IAchievementAdminService>().GetUserCountAsync(admin, this.Input.Id);
            }

            return this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        this.PageBoardContext.SessionNotify(
            this.GetTextFormatted("MSG_SAVED", this.HtmlEncode(result.Value)),
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Achievements);
    }
}
