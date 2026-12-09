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
using System.Threading.Tasks;

using SpinYaff.Types.Objects.Model;

/// <summary>
/// The deleted topics and posts of the board (the Restore admin page).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the topics of the board of the
/// actor. A topic or post of another board gives false (the page shows access denied).
/// </remarks>
public interface IRecycleBinService
{
    /// <summary>
    /// Gets a page of the deleted topics of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="filter">The text the subject contains, or null.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The topics.</returns>
    List<PagedTopic> GetDeletedTopicsPaged(IForumActor admin, string filter, int pageIndex, int pageSize);

    /// <summary>
    /// Gets a page of the deleted posts of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The posts.</returns>
    List<PagedMessage> GetDeletedMessagesPaged(IForumActor admin, int pageIndex, int pageSize);

    /// <summary>
    /// Restores a deleted topic with its first post.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>False for a topic of another board.</returns>
    Task<bool> RestoreTopicAsync(IForumActor admin, int topicId);

    /// <summary>
    /// Erases a topic.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>False for a topic of another board.</returns>
    Task<bool> DeleteTopicAsync(IForumActor admin, int topicId);

    /// <summary>
    /// Erases the deleted topics of the board (with the filter of the list).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="filter">The text the subject contains, or null.</param>
    /// <returns>A task.</returns>
    Task DeleteAllTopicsAsync(IForumActor admin, string filter);

    /// <summary>
    /// Erases the deleted topics of the board without posts.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>A task.</returns>
    Task DeleteEmptyTopicsAsync(IForumActor admin);

    /// <summary>
    /// Restores a deleted post.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="messageId">The post.</param>
    /// <returns>False for a post of another board.</returns>
    Task<bool> RestorePostAsync(IForumActor admin, int messageId);

    /// <summary>
    /// Erases a post.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="messageId">The post.</param>
    /// <returns>False for a post of another board.</returns>
    Task<bool> DeletePostAsync(IForumActor admin, int messageId);

    /// <summary>
    /// Erases the deleted posts of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>A task.</returns>
    Task DeleteAllPostsAsync(IForumActor admin);
}
