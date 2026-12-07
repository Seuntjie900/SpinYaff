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

namespace YAF.Core.Data.OrmLite;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Types.Interfaces.Data.Stores;
using YAF.Types.Objects;

/// <summary>
/// The full-text search of the database is not on the OrmLite engine (50-11): its index is created by an EF migration.
/// </summary>
internal class OrmLiteFullTextSearchStore : IFullTextSearchStore
{
    /// <summary>
    /// The message of the error.
    /// </summary>
    private const string NotSupported =
        "The database search (BoardConfiguration:SearchProvider = Database) needs the EF engine (Data:Engine = EF) on PostgreSQL. Use the Lucene search on OrmLite.";

    /// <inheritdoc />
    public Task<List<(int MessageId, int TopicId)>> FindMessagesAsync(
        string input,
        IReadOnlyCollection<int> readableForumIds,
        IReadOnlyCollection<int> moderatedForumIds,
        int limit)
    {
        throw new NotSupportedException(NotSupported);
    }

    /// <inheritdoc />
    public List<(int MessageId, int TopicId)> FindSimilarTopics(
        IReadOnlyList<string> words,
        IReadOnlyCollection<int> readableForumIds,
        IReadOnlyCollection<int> moderatedForumIds,
        int excludeTopicId,
        int limit)
    {
        throw new NotSupportedException(NotSupported);
    }

    /// <inheritdoc />
    public int CountMessages(string input, int limit)
    {
        throw new NotSupportedException(NotSupported);
    }

    /// <inheritdoc />
    public List<SearchMessage> GetSearchMessages(IReadOnlyCollection<int> messageIds)
    {
        throw new NotSupportedException(NotSupported);
    }
}
