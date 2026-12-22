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

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The multistep data operations of the page load, the board layout, the lazy user data, the digest and the moderator
/// list (50-01: the engine behind <c>DataBroker</c>).
/// </summary>
internal interface IPageLoadStore
{
    /// <summary>
    /// Gets the lazy data of the user (cached).
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The lazy data.</returns>
    Task<UserLazyData> ActiveUserLazyDataAsync(int userId);

    /// <summary>
    /// Gets the layout of the board (the forums with their read state).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="parentId">The parent forum id.</param>
    /// <returns>The forums.</returns>
    Task<List<ForumRead>> BoardLayoutAsync(
        int boardId,
        int userId,
        int pageIndex,
        int pageSize,
        int? categoryId,
        int? parentId);

    /// <summary>
    /// Loads the page data of a request: updates the active users and the access rows, and gets the page user, the
    /// category, forum, topic and message of the page.
    /// </summary>
    /// <param name="sessionId">The session id.</param>
    /// <param name="boardId">The board id.</param>
    /// <param name="userKey">The provider user key (<see langword="null"/> for a guest).</param>
    /// <param name="ip">The IP address.</param>
    /// <param name="path">The path.</param>
    /// <param name="referer">The referer.</param>
    /// <param name="country">The country.</param>
    /// <param name="forumPage">The forum page.</param>
    /// <param name="browser">The browser.</param>
    /// <param name="platform">The platform.</param>
    /// <param name="userAgent">The user agent.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="forumId">The forum id.</param>
    /// <param name="topicId">The topic id.</param>
    /// <param name="messageId">The message id.</param>
    /// <param name="isCrawler">Whether the request is from a crawler.</param>
    /// <param name="doNotTrack">Whether the user is not tracked.</param>
    /// <param name="keepLocation">Whether the request is no visit of a page (e.g. an api request of a script): only
    /// the last activity of the user is updated, the page, forum and topic stay.</param>
    /// <returns>The page load data.</returns>
    Tuple<PageLoad, User, Category, Forum, Topic, Message> GetPageLoad(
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
        bool keepLocation = false);

    /// <summary>
    /// Gets the topics for the digest mail.
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="timeFrame">The time frame.</param>
    /// <param name="maxCount">The max count.</param>
    /// <returns>The topics.</returns>
    List<PagedTopic> GetDigestTopics(int boardId, int userId, DateTime timeFrame, int maxCount);

    /// <summary>
    /// Gets all moderators by groups and users (cached).
    /// </summary>
    /// <returns>The moderators.</returns>
    Task<List<SimpleModerator>> GetModeratorsAsync();
}
