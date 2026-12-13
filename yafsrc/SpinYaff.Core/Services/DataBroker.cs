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

namespace SpinYaff.Core.Services;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
///     Class used for multistep DB operations so they can be cached, etc. The operations are in the
///     <see cref="IPageLoadStore"/> (50-01), this class keeps the callers unchanged.
/// </summary>
public class DataBroker
{
    /// <summary>
    /// The store.
    /// </summary>
    private readonly IPageLoadStore store;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataBroker"/> class.
    /// </summary>
    /// <param name="store">
    /// The page load store.
    /// </param>
    internal DataBroker(IPageLoadStore store)
    {
        this.store = store;
    }

    /// <inheritdoc cref="IPageLoadStore.ActiveUserLazyDataAsync"/>
    public Task<UserLazyData> ActiveUserLazyDataAsync(int userId) => this.store.ActiveUserLazyDataAsync(userId);

    /// <inheritdoc cref="IPageLoadStore.BoardLayoutAsync"/>
    public Task<List<ForumRead>> BoardLayoutAsync(
        int boardId,
        int userId,
        int pageIndex,
        int pageSize,
        int? categoryId,
        int? parentId) =>
        this.store.BoardLayoutAsync(boardId, userId, pageIndex, pageSize, categoryId, parentId);

    /// <inheritdoc cref="IPageLoadStore.GetPageLoad"/>
    public Tuple<PageLoad, User, Category, Forum, Topic, Message> GetPageLoad(
        string sessionId,
        int boardId,
        string userKey,
        string ip,
        string path,
        string referer,
        string country,
        string forumPage,
        string browser,
        string platform,
        string userAgent,
        int? categoryId,
        int? forumId,
        int? topicId,
        int? messageId,
        bool isCrawler,
        bool doNotTrack,
        bool keepLocation = false) =>
        this.store.GetPageLoad(
            sessionId,
            boardId,
            userKey,
            ip,
            path,
            referer,
            country,
            forumPage,
            browser,
            platform,
            userAgent,
            categoryId,
            forumId,
            topicId,
            messageId,
            isCrawler,
            doNotTrack,
            keepLocation);

    /// <inheritdoc cref="IPageLoadStore.GetDigestTopics"/>
    public List<PagedTopic> GetDigestTopics(int boardId, int userId, DateTime timeFrame, int maxCount) =>
        this.store.GetDigestTopics(boardId, userId, timeFrame, maxCount);

    /// <inheritdoc cref="IPageLoadStore.GetModeratorsAsync"/>
    public Task<List<SimpleModerator>> GetModeratorsAsync() => this.store.GetModeratorsAsync();
}
