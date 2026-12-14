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
/// The canned replies: answers the admins and moderators of a board use often (title and BB code text), shared by
/// all of them; the reply page inserts them into the editor.
/// </summary>
public interface ICannedReplyService
{
    /// <summary>
    /// The most canned replies of a board.
    /// </summary>
    const int MaxCount = 100;

    /// <summary>
    /// Checks if the actor uses the canned replies: admins and moderators of any forum.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <returns><c>true</c> if the actor uses them.</returns>
    bool CanUse(IForumActor actor);

    /// <summary>
    /// Gets the canned replies of the board of the actor, by title.
    /// </summary>
    /// <param name="actor">The admin or moderator.</param>
    /// <returns>The replies; empty when the actor does not use them.</returns>
    Task<List<CannedReply>> GetRepliesAsync(IForumActor actor);

    /// <summary>
    /// Adds a canned reply, or changes one of the board when <paramref name="id"/> is given. The title is cut to
    /// 100, the text to 4000 characters; a board has at most <see cref="MaxCount"/> replies.
    /// </summary>
    /// <param name="actor">The admin or moderator.</param>
    /// <param name="id">The reply to change, <c>null</c> for a new one.</param>
    /// <param name="title">The title.</param>
    /// <param name="text">The text (BB code).</param>
    /// <returns>The result; fails without a title or text, or with too many replies.</returns>
    Task<ServiceResult> SaveAsync(IForumActor actor, int? id, string title, string text);

    /// <summary>
    /// Deletes a canned reply of the board.
    /// </summary>
    /// <param name="actor">The admin or moderator.</param>
    /// <param name="id">The reply.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> DeleteAsync(IForumActor actor, int id);
}
