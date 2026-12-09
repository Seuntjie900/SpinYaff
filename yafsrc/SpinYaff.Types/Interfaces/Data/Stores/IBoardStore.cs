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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The data operations of <see cref="Board"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IBoardStore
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
    Task<int> CreateAsync(string boardName, string boardDescription, string boardEmail, string culture, string languageFile, string userName, string userEmail, string userKey, bool isHostAdmin, string rolePrefix);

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
    Task<BoardStat> PostStatsAsync(int boardId, bool showNoCountPosts);

    /// <summary>
    /// Save Board Settings (Name, Culture and Language File)
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="name">The name.</param>
    /// <param name="description">Description of the board.</param>
    /// <param name="languageFile">The language file.</param>
    /// <param name="culture">The culture.</param>
    void Save(int boardId, string name, string description, string languageFile, string culture);

    /// <summary>
    /// The stats.
    /// </summary>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <returns>
    /// The <see cref="BoardStat"/>.
    /// </returns>
    Task<BoardStat> StatsAsync(int boardId);

    /// <summary>
    /// The delete board.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    Task DeleteBoardAsync(int boardId);

    /// <summary>
    /// Gets all existing board ids.
    /// </summary>
    /// <returns>System.Threading.Tasks.Task&lt;System.Collections.Generic.List&lt;System.Int32&gt;&gt;.</returns>
    Task<List<int>> GetAllBoardIdsAsync();
}
