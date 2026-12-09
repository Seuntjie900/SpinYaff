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

/// <summary>
/// The WatchTopic Repository Extensions
/// </summary>
public static class WatchTopicRepositoryExtensions
{
    /// <param name="repository">The repository.</param>
        extension(IRepository<WatchTopic> repository)
    {
        /// <summary>
        /// Add a new WatchTopic
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="topicId">The topic identifier.</param>
        public Task AddAsync(int userId, int topicId)
        {
            return repository.Stores.Get<IWatchTopicStore>().AddAsync(userId, topicId);
        }

        /// <summary>
        /// Checks if Watch Topic Exists and Returns WatchTopic ID
        /// </summary>
        /// <param name="userId">
        /// The user identifier.
        /// </param>
        /// <param name="topicId">
        /// The topic identifier.
        /// </param>
        /// <returns>
        /// The <see cref="int"/>.
        /// </returns>
        public Task<int?> CheckAsync(int userId, int topicId)
        {
            return repository.Stores.Get<IWatchTopicStore>().CheckAsync(userId, topicId);
        }

        /// <summary>
        /// List all Watch Topics by User
        /// </summary>
        /// <param name="userId">
        /// The user identifier.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        public Task<List<WatchTopic>> ListAsync(int userId, int pageIndex = 0, int pageSize = 10000000)
        {
            return repository.Stores.Get<IWatchTopicStore>().ListAsync(userId, pageIndex, pageSize);
        }
    }
}