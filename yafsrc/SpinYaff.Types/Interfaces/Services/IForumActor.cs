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

using SpinYaff.Types.Models;

/// <summary>
/// The user a service acts for: the current request user, any other user (background tasks)
/// or the system. Forum-level rights are not part of the actor, they depend on the forum.
/// </summary>
public interface IForumActor
{
    /// <summary>
    /// Gets the board the actor acts on.
    /// </summary>
    int BoardId { get; }

    /// <summary>
    /// Gets the user id (the guest user id for guests).
    /// </summary>
    int UserId { get; }

    /// <summary>
    /// Gets the user.
    /// </summary>
    User User { get; }

    /// <summary>
    /// Gets a value indicating whether the actor is a guest.
    /// </summary>
    bool IsGuest { get; }

    /// <summary>
    /// Gets a value indicating whether the actor is a board admin (admin group or host admin).
    /// </summary>
    bool IsAdmin { get; }

    /// <summary>
    /// Gets a value indicating whether the actor is a host admin.
    /// </summary>
    bool IsHostAdmin { get; }

    /// <summary>
    /// Gets a value indicating whether the actor moderates at least one forum.
    /// </summary>
    bool IsModeratorInAnyForum { get; }

    /// <summary>
    /// Gets the IP address of the actor (<c>null</c> for actors outside a request).
    /// </summary>
    string IpAddress { get; }

    /// <summary>
    /// Gets the display name.
    /// </summary>
    string DisplayName { get; }
}
