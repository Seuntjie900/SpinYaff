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

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The private messages (the messages page).
/// </summary>
public interface IPrivateMessageService
{
    /// <summary>
    /// Gets the conversations of the actor.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The conversations.</returns>
    Task<PrivateMessageConversations> GetConversationsAsync(IForumActor actor);

    /// <summary>
    /// Gets a user the actor can start a conversation with: an approved member of the board who is not the actor
    /// and does not block private messages (admins and friends of the user are not blocked).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The user, null when the actor can not write to the user.</returns>
    Task<User> GetConversationPartnerAsync(IForumActor actor, int userId);

    /// <summary>
    /// Gets the user of the actor's latest conversation.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The user (null: no conversation).</returns>
    Task<User> GetLatestConversationUserAsync(IForumActor actor);

    /// <summary>
    /// Gets the number of the private messages of the users of the board (the admin page).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The number of messages.</returns>
    long CountBoardMessages(IForumActor admin);

    /// <summary>
    /// Deletes the private messages of the users of the board that are older than the days (the admin page).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="days">The days (at least 1).</param>
    /// <returns>The number of deleted messages.</returns>
    Task<int> PruneAllAsync(IForumActor admin, int days);
}
