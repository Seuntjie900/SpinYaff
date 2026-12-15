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
using System.Threading.Tasks;

using SpinYaff.Types.Objects;

/// <summary>
/// The mail queue of all boards (the Host &gt; Mail Queue page and the warnings of the admin dashboard).
/// </summary>
/// <remarks>
/// Only a host admin sees and changes the queue: for another actor the methods return nothing and change nothing.
/// </remarks>
public interface IMailQueueAdminService
{
    /// <summary>
    /// Gets a page of the mails of a state with the counts of the states.
    /// </summary>
    /// <param name="admin">The host admin.</param>
    /// <param name="status">The state (a <see cref="Constants.MailQueueStatus"/> value) or -1 for all mails; an
    /// unknown state lists all mails.</param>
    /// <param name="pageIndex">The page (from 0).</param>
    /// <param name="pageSize">The size of the page.</param>
    /// <returns>The page, or <c>null</c> when the actor is not a host admin.</returns>
    Task<MailQueueOverview> GetOverviewAsync(IForumActor admin, int status, int pageIndex, int pageSize);

    /// <summary>
    /// Sends a waiting or failed mail again at once, or all of them without an id, and wakes the sender.
    /// </summary>
    /// <param name="admin">The host admin.</param>
    /// <param name="id">The mail, or <c>null</c> for all waiting and failed mails.</param>
    /// <returns>The number of mails to send.</returns>
    Task<int> RetryAsync(IForumActor admin, int? id);

    /// <summary>
    /// Deletes a mail of the queue.
    /// </summary>
    /// <param name="admin">The host admin.</param>
    /// <param name="id">The mail.</param>
    /// <returns><c>true</c> when the mail was deleted.</returns>
    Task<bool> DeleteAsync(IForumActor admin, int id);

    /// <summary>
    /// Deletes the failed mails.
    /// </summary>
    /// <param name="admin">The host admin.</param>
    /// <returns>The number of deleted mails.</returns>
    Task<int> DeleteFailedAsync(IForumActor admin);

    /// <summary>
    /// Gets the warnings of the admin dashboard: the number of failed mails and the end of a pause of the sending.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>No warnings (0, <c>null</c>) when the actor is not a host admin.</returns>
    Task<(int FailedMails, DateTime? PausedUntil)> GetWarningsAsync(IForumActor admin);
}
