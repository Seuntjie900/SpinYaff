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

namespace SpinYaff.Core.Services.Queries;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Configuration;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The statistics of a board (moved from the board statistics and active users views).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class BoardStatisticsService : IBoardStatisticsService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BoardStatisticsService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public BoardStatisticsService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public Task<BoardStat> GetPostStatsAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.Get<IDataCache>().GetOrSetAsync(
            Constants.Cache.BoardStats,
            () => this.GetRepository<Board>().PostStatsAsync(actor.BoardId, true),
            TimeSpan.FromMinutes(this.Get<BoardSettings>().ForumStatisticsCacheTimeout));
    }

    /// <inheritdoc />
    public Task<List<User>> GetLatestUsersAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.Get<IDataCache>().GetOrSetAsync(
            Constants.Cache.BoardUserStats,
            () => this.GetRepository<User>().LatestAsync(actor.BoardId),
            TimeSpan.FromMinutes(this.Get<BoardSettings>().BoardUserStatsCacheTimeout));
    }

    /// <inheritdoc />
    public Task<long> GetMemberCountAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.Get<IDataCache>().GetOrSetAsync(
            Constants.Cache.BoardMembers,
            () => this.GetRepository<User>().BoardMembersAsync(actor.BoardId),
            TimeSpan.FromMinutes(this.Get<BoardSettings>().BoardUserStatsCacheTimeout));
    }

    /// <inheritdoc />
    public (int ActiveUsers, int ActiveMembers, int ActiveGuests, int ActiveHidden) GetActiveStats(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Active>().Stats(actor.BoardId);
    }

    /// <inheritdoc />
    public Task<List<ActiveUser>> GetRecentVisitorsAsync()
    {
        return this.Get<IDataCache>().GetOrSetAsync(
            Constants.Cache.VisitorsInTheLast30Days,
            () => this.GetRepository<User>().GetRecentUsersAsync(),
            TimeSpan.FromMinutes(this.Get<BoardSettings>().ForumStatisticsCacheTimeout));
    }

    /// <inheritdoc />
    public Task<List<LastActive>> GetMostActiveUsersAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.Get<IDataCache>().GetOrSetAsync(
            Constants.Cache.MostActiveUsers,
            () => this.GetRepository<User>().LastActiveAsync(
                actor.BoardId,
                this.Get<IAspNetUsersHelper>().GuestUser(actor.BoardId).ID,
                DateTime.UtcNow.AddDays(-7),
                10),
            TimeSpan.FromMinutes(5));
    }
}
