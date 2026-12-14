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

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The warnings of members: a moderator warns the author of a post with a reason and points that count until the
/// warning expires; when the active points reach the limit of the board the member is suspended.
/// </summary>
public interface IUserWarningService
{
    /// <summary>
    /// Gets the author of a post if the actor may warn the author: the actor moderates the forum of the post, the
    /// author is no guest, no host admin and no admin, not the actor, and no moderator unless the actor is an admin.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="messageId">The post.</param>
    /// <returns>The author, <c>null</c> when the actor may not warn the author.</returns>
    Task<User> GetWarnableAuthorAsync(IForumActor actor, int messageId);

    /// <summary>
    /// Gets the warnings of the author of a post (newest first, with the moderator that gave them, <c>null</c> when
    /// the moderator is gone) and the active points of the author.
    /// </summary>
    /// <param name="actor">The moderator (see <see cref="GetWarnableAuthorAsync"/>).</param>
    /// <param name="messageId">The post.</param>
    /// <returns>The warnings and the active points; empty when the actor may not warn the author.</returns>
    Task<(List<(UserWarning Warning, User Moderator)> Warnings, int ActivePoints)> GetWarningsAsync(IForumActor actor, int messageId);

    /// <summary>
    /// Warns the author of a post. The reason is cut to 255 characters, the points (0 to 1000) count for the days
    /// (0: always, at most 3650). The author gets a private message if wanted; when the warning makes the active
    /// points reach the limit of the board, the author is suspended for the days of the board.
    /// </summary>
    /// <param name="actor">The moderator (see <see cref="GetWarnableAuthorAsync"/>).</param>
    /// <param name="messageId">The post.</param>
    /// <param name="reason">The reason (required).</param>
    /// <param name="points">The points.</param>
    /// <param name="expireDays">The days the points count.</param>
    /// <param name="sendMessage">Tell the author in a private message.</param>
    /// <returns>The active points and, if the author was suspended, the end of the suspension (UTC).</returns>
    Task<ServiceResult<(int ActivePoints, DateTime? SuspendedUntil)>> WarnAsync(
        IForumActor actor,
        int messageId,
        string reason,
        int points,
        int expireDays,
        bool sendMessage);

    /// <summary>
    /// Removes a warning of the author of a post: its points do not count anymore.
    /// </summary>
    /// <param name="actor">The moderator (see <see cref="GetWarnableAuthorAsync"/>).</param>
    /// <param name="messageId">The post.</param>
    /// <param name="warningId">The warning (of the author).</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> RemoveAsync(IForumActor actor, int messageId, int warningId);

    /// <summary>
    /// Gets the warnings of the posts of a topic that the actor sees, by post: a moderator of the forum sees all
    /// warnings, a member the warnings of the own posts.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The warnings by post (oldest first).</returns>
    Task<Dictionary<int, List<UserWarning>>> GetTopicWarningsAsync(IForumActor actor, int topicId);
}
