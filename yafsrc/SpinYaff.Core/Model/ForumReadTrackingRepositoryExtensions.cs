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

using SpinYaff.Core.Data;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The ForumReadTracking Repository Extensions
/// </summary>
public static class ForumReadTrackingRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<ForumReadTracking> repository)
    {
        /// <summary>
        /// The add or update.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        public void AddOrUpdate(int userId, int forumId)
        {
            repository.Stores.Get<IForumReadTrackingStore>().AddOrUpdate(userId, forumId);
        }

        /// <summary>
        /// The delete.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// The <see cref="bool"/>.
        /// </returns>
        public bool Delete(int userId)
        {
            return repository.Stores.Get<IForumReadTrackingStore>().Delete(userId);
        }

        /// <summary>
        /// Sets the time the user read the forum last (mark as unread: an earlier time).
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <param name="forumId">The forum.</param>
        /// <param name="readTime">The time.</param>
        public void SetLastRead(int userId, int forumId, DateTime readTime)
        {
            if (repository.UpdateOnly(
                    () => new ForumReadTracking { LastAccessDate = readTime },
                    x => x.ForumID == forumId && x.UserID == userId) == 0)
            {
                repository.Insert(new ForumReadTracking { UserID = userId, ForumID = forumId, LastAccessDate = readTime });
            }
        }

        /// <summary>
        /// Gets the time the user read the forum last.
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <param name="forumId">The forum.</param>
        /// <returns>The time, or <c>null</c>.</returns>
        public DateTime? LastRead(int userId, int forumId)
        {
            return repository.Stores.Get<IForumReadTrackingStore>().LastRead(userId, forumId);
        }
    }
}