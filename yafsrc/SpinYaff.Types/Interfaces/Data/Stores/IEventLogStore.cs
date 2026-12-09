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
/// The data operations of <see cref="EventLog"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IEventLogStore
{
    /// <summary>
    /// Gets the Event Log (Paged)
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="maxRows">
    /// The max rows.
    /// </param>
    /// <param name="maxDays">
    /// The max days.
    /// </param>
    /// <param name="pageIndex">
    /// The page index.
    /// </param>
    /// <param name="pageSize">
    /// The page size.
    /// </param>
    /// <param name="sinceDate">
    /// The since date.
    /// </param>
    /// <param name="toDate">
    /// The to date.
    /// </param>
    /// <param name="eventType">
    /// The event Type.
    /// </param>
    /// <param name="spamOnly">
    /// The spam Only.
    /// </param>
    /// <returns>
    /// Returns a Paged List of the Event Log
    /// </returns>
    List<PagedEventLog> ListPaged(int? boardId, int maxRows, int maxDays, int pageIndex, int pageSize, DateTime sinceDate, DateTime toDate, int? eventType, bool spamOnly = false);

    /// <summary>
    /// Counts the log entries of a board in a period by their type (like they are listed in the event log).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="sinceDate">The since date.</param>
    /// <param name="toDate">The to date.</param>
    /// <returns>The number of the entries of each type.</returns>
    Dictionary<int, int> CountByType(int boardId, DateTime sinceDate, DateTime toDate);

    /// <summary>
    /// Deletes log entries of a board: the entries written on the board and the entries without a board of
    /// its users. The entries without a board and without a user are listed for every board, only a host
    /// admin deletes them (an admin of one board deleted them for all boards).
    /// </summary>
    /// <param name="boardId">The board.</param>
    /// <param name="id">Only this entry (null: all entries of the board).</param>
    /// <param name="spamOnly">Only the spam entries (the spam log).</param>
    /// <param name="includeGlobal">Also the entries without a board and without a user (host admin).</param>
    /// <returns>The number of deleted entries.</returns>
    Task<int> DeleteBoardEntriesAsync(int boardId, int? id = null, bool spamOnly = false, bool includeGlobal = false);

    /// <summary>
    /// Delete Old Entries
    /// </summary>
    /// <param name="maxRows">
    /// The max rows.
    /// </param>
    /// <param name="maxDays">
    /// The max days.
    /// </param>
    void DeleteOld(int maxRows, int maxDays);
}
