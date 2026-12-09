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

/// <summary>
/// Creates actors for users other than the current request user.
/// </summary>
public interface IForumActorFactory
{
    /// <summary>
    /// The actor of a user, with the admin and moderator flags loaded from the database.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="boardId">The board id, the board of the user when <c>null</c>.</param>
    /// <returns>The actor, or <c>null</c> when the user does not exist.</returns>
    IForumActor ForUser(int userId, int? boardId = null);

    /// <summary>
    /// The actor for background or system operations: a board admin (moderator of every forum)
    /// that is not a host admin. Its user is the guest user of the board, data it writes
    /// is stored for that user id.
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <returns>The actor.</returns>
    IForumActor System(int boardId);
}
