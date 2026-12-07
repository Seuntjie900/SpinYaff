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

namespace YAF.Core.Data.OrmLite;

using System.Threading.Tasks;

using YAF.Core.Model;
using YAF.Types.Interfaces.Data.Stores;
using YAF.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IAccessMaskStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteAccessMaskStore : IAccessMaskStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<AccessMask> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteAccessMaskStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteAccessMaskStore(IRepository<AccessMask> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public int GetDefaultForumAccessMaskId(int defaultMaskId, int? boardId = null)
    {
        var masks = repository.GetByBoardId(boardId);

        if (masks.Any(m => m.ID == defaultMaskId))
        {
            return defaultMaskId;
        }

        return masks.Where(m => !new AccessFlags(m.Flags).ModeratorAccess)
                   .OrderByDescending(m => System.Numerics.BitOperations.PopCount((uint)m.Flags))
                   .Select(m => m.ID)
                   .FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task SaveAsync(int? accessMaskId, string name, AccessFlags flags, short sortOrder, int? boardId = null)
    {
        // an id of another board is not changed
        var saveBoardId = boardId ?? repository.BoardID;

        if (accessMaskId is > 0 && !await repository.ExistsAsync(x => x.ID == accessMaskId && x.BoardID == saveBoardId))
        {
            return;
        }

        await repository.UpsertAsync(
            new AccessMask
            {
                BoardID = saveBoardId,
                ID = accessMaskId ?? 0,
                Name = name,
                Flags = flags.BitValue,
                SortOrder = sortOrder
            });
    }
}
