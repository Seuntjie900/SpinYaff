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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The ranks of the board (moved from the Ranks and EditRank pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class RankAdminService : IRankAdminService, IHaveServiceLocator
{
    /// <summary>
    /// The page of the texts of the rank editor.
    /// </summary>
    private const string EditRankPage = "ADMIN_EDITRANK";

    /// <summary>
    /// Initializes a new instance of the <see cref="RankAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public RankAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<RankList> ListAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var ranks = await this.GetRepository<Rank>().GetByBoardIdAsync(admin.BoardId);

        var users = this.GetRepository<User>();
        var userCounts = new Dictionary<int, int>();

        foreach (var rankId in ranks.Select(rank => rank.ID))
        {
            userCounts[rankId] = (int)await users.CountAsync(u => u.RankID == rankId);
        }

        return new RankList(ranks, userCounts);
    }

    /// <inheritdoc />
    public bool IsBoardRank(IForumActor admin, int rankId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Rank>().Exists(x => x.ID == rankId && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public Rank Get(IForumActor admin, int rankId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var rank = this.GetRepository<Rank>().GetById(rankId);

        return rank?.BoardID == admin.BoardId ? rank : null;
    }

    /// <inheritdoc />
    public string GetOtherStartRankName(IForumActor admin, int rankId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Rank>()
            .Get(x => x.BoardID == admin.BoardId && (x.Flags & 1) == 1 && x.ID != rankId)
            .Select(x => x.Name).FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SaveAsync(IForumActor admin, SaveRankCommand command)
    {
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(command);

        // the name is saved without the spaces around it, a name of spaces is no name
        var name = command.Name?.Trim();

        if (name.IsNotSet())
        {
            return ServiceResult.Fail(EditRankPage, "NEED_NAME");
        }

        var rankId = command.Id;

        // the name must be unique in the board (also when a rank is renamed), the database refuses a second one
        if (await this.GetRepository<Rank>().ExistsAsync(
                r => r.BoardID == admin.BoardId && r.Name == name && r.ID != (rankId ?? 0)))
        {
            return ServiceResult.Fail(EditRankPage, "MSG_RANK_EXISTS");
        }

        // the start rank keeps the flag, the new users need a start rank (another rank can be marked as start rank)
        if (!command.IsStart && rankId.HasValue
            && await this.GetRepository<Rank>().ExistsAsync(r => r.ID == rankId.Value && (r.Flags & 1) == 1))
        {
            return ServiceResult.Fail(EditRankPage, "MSG_START_RANK");
        }

        await this.GetRepository<Rank>().SaveAsync(
            rankId,
            admin.BoardId,
            name,
            new RankFlags { IsStart = command.IsStart, IsLadder = command.IsLadder },
            command.MinPosts,
            command.Style,
            command.SortOrder,
            command.Description,
            command.SignatureChars,
            command.SignatureBBCodes,
            command.Albums,
            command.AlbumImages);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAsync(IForumActor admin, int rankId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // a rank that users have can't be deleted (the users reference it)
        if (await this.GetRepository<User>().ExistsAsync(u => u.RankID == rankId))
        {
            return ServiceResult.Fail("ADMIN_RANKS", "MSG_NOT_DELETE");
        }

        // the start rank of the new users (without it nobody can register)
        if (await this.GetRepository<Rank>().ExistsAsync(r => r.ID == rankId && (r.Flags & 1) == 1))
        {
            return ServiceResult.Fail("ADMIN_RANKS", "MSG_START_RANK");
        }

        await this.GetRepository<Rank>().DeleteAsync(x => x.ID == rankId && x.BoardID == admin.BoardId);

        return ServiceResult.Ok();
    }
}
