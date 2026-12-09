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

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The rights of any user in any forum ("can user X do Y in forum Z").
/// </summary>
/// <remarks>
/// The rights come from the access view (<c>vaccess</c>: groups, access masks and the per-user forum
/// masks), the rows the page load caches in <c>ActiveAccess</c>. For the current user and the forum
/// of the current page the values of the page load are used, so a page does not run extra queries.
/// Results are cached for the scope (request).
/// </remarks>
public interface IForumAccessService
{
    /// <summary>
    /// Gets the rights of the actor in a forum (no rights when the forum does not exist).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="forumId">The forum id.</param>
    /// <returns>The rights.</returns>
    Task<ForumRights> GetRightsAsync(IForumActor actor, int forumId);

    /// <summary>
    /// Checks one right of the actor in a forum.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="forumId">The forum id.</param>
    /// <param name="right">The right.</param>
    /// <returns>Returns if the actor has the right.</returns>
    Task<bool> HasRightAsync(IForumActor actor, int forumId, ForumRight right);

    /// <summary>
    /// Gets the forums in which the actor has a right (for example the moderator queue).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="right">A forum right (not <see cref="ForumRight.Upload"/> / <see cref="ForumRight.Download"/>).</param>
    /// <returns>The forum ids.</returns>
    Task<IReadOnlyList<int>> GetForumIdsWithRightAsync(IForumActor actor, ForumRight right);

    /// <summary>
    /// Gets the ids of the users that have a right in a forum (any user, as the access view lists them).
    /// </summary>
    /// <param name="forumId">The forum id.</param>
    /// <param name="right">A forum right (not <see cref="ForumRight.Upload"/> / <see cref="ForumRight.Download"/>).</param>
    /// <returns>The user ids.</returns>
    Task<IReadOnlySet<int>> GetUserIdsWithRightAsync(int forumId, ForumRight right);

    /// <summary>
    /// Gets the users that have a right in a forum (for example "notify all moderators of forum X").
    /// For <see cref="ForumRight.Moderate"/> these are the approved, not disabled moderators of the cached
    /// moderator list the forum shows and notifies.
    /// </summary>
    /// <param name="forumId">The forum id.</param>
    /// <param name="right">A forum right (not <see cref="ForumRight.Upload"/> / <see cref="ForumRight.Download"/>).</param>
    /// <returns>The users.</returns>
    Task<IReadOnlyList<User>> GetUsersWithRightAsync(int forumId, ForumRight right);

    /// <summary>
    /// Checks if the actor can read a topic: it exists, its forum is readable, and a deleted topic
    /// only for moderators of the forum.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="topicId">The topic id.</param>
    /// <returns>Returns if the actor can read the topic.</returns>
    Task<bool> CanReadTopicAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Checks if the actor can moderate a forum the way the moderation targets are checked (move a topic or
    /// message into the forum): moderator access in the forum, or an admin group with access to the forum.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>Returns if the actor can moderate the forum.</returns>
    Task<bool> CanModerateAsync(IForumActor actor, int forumId);

    /// <summary>
    /// Checks if the actor can read a message: it exists, its forum is readable, and deleted and
    /// not approved messages (of others) only for moderators of the forum.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message id.</param>
    /// <returns>Returns if the actor can read the message.</returns>
    Task<bool> CanReadMessageAsync(IForumActor actor, int messageId);

    /// <summary>
    /// Checks if the actor can read a message that is already loaded (see <see cref="CanReadMessageAsync(IForumActor, int)"/>).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="message">The message.</param>
    /// <param name="forumId">The forum of the message.</param>
    /// <returns>Returns if the actor can read the message.</returns>
    Task<bool> CanReadMessageAsync(IForumActor actor, Message message, int forumId);
}
