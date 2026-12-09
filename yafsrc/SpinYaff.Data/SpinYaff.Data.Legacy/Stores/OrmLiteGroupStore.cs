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

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The OrmLite implementation of <see cref="IGroupStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteGroupStore : IGroupStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<Group> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteGroupStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteGroupStore(IRepository<Group> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public IList<Group> List(int? groupId = null, int? boardId = null)
    {
        return groupId.HasValue
            ? repository.Get(g => g.BoardID == boardId && g.ID == groupId.Value)
            : [.. repository.Get(g => g.BoardID == boardId).OrderBy(o => o.SortOrder)];
    }

    /// <inheritdoc />
    public List<GroupMember> Member(int boardId, int userId)
    {
        return repository.DbAccess.Execute(
            db =>
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<Group>();

                expression.LeftJoin<UserGroup>((g, u) => u.UserID == userId && u.GroupID == g.ID)
                    .Where(g => g.BoardID == boardId).OrderBy<Group>(a => a.Name).Select<Group, UserGroup>(
                        (g, u) => new { GroupID = g.ID, g.Name, u.UserID });

                return db.Connection.Select<GroupMember>(expression);
            });
    }

    /// <inheritdoc />
    public async Task<int> SaveAsync(int? groupId, int boardId, string name, GroupFlags flags, int accessMaskId, string style, short sortOrder, string description, int signatureChars, string signatureBBCodes, int userAlbums, int userAlbumImages)
    {
        // a removed style has to be removed from the users too
        var oldStyle = groupId.HasValue ? (await repository.GetByIdAsync(groupId.Value))?.Style : null;

        if (groupId.HasValue)
        {
            await repository.UpdateOnlyAsync(
                () => new Group
                {
                    Name = name,
                    Flags = flags.BitValue,
                    Style = style,
                    SortOrder = sortOrder,
                    Description = description,
                    UsrSigChars = signatureChars,
                    UsrSigBBCodes = signatureBBCodes,
                    UsrAlbums = userAlbums,
                    UsrAlbumImages = userAlbumImages
                },
                g => g.ID == groupId.Value && g.BoardID == boardId);
        }
        else
        {
            groupId = await repository.InsertAsync(
                new Group
                {
                    Name = name,
                    BoardID = boardId,
                    Flags = flags.BitValue,
                    Style = style,
                    SortOrder = sortOrder,
                    Description = description,
                    UsrSigChars = signatureChars,
                    UsrSigBBCodes = signatureBBCodes,
                    UsrAlbums = userAlbums,
                    UsrAlbumImages = userAlbumImages
                });

            await BoardContext.Current.GetRepository<ForumAccess>().InitialAssignGroupAsync(groupId.Value, accessMaskId);
        }

        if (style.IsSet() || oldStyle.IsSet())
        {
            // -- group styles override rank styles
            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateUserStylesEvent(boardId));
        }

        return groupId.Value;
    }
}
