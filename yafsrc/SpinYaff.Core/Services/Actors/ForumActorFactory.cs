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

namespace SpinYaff.Core.Services.Actors;

using SpinYaff.Types.Attributes;

using SpinYaff.Core.Model;
using SpinYaff.Types.Models;

/// <summary>
/// Creates actors for users other than the current request user.
/// </summary>
[Telemetry.NoServiceActivity]
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ForumActorFactory : IForumActorFactory, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ForumActorFactory"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ForumActorFactory(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public IForumActor ForUser(int userId, int? boardId = null)
    {
        var user = this.GetRepository<User>().GetById(userId);

        if (user is null)
        {
            return null;
        }

        // the same rules as the page load (over the access view the ActiveAccess rows are built from):
        // admin = host admin or an admin group, moderator = a moderator access mask in any forum
        var access = this.GetRepository<VAccess>().Get(v => v.UserID == userId);

        var isAdmin = user.UserFlags.IsHostAdmin || access.Exists(v => v.IsAdmin > 0);
        var isModeratorInAnyForum = access.Exists(v => v.IsModerator > 0 || v.ModeratorAccess > 0);

        return new ForumActor
        {
            BoardId = boardId ?? user.BoardID,
            UserId = user.ID,
            User = user,
            IsGuest = user.UserFlags.IsGuest,
            IsHostAdmin = user.UserFlags.IsHostAdmin,
            IsAdmin = isAdmin,
            IsModeratorInAnyForum = isModeratorInAnyForum,
            DisplayName = user.DisplayOrUserName()
        };
    }

    /// <inheritdoc />
    public IForumActor System(int boardId)
    {
        var guest = this.GetRepository<User>()
            .Get(u => u.BoardID == boardId && (u.Flags & 4) == 4)
            .OrderBy(u => u.ID)
            .FirstOrDefault();

        return new ForumActor
        {
            BoardId = boardId,
            UserId = guest?.ID ?? 0,
            User = guest,
            IsGuest = false,
            IsHostAdmin = false,
            IsAdmin = true,
            IsModeratorInAnyForum = true,
            DisplayName = "System"
        };
    }
}
