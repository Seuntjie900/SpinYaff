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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Objects;

/// <summary>
/// The full-text search of the database (50-11, <c>BoardConfiguration:SearchProvider = Database</c>): the database
/// keeps the index of the posts (their text) and the topics (their subject). The visibility rules are the ones of the
/// Lucene search: the forums the user can read, deleted and unapproved posts only in the forums the user moderates,
/// no deleted or moved topics. Only the EF engine on PostgreSQL has it.
/// </summary>
internal interface IFullTextSearchStore
{
    /// <summary>
    /// The posts whose text or topic subject matches the search, newest first.
    /// </summary>
    /// <param name="input">The search in web search syntax: words (all of them), <c>"a phrase"</c>, <c>-word</c>
    /// (without it) and <c>or</c>.</param>
    /// <param name="readableForumIds">The forums the user can read.</param>
    /// <param name="moderatedForumIds">The forums the user moderates (also their deleted and unapproved posts).</param>
    /// <param name="limit">The most posts.</param>
    /// <returns>The posts and their topics.</returns>
    Task<List<(int MessageId, int TopicId)>> FindMessagesAsync(
        string input,
        IReadOnlyCollection<int> readableForumIds,
        IReadOnlyCollection<int> moderatedForumIds,
        int limit);

    /// <summary>
    /// The topics whose subject has one of the words, the best match first, with one of their posts each.
    /// </summary>
    /// <param name="words">The words (any of them).</param>
    /// <param name="readableForumIds">The forums the user can read.</param>
    /// <param name="moderatedForumIds">The forums the user moderates.</param>
    /// <param name="excludeTopicId">A topic left out (the topic shown), 0 for none.</param>
    /// <param name="limit">The most topics.</param>
    /// <returns>A post of each topic and the topic.</returns>
    List<(int MessageId, int TopicId)> FindSimilarTopics(
        IReadOnlyList<string> words,
        IReadOnlyCollection<int> readableForumIds,
        IReadOnlyCollection<int> moderatedForumIds,
        int excludeTopicId,
        int limit);

    /// <summary>
    /// The number of posts whose text matches the search, whatever the user can see (like the Lucene count).
    /// </summary>
    /// <param name="input">The search in web search syntax.</param>
    /// <param name="limit">The highest number counted.</param>
    /// <returns>The number of posts.</returns>
    int CountMessages(string input, int limit);

    /// <summary>
    /// The posts of the results with their topic, forum and author, as the index feed reads them (with the tags of their topics).
    /// </summary>
    /// <param name="messageIds">The posts.</param>
    /// <returns>The posts, in no order.</returns>
    List<SearchMessage> GetSearchMessages(IReadOnlyCollection<int> messageIds);
}
