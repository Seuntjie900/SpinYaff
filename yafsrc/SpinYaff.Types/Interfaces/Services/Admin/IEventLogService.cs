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

namespace SpinYaff.Types.Interfaces.Services;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Objects.Model;

/// <summary>
/// The event log of the board (the EventLog and SpamLog admin pages).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods work on the entries of the board of the actor
/// (a host admin also deletes the entries without a board).
/// </remarks>
public interface IEventLogService
{
    /// <summary>
    /// Gets a page of the entries of the board in a period (within the limits of the board settings).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="sinceDate">The start of the period.</param>
    /// <param name="toDate">The end of the period.</param>
    /// <param name="eventType">The type of the entries, or null for all types.</param>
    /// <param name="spamOnly">Only the spam entries.</param>
    /// <returns>The entries.</returns>
    List<PagedEventLog> ListPaged(
        IForumActor admin,
        int pageIndex,
        int pageSize,
        DateTime sinceDate,
        DateTime toDate,
        int? eventType,
        bool spamOnly = false);

    /// <summary>
    /// Gets the number of the entries of the board in a period by type.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="sinceDate">The start of the period.</param>
    /// <param name="toDate">The end of the period.</param>
    /// <returns>The number of entries of each type.</returns>
    Dictionary<int, int> CountByType(IForumActor admin, DateTime sinceDate, DateTime toDate);

    /// <summary>
    /// Deletes an entry of the board, or all entries.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The entry, or null for all entries.</param>
    /// <param name="spamOnly">Only spam entries.</param>
    /// <returns>The number of deleted entries.</returns>
    Task<int> DeleteAsync(IForumActor admin, int? id, bool spamOnly = false);
}
