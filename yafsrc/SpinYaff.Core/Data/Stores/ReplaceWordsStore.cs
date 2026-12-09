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

namespace SpinYaff.Core.Data.Stores;

using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The implementation of <see cref="IReplaceWordsStore"/> over the generic operations of the repository (the bodies of the former repository extensions).
/// </summary>
internal class ReplaceWordsStore : IReplaceWordsStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<ReplaceWords> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReplaceWordsStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public ReplaceWordsStore(IRepository<ReplaceWords> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public async Task<bool> SaveAsync(int? replaceWordId, string badWord, string goodWord, int? boardId = null)
    {
        // an id of another board is not changed
        var saveBoardId = boardId ?? repository.BoardID;

        if (replaceWordId is > 0 && !await repository.ExistsAsync(x => x.ID == replaceWordId && x.BoardID == saveBoardId))
        {
            return true;
        }

        // the bad word of another entry (also when an entry is changed to it)
        if (await repository.ExistsAsync(x => x.BoardID == saveBoardId && x.BadWord == badWord && x.ID != (replaceWordId ?? 0)))
        {
            return false;
        }

        await repository.UpsertAsync(
            new ReplaceWords
            {
                BoardID = saveBoardId,
                ID = replaceWordId ?? 0,
                BadWord = badWord,
                GoodWord = goodWord
            });

        return true;
    }
}
