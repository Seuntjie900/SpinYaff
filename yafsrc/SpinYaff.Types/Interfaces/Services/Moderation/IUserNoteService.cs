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

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The notes of admins and moderators about members: only admins and moderators (of any forum) see and write them,
/// a note is deleted by its author or an admin.
/// </summary>
public interface IUserNoteService
{
    /// <summary>
    /// The longest note.
    /// </summary>
    const int MaxLength = 1000;

    /// <summary>
    /// Checks if the actor sees and writes notes: admins and moderators of any forum.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <returns><c>true</c> if the actor uses the notes.</returns>
    bool CanUse(IForumActor actor);

    /// <summary>
    /// Gets the notes about a member of the board (newest first) with their authors (<c>null</c> when gone).
    /// </summary>
    /// <param name="actor">The admin or moderator.</param>
    /// <param name="userId">The member.</param>
    /// <returns>The notes, <c>null</c> when the actor does not use the notes.</returns>
    Task<List<(UserNote Note, User Author)>> GetNotesAsync(IForumActor actor, int userId);

    /// <summary>
    /// Gets the number of notes about members (only members with notes), for the moderation queue.
    /// </summary>
    /// <param name="actor">The admin or moderator.</param>
    /// <param name="userIds">The members.</param>
    /// <returns>The number of notes by member; empty when the actor does not use the notes.</returns>
    Task<Dictionary<int, int>> GetNoteCountsAsync(IForumActor actor, IEnumerable<int> userIds);

    /// <summary>
    /// Adds a note about a member of the board (trimmed and cut to <see cref="MaxLength"/> characters).
    /// </summary>
    /// <param name="actor">The admin or moderator.</param>
    /// <param name="userId">The member.</param>
    /// <param name="note">The note.</param>
    /// <returns>The member (nothing is added without a note).</returns>
    Task<ServiceResult<User>> AddAsync(IForumActor actor, int userId, string note);

    /// <summary>
    /// Deletes a note about a member: the own note, or any note for admins.
    /// </summary>
    /// <param name="actor">The admin or moderator.</param>
    /// <param name="userId">The member.</param>
    /// <param name="noteId">The note.</param>
    /// <returns>The member.</returns>
    Task<ServiceResult<User>> DeleteAsync(IForumActor actor, int userId, int noteId);
}
