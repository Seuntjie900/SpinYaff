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

using SpinYaff.Types.Models;

/// <summary>
/// An actor with fixed values (a user loaded from the database, or the system actor).
/// </summary>
internal sealed class ForumActor : IForumActor
{
    /// <inheritdoc />
    public int BoardId { get; init; }

    /// <inheritdoc />
    public int UserId { get; init; }

    /// <inheritdoc />
    public User User { get; init; }

    /// <inheritdoc />
    public bool IsGuest { get; init; }

    /// <inheritdoc />
    public bool IsAdmin { get; init; }

    /// <inheritdoc />
    public bool IsHostAdmin { get; init; }

    /// <inheritdoc />
    public bool IsModeratorInAnyForum { get; init; }

    /// <inheritdoc />
    public string IpAddress { get; init; }

    /// <inheritdoc />
    public string DisplayName { get; init; }
}
