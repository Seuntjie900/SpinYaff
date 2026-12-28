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

using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

using SpinYaff.Types.Objects;

/// <summary>
/// The index of the search: kept up to date when posts are saved, edited or deleted (50-11).
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface ISearchIndexer
{
    /// <summary>
    /// Optimizes the Search Index
    /// </summary>
    void Optimize();

    /// <summary>
    /// Clears the search Index (a damaged index is created again).
    /// </summary>
    /// <returns>Returns if clearing was successful</returns>
    bool ClearSearchIndex();

    /// <summary>
    /// Delete Search Index Record by Message Id.
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    void DeleteSearchIndexRecordByMessageId(int messageId);

    /// <summary>
    /// Delete Search Index Record by Topic Id.
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    void DeleteSearchIndexRecordByTopicId(int topicId);

    /// <summary>
    /// Adds the search index
    /// </summary>
    /// <param name="messageList">
    ///     The message list.
    /// </param>
    /// <returns>
    /// A task that completes when the messages are written and committed (<see langword="true"/>), or when it failed
    /// (<see langword="false"/>, the error is logged).
    /// </returns>
    Task<bool> AddSearchIndexAsync(IEnumerable<SearchMessage> messageList);

    /// <summary>
    /// The add search index item.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    void AddSearchIndexItem(SearchMessage message);

    /// <summary>
    /// Updates the Search Index Item or if not found adds it.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="dispose">
    /// Dispose IndexWriter after updating? (The Lucene search always commits the change and closes its writer.)
    /// </param>
    void UpdateSearchIndexItem(SearchMessage message, bool dispose = false);

    /// <summary>
    /// Gets a value indicating whether the indexer keeps an index of its own that the forum feeds (Lucene). An index
    /// of the database keeps itself up to date: the index task has nothing to do (50-11).
    /// </summary>
    bool HasOwnIndex { get; }

    /// <summary>
    /// Gets a value indicating whether the search index exists and can be opened (a provider without an own index
    /// always has one).
    /// </summary>
    bool IndexExists => true;
}
