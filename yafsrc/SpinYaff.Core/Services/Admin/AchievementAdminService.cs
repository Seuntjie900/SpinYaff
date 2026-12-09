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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The achievements of the board (moved from the Achievements and EditAchievement pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class AchievementAdminService : IAchievementAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AchievementAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public AchievementAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public AchievementList List(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // not the cached list, the page shows the current state
        this.Get<IAchievementService>().ClearBoardCache(admin.BoardId);

        var achievements = this.Get<IAchievementService>().GetBoardAchievements(admin.BoardId);

        return new AchievementList(
            achievements,
            this.GetRepository<UserAchievement>().CountUsers([.. achievements.Select(a => a.ID)]));
    }

    /// <inheritdoc />
    public bool IsBoardAchievement(IForumActor admin, int achievementId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Achievement>().Exists(x => x.ID == achievementId && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public Achievement Get(IForumActor admin, int achievementId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var achievement = this.GetRepository<Achievement>().GetById(achievementId);

        return achievement?.BoardID == admin.BoardId ? achievement : null;
    }

    /// <inheritdoc />
    public async Task<int> GetUserCountAsync(IForumActor admin, int achievementId)
    {
        return this.IsBoardAchievement(admin, achievementId)
                   ? (int)await this.GetRepository<UserAchievement>().CountAsync(u => u.AchievementID == achievementId)
                   : 0;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> SaveAsync(IForumActor admin, SaveAchievementCommand command)
    {
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(command);

        // a name of spaces is no name
        var name = command.Name?.Trim();
        var description = command.Description?.Trim();

        var message = Validate(command, name);

        if (message != null)
        {
            return ServiceResult<string>.From(ServiceResult.Fail("ADMIN_EDITACHIEVEMENT", message));
        }

        Achievement achievement;

        if (command.Id > 0)
        {
            achievement = await this.GetRepository<Achievement>().GetByIdAsync(command.Id);

            // an achievement of another board is not changed
            if (achievement?.BoardID != admin.BoardId)
            {
                return ServiceResult<string>.From(ServiceResult.AccessDenied());
            }
        }
        else
        {
            achievement = new Achievement { BoardID = admin.BoardId };
        }

        var localization = this.Get<ILocalization>();

        // a default achievement keeps the texts of the language files (shown in the language of the user) until
        // the administrator changes them
        var defaultName = achievement.TextKey.IsSet()
                              ? localization.GetText("ACHIEVEMENT_DEFAULTS", $"{achievement.TextKey}_NAME")
                              : null;
        var defaultDescription = achievement.TextKey.IsSet()
                                     ? localization.GetText("ACHIEVEMENT_DEFAULTS", $"{achievement.TextKey}_DESC")
                                     : null;

        achievement.Name = name == defaultName ? null : name;
        achievement.Description = description.IsNotSet() || description == defaultDescription ? null : description;

        achievement.Icon = command.Icon;
        achievement.Type = command.Type;
        achievement.Threshold = command.Threshold;
        achievement.ExtraType = command.HasExtraGoal ? command.ExtraType : null;
        achievement.ExtraThreshold = command.HasExtraGoal ? command.ExtraThreshold : null;
        achievement.Points = command.Points;
        achievement.Rarity = command.Rarity;
        achievement.IsActive = command.IsActive;

        if (achievement.ID > 0)
        {
            await this.GetRepository<Achievement>().UpdateAsync(achievement);
        }
        else
        {
            await this.GetRepository<Achievement>().InsertAsync(achievement);
        }

        var service = this.Get<IAchievementService>();

        service.ClearBoardCache(admin.BoardId);

        return ServiceResult.Ok(service.GetName(achievement));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> DeleteAsync(IForumActor admin, int achievementId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only achievements of the board
        var achievement = await this.GetRepository<Achievement>().GetSingleAsync(
                              a => a.ID == achievementId && a.BoardID == admin.BoardId);

        if (achievement is null)
        {
            return ServiceResult<string>.From(ServiceResult.NotFound());
        }

        var users = (await this.GetRepository<UserAchievement>().GetAsync(u => u.AchievementID == achievementId))
            .Select(u => u.UserID).ToList();

        await this.GetRepository<UserAchievement>().DeleteAsync(u => u.AchievementID == achievementId);
        await this.GetRepository<Activity>().DeleteAsync(a => a.AchievementID == achievementId);
        await this.GetRepository<Achievement>().DeleteAsync(a => a.ID == achievementId);

        var service = this.Get<IAchievementService>();

        service.ClearBoardCache(admin.BoardId);
        users.ForEach(service.ClearUserCache);

        return ServiceResult.Ok(service.GetName(achievement));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> CheckAllAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (!this.Get<BoardSettings>().EnableAchievements)
        {
            return ServiceResult<int>.From(ServiceResult.Fail("ADMIN_ACHIEVEMENTS", "MSG_DISABLED"));
        }

        return ServiceResult.Ok(await this.Get<IAchievementService>().CheckBoardAsync(admin.BoardId));
    }

    /// <summary>
    /// Validates the achievement.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="name">The trimmed name.</param>
    /// <returns>The tag of the message, or null.</returns>
    private static string Validate(SaveAchievementCommand command, string name)
    {
        if (name.IsNotSet())
        {
            return "MSG_NAME";
        }

        if (!AchievementIcons.IsValid(command.Icon))
        {
            return "MSG_ICON";
        }

        if (!Enum.IsDefined(typeof(AchievementType), command.Type)
            || command.HasExtraGoal && !Enum.IsDefined(typeof(AchievementType), command.ExtraType))
        {
            return "MSG_TYPE";
        }

        if (command.HasExtraGoal && command.ExtraType == command.Type)
        {
            return "MSG_SAME_TYPE";
        }

        if (command.Threshold is < 1 or > SaveAchievementCommand.MaxValue
            || command.HasExtraGoal && command.ExtraThreshold is < 1 or > SaveAchievementCommand.MaxValue)
        {
            return "MSG_GOAL";
        }

        if (command.Points is < 0 or > SaveAchievementCommand.MaxValue)
        {
            return "MSG_POINTS";
        }

        return !Enum.IsDefined(typeof(AchievementRarity), command.Rarity) ? "MSG_RARITY" : null;
    }
}
