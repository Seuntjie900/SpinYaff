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
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The data operations of <see cref="Active"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IActiveStore
{
    /// <summary>
    /// Lists the forum.
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    List<ActiveUser> ListForum(int forumId);

    /// <summary>
    /// Lists the topic.
    /// </summary>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    List<ActiveUser> ListTopic(int topicId);

    /// <summary>
    /// The list.
    /// </summary>
    /// <param name="showCrawlers">
    /// The show crawlers.
    /// </param>
    /// <param name="activeTime">
    /// The active time.
    /// </param>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    List<ActiveUser> List(bool showCrawlers, int activeTime, int? boardId = null);

    /// <summary>
    /// Lists the active user.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="showGuests">
    /// The show Guests.
    /// </param>
    /// <param name="showCrawlers">
    /// The show crawlers.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    /// <param name="guestsOnly">
    /// Only the guests (and crawlers when shown).
    /// </param>
    /// <param name="hiddenOnly">
    /// Only the hidden users ("hide me" of the active users).
    /// </param>
    /// <param name="hideHidden">
    /// Without the hidden users, the user who views the list sees the own session.
    /// </param>
    List<ActiveUser> ListUsersPaged(int userId, bool showGuests, bool showCrawlers, int pageIndex, int pageSize, bool guestsOnly = false, bool hiddenOnly = false, bool hideHidden = false);

    /// <summary>
    /// Gets the Active User Stats.
    /// </summary>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <returns>
    /// Returns the Active User Stats.
    /// </returns>
    (int ActiveUsers, int ActiveMembers, int ActiveGuests, int ActiveHidden) Stats(int boardId);
}
