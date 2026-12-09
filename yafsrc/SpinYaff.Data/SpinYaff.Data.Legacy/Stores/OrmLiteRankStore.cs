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

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IRankStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteRankStore : IRankStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<Rank> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteRankStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteRankStore(IRepository<Rank> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public async Task SaveAsync(int? rankId, int boardId, string name, RankFlags flags, int? minPosts, string style, short sortOrder, string description, int signatureChars, string signatureBBCodes, int userAlbums, int userAlbumImages)
    {
        minPosts = flags.IsLadder switch
        {
            false => null,
            true when !minPosts.HasValue => 0,
            _ => minPosts
        };

        // a removed style has to be removed from the users too
        var oldStyle = rankId.HasValue ? (await repository.GetByIdAsync(rankId.Value))?.Style : null;

        if (rankId.HasValue)
        {
            await repository.UpdateOnlyAsync(
                () => new Rank
                {
                    Name = name,
                    Flags = flags.BitValue,
                    MinPosts = minPosts,
                    Style = style,
                    SortOrder = sortOrder,
                    Description = description,
                    UsrSigChars = signatureChars,
                    UsrSigBBCodes = signatureBBCodes,
                    UsrAlbums = userAlbums,
                    UsrAlbumImages = userAlbumImages
                },
                g => g.ID == rankId.Value && g.BoardID == boardId);
        }
        else
        {
            rankId = await repository.InsertAsync(
                new Rank
                {
                    Name = name,
                    BoardID = boardId,
                    Flags = flags.BitValue,
                    MinPosts = minPosts,
                    Style = style,
                    SortOrder = sortOrder,
                    Description = description,
                    UsrSigChars = signatureChars,
                    UsrSigBBCodes = signatureBBCodes,
                    UsrAlbums = userAlbums,
                    UsrAlbumImages = userAlbumImages
                });
        }

        // the new users get one start rank, the other ranks of the board lose the flag
        if (flags.IsStart)
        {
            var startRanks = await repository.GetAsync(
                r => r.BoardID == boardId && (r.Flags & 1) == 1 && r.ID != rankId.Value);

            foreach (var startRank in startRanks)
            {
                var startRankFlags = startRank.Flags & ~1;

                await repository.UpdateOnlyAsync(() => new Rank { Flags = startRankFlags }, r => r.ID == startRank.ID);
            }
        }

        if (style.IsSet() || oldStyle.IsSet())
        {
            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateUserStylesEvent(boardId));
        }
    }

    /// <inheritdoc />
    public async Task<Tuple<User, Rank>> GetUserAndRankAsync(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

        expression.Join<Rank>((u, r) => r.ID == u.RankID).Where<User>(u => u.ID == userId);

        var results = await repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<User, Rank>(expression));

        return results.FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<string> GetRankStyleForUserAsync(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Rank>();

        expression.Join<User>((rank, user) => rank.ID == user.RankID)
            .Where<Rank, User>((rank, user) => rank.Style != null && user.ID == userId);

        var results = await repository.DbAccess.ExecuteAsync(db => db.SingleAsync(expression));

        return results?.Style;
    }
}
