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

namespace SpinYaff.Types.Interfaces.Services;

using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The achievements of the board (the Achievements and EditAchievement admin pages).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the achievements of the board of
/// the actor.
/// </remarks>
public interface IAchievementAdminService
{
    /// <summary>
    /// Gets the current achievements of the board (not the cached list) with the number of their users.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The achievements.</returns>
    AchievementList List(IForumActor admin);

    /// <summary>
    /// Gets whether the achievement belongs to the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="achievementId">The achievement.</param>
    /// <returns>True for an achievement of the board.</returns>
    bool IsBoardAchievement(IForumActor admin, int achievementId);

    /// <summary>
    /// Gets an achievement of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="achievementId">The achievement.</param>
    /// <returns>The achievement, or null.</returns>
    Achievement Get(IForumActor admin, int achievementId);

    /// <summary>
    /// Gets the number of users that have an achievement of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="achievementId">The achievement.</param>
    /// <returns>The number of users.</returns>
    Task<int> GetUserCountAsync(IForumActor admin, int achievementId);

    /// <summary>
    /// Saves an achievement.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="command">The command.</param>
    /// <returns>The name of the achievement, or <c>ADMIN_EDITACHIEVEMENT</c> <c>MSG_NAME</c>, <c>MSG_ICON</c>,
    /// <c>MSG_TYPE</c>, <c>MSG_SAME_TYPE</c>, <c>MSG_GOAL</c>, <c>MSG_POINTS</c> or <c>MSG_RARITY</c>.</returns>
    Task<ServiceResult<string>> SaveAsync(IForumActor admin, SaveAchievementCommand command);

    /// <summary>
    /// Deletes an achievement of the board with the awards and their activities.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="achievementId">The achievement.</param>
    /// <returns>The name of the achievement, or not found.</returns>
    Task<ServiceResult<string>> DeleteAsync(IForumActor admin, int achievementId);

    /// <summary>
    /// Checks the achievements of all users of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The number of new awards, or <c>ADMIN_ACHIEVEMENTS</c> <c>MSG_DISABLED</c>.</returns>
    Task<ServiceResult<int>> CheckAllAsync(IForumActor admin);
}
