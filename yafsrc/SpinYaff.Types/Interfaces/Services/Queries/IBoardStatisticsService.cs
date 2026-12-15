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

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The statistics of a board (the statistics and the active users at the bottom of the forum index). The values are
/// cached as long as the board settings say.
/// </summary>
public interface IBoardStatisticsService
{
    /// <summary>
    /// Gets the post statistics of the board of the actor (posts, topics, forums, the last post).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The statistics.</returns>
    Task<BoardStat> GetPostStatsAsync(IForumActor actor);

    /// <summary>
    /// Gets the latest members of the board of the actor.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The users.</returns>
    Task<List<User>> GetLatestUsersAsync(IForumActor actor);

    /// <summary>
    /// Gets the number of members of the board of the actor.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The number of members.</returns>
    Task<long> GetMemberCountAsync(IForumActor actor);

    /// <summary>
    /// Gets the numbers of the active users of the board of the actor (not cached).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>All active users, the members, the guests and the hidden users.</returns>
    (int ActiveUsers, int ActiveMembers, int ActiveGuests, int ActiveHidden) GetActiveStats(IForumActor actor);

    /// <summary>
    /// Gets the users who visited the board in the last 30 days.
    /// </summary>
    /// <returns>The users.</returns>
    Task<List<ActiveUser>> GetRecentVisitorsAsync();

    /// <summary>
    /// Gets the 10 most active users of the board of the actor in the last 7 days (cached for 5 minutes).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The users.</returns>
    Task<List<LastActive>> GetMostActiveUsersAsync(IForumActor actor);

    /// <summary>
    /// Gets the posts of the board of the actor in the last days: the posts and new topics of every day and the ten
    /// forums with the most posts (approved and not deleted posts, cached for 10 minutes).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="days">The number of days, today included.</param>
    /// <returns>The posts.</returns>
    Task<PostActivity> GetPostActivityAsync(IForumActor actor, int days);
}
