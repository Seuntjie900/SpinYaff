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

using System.Threading.Tasks;

using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// Moderating and watching topics: lock, delete, move, watch.
/// </summary>
public interface ITopicService
{
    /// <summary>
    /// Locks or unlocks a topic (moderators of the forum and board admins).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="locked">Lock (<c>true</c>) or unlock the topic.</param>
    /// <returns>The result, its value is <c>false</c> when the topic already had that state.</returns>
    Task<ServiceResult<bool>> SetLockedAsync(IForumActor actor, int topicId, bool locked);

    /// <summary>
    /// Deletes a topic (moderators of the forum and board admins).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="eraseTopic">Erase the topic from the database instead of marking it deleted.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> DeleteTopicAsync(IForumActor actor, int topicId, bool eraseTopic);

    /// <summary>
    /// Gets whether the actor can confirm that an outdated topic still applies to the current version of the product of
    /// the forum: a moderator, or the starter or the author of the answer of a topic that isn't locked.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>If the actor can confirm the version.</returns>
    Task<bool> CanConfirmVersionAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Confirms that the topic applies to the current version of the product of the forum.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The current version.</returns>
    Task<ServiceResult<string>> ConfirmVersionAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Moves a topic to another forum. The actor must moderate the forum of the topic (or be a board admin) and the target forum.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="forumId">The target forum.</param>
    /// <param name="leavePointer">Leave a link to the moved topic in the old forum.</param>
    /// <param name="linkDays">How many days the link is shown.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> MoveTopicAsync(IForumActor actor, int topicId, int forumId, bool leavePointer, int linkDays);

    /// <summary>
    /// Checks if the actor watches a topic (guests never do).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>Returns if the actor watches the topic.</returns>
    Task<bool> IsWatchingAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Watches or stops watching a topic (members only; a topic is watched once).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="watch">Watch the topic.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> SetWatchAsync(IForumActor actor, int topicId, bool watch);

    /// <summary>
    /// Marks a post as the answer of its topic, or removes the mark (only the owner of the topic, not for the own
    /// posts and deleted posts; the previous answer loses its mark).
    /// </summary>
    /// <param name="actor">The owner of the topic.</param>
    /// <param name="source">The post (of the page data).</param>
    /// <returns>False when the actor can't mark the post.</returns>
    Task<bool> ToggleAnswerAsync(IForumActor actor, PagedMessage source);
}
