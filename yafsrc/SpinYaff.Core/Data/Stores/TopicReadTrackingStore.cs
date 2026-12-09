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

namespace SpinYaff.Core.Data.Stores;

using System;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The implementation of <see cref="ITopicReadTrackingStore"/> over the generic operations of the repository (the bodies of the former repository extensions).
/// </summary>
internal class TopicReadTrackingStore : ITopicReadTrackingStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<TopicReadTracking> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="TopicReadTrackingStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public TopicReadTrackingStore(IRepository<TopicReadTracking> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public void AddOrUpdate(int userId, int topicId)
    {
        var item = repository.GetSingle(x => x.TopicID == topicId && x.UserID == userId);

        if (item != null)
        {
            repository.UpdateOnly(
                () => new TopicReadTracking { LastAccessDate = DateTime.UtcNow },
                x => x.LastAccessDate == item.LastAccessDate && x.TopicID == topicId && x.UserID == userId);
        }
        else
        {
            repository.Insert(
                new TopicReadTracking { UserID = userId, TopicID = topicId, LastAccessDate = DateTime.UtcNow });
        }
    }

    /// <inheritdoc />
    public bool Delete(int userId)
    {
        var success = repository.Delete(x => x.UserID == userId) == 1;

        return success;
    }

    /// <inheritdoc />
    public DateTime? LastRead(int userId, int topicId)
    {
        var topic = repository.GetSingle(t => t.UserID == userId && t.TopicID == topicId);

        return topic?.LastAccessDate;
    }
}
