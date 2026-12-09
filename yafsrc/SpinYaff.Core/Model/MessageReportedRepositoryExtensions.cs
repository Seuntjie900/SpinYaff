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
///     The MessageReported repository extensions.
/// </summary>
public static class MessageReportedRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<MessageReported> repository)
    {
        /// <summary>
        /// Retrieve all reported messages with the correct forumID argument.
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        public Task<List<ReportedMessage>> ListReportedAsync(int forumId)
        {
            return repository.Stores.Get<IMessageReportedStore>().ListReportedAsync(forumId);
        }

        /// <summary>
        /// Save reported message back to the database.
        /// </summary>
        /// <param name="message">
        /// The Message
        /// </param>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="reportedDateTime">
        /// The reported date time.
        /// </param>
        /// <param name="reportText">
        /// The report text.
        /// </param>
        public Task ReportAsync(Message message, int userId, DateTime reportedDateTime, string reportText)
        {
            return repository.Stores.Get<IMessageReportedStore>().ReportAsync(message, userId, reportedDateTime, reportText);
        }

        /// <summary>
        /// Copy current Message text over reported Message text.
        /// </summary>
        /// <param name="message">
        /// The message.
        /// </param>
        public Task ReportCopyOverAsync(Message message)
        {
            return repository.Stores.Get<IMessageReportedStore>().ReportCopyOverAsync(message);
        }
    }
}