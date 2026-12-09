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

namespace SpinYaff.Core.Model;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Data;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
///     The board repository extensions.
/// </summary>
public static class BoardRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<Board> repository)
    {
        /// <summary>
        /// Creates the new Board.
        /// </summary>
        /// <param name="boardName">
        /// The board name.
        /// </param>
        /// <param name="boardDescription">
        /// Description of the board.
        /// </param>
        /// <param name="boardEmail">
        /// The board Email.
        /// </param>
        /// <param name="culture">
        /// The culture.
        /// </param>
        /// <param name="languageFile">
        /// The language file.
        /// </param>
        /// <param name="userName">
        /// The username.
        /// </param>
        /// <param name="userEmail">
        /// The user email.
        /// </param>
        /// <param name="userKey">
        /// The user key.
        /// </param>
        /// <param name="isHostAdmin">
        /// The is host admin.
        /// </param>
        /// <param name="rolePrefix">
        /// The role prefix.
        /// </param>
        /// <returns>
        /// The <see cref="int"/>.
        /// </returns>
        public Task<int> CreateAsync(string boardName, string boardDescription, string boardEmail, string culture, string languageFile, string userName, string userEmail, string userKey, bool isHostAdmin, string rolePrefix)
        {
            return repository.Stores.Get<IBoardStore>().CreateAsync(boardName, boardDescription, boardEmail, culture, languageFile, userName, userEmail, userKey, isHostAdmin, rolePrefix);
        }

        /// <summary>
        /// Gets the post stats.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="showNoCountPosts">
        /// The show no count posts.
        /// </param>
        /// <returns>
        /// The <see cref="BoardStat"/>.
        /// </returns>
        public Task<BoardStat> PostStatsAsync(int boardId, bool showNoCountPosts)
        {
            return repository.Stores.Get<IBoardStore>().PostStatsAsync(boardId, showNoCountPosts);
        }

        /// <summary>
        /// Save Board Settings (Name, Culture and Language File)
        /// </summary>
        /// <param name="boardId">The board id.</param>
        /// <param name="name">The name.</param>
        /// <param name="description">Description of the board.</param>
        /// <param name="languageFile">The language file.</param>
        /// <param name="culture">The culture.</param>
        public void Save(int boardId, string name, string description, string languageFile, string culture)
        {
            repository.Stores.Get<IBoardStore>().Save(boardId, name, description, languageFile, culture);
        }

        /// <summary>
        /// The stats.
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <returns>
        /// The <see cref="BoardStat"/>.
        /// </returns>
        public Task<BoardStat> StatsAsync(int boardId)
        {
            return repository.Stores.Get<IBoardStore>().StatsAsync(boardId);
        }

        /// <summary>
        /// The delete board.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        public Task DeleteBoardAsync(int boardId)
        {
            return repository.Stores.Get<IBoardStore>().DeleteBoardAsync(boardId);
        }

        /// <summary>
        /// Gets all existing board ids.
        /// </summary>
        /// <returns>System.Threading.Tasks.Task&lt;System.Collections.Generic.List&lt;System.Int32&gt;&gt;.</returns>
        public Task<List<int>> GetAllBoardIdsAsync()
        {
            return repository.Stores.Get<IBoardStore>().GetAllBoardIdsAsync();
        }
    }
}