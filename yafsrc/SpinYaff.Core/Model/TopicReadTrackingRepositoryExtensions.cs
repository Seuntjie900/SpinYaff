/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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
using System.Linq;

using SpinYaff.Core.Data;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The TopicRead Repository Extensions
/// </summary>
public static class TopicReadTrackingRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<TopicReadTracking> repository)
    {
        /// <summary>
        /// The add or update.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        public void AddOrUpdate(int userId, int topicId)
        {
            repository.Stores.Get<ITopicReadTrackingStore>().AddOrUpdate(userId, topicId);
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
            return repository.Stores.Get<ITopicReadTrackingStore>().Delete(userId);
        }

        /// <summary>
        /// Sets the time the user read the topic last (mark as unread: an earlier time).
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <param name="topicId">The topic.</param>
        /// <param name="readTime">The time.</param>
        public void SetLastRead(int userId, int topicId, DateTime readTime)
        {
            if (repository.UpdateOnly(
                    () => new TopicReadTracking { LastAccessDate = readTime },
                    x => x.TopicID == topicId && x.UserID == userId) == 0)
            {
                repository.Insert(new TopicReadTracking { UserID = userId, TopicID = topicId, LastAccessDate = readTime });
            }
        }

        /// <summary>
        /// Keeps topics read until a time (mark as unread: the other topics the forum was marked read with).
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <param name="topicIds">The topics.</param>
        /// <param name="readTime">The time they stay read until.</param>
        public void KeepRead(int userId, IEnumerable<int> topicIds, DateTime readTime)
        {
            foreach (var chunk in topicIds.Chunk(500))
            {
                var ids = chunk.ToList();

                repository.UpdateOnly(
                    () => new TopicReadTracking { LastAccessDate = readTime },
                    x => x.UserID == userId && ids.Contains(x.TopicID) && x.LastAccessDate < readTime);

                var tracked = repository.Get(x => x.UserID == userId && ids.Contains(x.TopicID)).Select(x => x.TopicID)
                    .ToHashSet();

                var missing = ids.Where(id => !tracked.Contains(id))
                    .Select(id => new TopicReadTracking { UserID = userId, TopicID = id, LastAccessDate = readTime }).ToList();

                if (missing.Count > 0)
                {
                    repository.BulkInsert(missing);
                }
            }
        }

        /// <summary>
        /// Gets the time the user read the topic last.
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <param name="topicId">The topic.</param>
        /// <returns>The time, or <c>null</c>.</returns>
        public DateTime? LastRead(int userId, int topicId)
        {
            return repository.Stores.Get<ITopicReadTrackingStore>().LastRead(userId, topicId);
        }
    }
}