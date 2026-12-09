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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The event log of the board (moved from the EventLog and SpamLog pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class EventLogService : IEventLogService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EventLogService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public EventLogService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public List<PagedEventLog> ListPaged(
        IForumActor admin,
        int pageIndex,
        int pageSize,
        DateTime sinceDate,
        DateTime toDate,
        int? eventType,
        bool spamOnly = false)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var settings = this.Get<BoardSettings>();

        return this.GetRepository<EventLog>().ListPaged(
            admin.BoardId,
            settings.EventLogMaxMessages,
            settings.EventLogMaxDays,
            pageIndex,
            pageSize,
            sinceDate,
            toDate,
            eventType,
            spamOnly);
    }

    /// <inheritdoc />
    public Dictionary<int, int> CountByType(IForumActor admin, DateTime sinceDate, DateTime toDate)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<EventLog>().CountByType(admin.BoardId, sinceDate, toDate);
    }

    /// <inheritdoc />
    public Task<int> DeleteAsync(IForumActor admin, int? id, bool spamOnly = false)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only the entries of this board (like they are listed), the host admin also the entries without a board
        return this.GetRepository<EventLog>().DeleteBoardEntriesAsync(admin.BoardId, id, spamOnly, admin.IsHostAdmin);
    }
}
