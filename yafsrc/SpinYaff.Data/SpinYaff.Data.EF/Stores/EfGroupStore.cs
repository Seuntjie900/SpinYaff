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

namespace SpinYaff.Data.EF.Stores;

using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The EF implementation of <see cref="IGroupStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfGroupStore(IRepository<Group> repository, IYafDbContextFactory factory) : IGroupStore
{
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
        using var context = factory.CreateDbContext();

        return
        [
            .. from g in context.Set<Group>()
               join u in context.Set<UserGroup>().Where(u => u.UserID == userId) on g.ID equals u.GroupID into members
               from u in members.DefaultIfEmpty()
               where g.BoardID == boardId
               orderby g.Name
               select new GroupMember { GroupID = g.ID, Name = g.Name, UserID = u == null ? null : u.UserID }
        ];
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
