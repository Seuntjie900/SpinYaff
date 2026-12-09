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
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
///     The event log repository extensions.
/// </summary>
public static class EventLogRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<EventLog> repository)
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
        public List<PagedEventLog> ListPaged(int? boardId, int maxRows, int maxDays, int pageIndex, int pageSize, DateTime sinceDate, DateTime toDate, int? eventType, bool spamOnly = false)
        {
            return repository.Stores.Get<IEventLogStore>().ListPaged(boardId, maxRows, maxDays, pageIndex, pageSize, sinceDate, toDate, eventType, spamOnly);
        }

        /// <summary>
        /// Counts the log entries of a board in a period by their type (like they are listed in the event log).
        /// </summary>
        /// <param name="boardId">The board id.</param>
        /// <param name="sinceDate">The since date.</param>
        /// <param name="toDate">The to date.</param>
        /// <returns>The number of the entries of each type.</returns>
        public Dictionary<int, int> CountByType(int boardId, DateTime sinceDate, DateTime toDate)
        {
            return repository.Stores.Get<IEventLogStore>().CountByType(boardId, sinceDate, toDate);
        }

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
        public Task<int> DeleteBoardEntriesAsync(int boardId, int? id = null, bool spamOnly = false, bool includeGlobal = false)
        {
            return repository.Stores.Get<IEventLogStore>().DeleteBoardEntriesAsync(boardId, id, spamOnly, includeGlobal);
        }

        /// <summary>
        /// Delete Old Entries
        /// </summary>
        /// <param name="maxRows">
        /// The max rows.
        /// </param>
        /// <param name="maxDays">
        /// The max days.
        /// </param>
        public void DeleteOld(int maxRows, int maxDays)
        {
            repository.Stores.Get<IEventLogStore>().DeleteOld(maxRows, maxDays);
        }
    }
}