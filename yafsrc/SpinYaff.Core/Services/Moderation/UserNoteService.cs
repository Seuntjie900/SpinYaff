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

namespace SpinYaff.Core.Services.Moderation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The notes of admins and moderators about members (upstream YAF.NET 95f716ea0b).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class UserNoteService : IUserNoteService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UserNoteService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public UserNoteService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public bool CanUse(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return !actor.IsGuest && (actor.IsAdmin || actor.IsModeratorInAnyForum);
    }

    /// <inheritdoc />
    public async Task<List<(UserNote Note, User Author)>> GetNotesAsync(IForumActor actor, int userId)
    {
        if (!this.CanUse(actor))
        {
            return null;
        }

        var notes = await this.GetRepository<UserNote>().GetAsync(n => n.UserID == userId);

        var authorIds = notes.Select(n => n.AuthorID).Distinct().ToList();

        var authors = authorIds.Count == 0
                          ? []
                          : (await this.GetRepository<User>().GetAsync(u => authorIds.Contains(u.ID))).ToDictionary(u => u.ID);

        return
        [
            .. notes.OrderByDescending(n => n.Created).ThenByDescending(n => n.ID)
                .Select(n => (n, authors.GetValueOrDefault(n.AuthorID)))
        ];
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> GetNoteCountsAsync(IForumActor actor, IEnumerable<int> userIds)
    {
        var ids = userIds?.Distinct().ToList() ?? [];

        if (!this.CanUse(actor) || ids.Count == 0)
        {
            return [];
        }

        return (await this.GetRepository<UserNote>().GetAsync(n => ids.Contains(n.UserID)))
            .GroupBy(n => n.UserID).ToDictionary(g => g.Key, g => g.Count());
    }

    /// <inheritdoc />
    public async Task<ServiceResult<User>> AddAsync(IForumActor actor, int userId, string note)
    {
        var user = await this.GetBoardUserAsync(actor, userId);

        if (!user.Succeeded)
        {
            return user;
        }

        note = note?.Trim();

        if (note.IsNotSet())
        {
            // nothing to add (like upstream: no notice)
            return user;
        }

        await this.GetRepository<UserNote>().InsertAsync(
            new UserNote
                {
                    UserID = userId,
                    AuthorID = actor.UserId,
                    Note = note.Length > IUserNoteService.MaxLength ? note[..IUserNoteService.MaxLength] : note,
                    Created = DateTime.UtcNow
                });

        return user;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<User>> DeleteAsync(IForumActor actor, int userId, int noteId)
    {
        var user = await this.GetBoardUserAsync(actor, userId);

        if (!user.Succeeded)
        {
            return user;
        }

        var note = await this.GetRepository<UserNote>().GetByIdAsync(noteId);

        if (note is null || note.UserID != userId || !actor.IsAdmin && note.AuthorID != actor.UserId)
        {
            return ServiceResult<User>.From(ServiceResult.AccessDenied());
        }

        await this.GetRepository<UserNote>().DeleteAsync(n => n.ID == noteId);

        return user;
    }

    /// <summary>
    /// Gets a member of the board of the actor if the actor uses the notes.
    /// </summary>
    /// <param name="actor">The admin or moderator.</param>
    /// <param name="userId">The member.</param>
    /// <returns>The member.</returns>
    private async Task<ServiceResult<User>> GetBoardUserAsync(IForumActor actor, int userId)
    {
        if (!this.CanUse(actor))
        {
            return ServiceResult<User>.From(ServiceResult.AccessDenied());
        }

        var user = await this.GetRepository<User>().GetByIdAsync(userId);

        return user is null || user.BoardID != actor.BoardId
                   ? ServiceResult<User>.From(ServiceResult.NotFound())
                   : ServiceResult.Ok(user);
    }
}
