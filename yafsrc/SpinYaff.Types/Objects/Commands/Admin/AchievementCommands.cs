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

namespace SpinYaff.Types.Objects.Commands.Admin;

using System.Collections.Generic;

using SpinYaff.Types.Models;

/// <summary>
/// Saves an achievement of the board.
/// </summary>
/// <param name="Id">The achievement, 0 for a new one.</param>
/// <param name="Name">The name.</param>
/// <param name="Description">The description.</param>
/// <param name="Icon">The icon.</param>
/// <param name="Type">The type of the goal.</param>
/// <param name="Threshold">The goal.</param>
/// <param name="HasExtraGoal">The achievement has a second goal.</param>
/// <param name="ExtraType">The type of the second goal.</param>
/// <param name="ExtraThreshold">The second goal.</param>
/// <param name="Points">The points.</param>
/// <param name="Rarity">The rarity.</param>
/// <param name="IsActive">The achievement is active.</param>
public record SaveAchievementCommand(
    int Id,
    string Name,
    string Description,
    string Icon,
    int Type,
    int Threshold,
    bool HasExtraGoal,
    int ExtraType,
    int ExtraThreshold,
    int Points,
    int Rarity,
    bool IsActive)
{
    /// <summary>
    /// The highest goal and number of points.
    /// </summary>
    public const int MaxValue = 1000000;
}

/// <summary>
/// The achievements of the board with the number of users that have them.
/// </summary>
/// <param name="Achievements">The achievements.</param>
/// <param name="UserCounts">The number of users of each achievement.</param>
public record AchievementList(List<Achievement> Achievements, Dictionary<int, int> UserCounts);
