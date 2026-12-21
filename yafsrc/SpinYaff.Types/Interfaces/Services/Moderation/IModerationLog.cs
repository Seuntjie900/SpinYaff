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
/// The moderation log (upstream YAF.NET d143930f7e): every decision of a moderator about the post, topic or account
/// of another member, with the appeal of the member against it.
/// </summary>
public interface IModerationLog
{
    /// <summary>
    /// Writes a moderation action to the log and notifies the member. Nothing is written when the moderator acts on
    /// the own post, topic or account.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="action">What the moderator did.</param>
    /// <param name="userId">The member the action is about (the author of the post or topic, the warned member).</param>
    /// <param name="topic">The topic, if any.</param>
    /// <param name="messageId">The post, if any.</param>
    /// <param name="reason">The reason the moderator gave.</param>
    /// <param name="details">The details (e.g. the new topic or forum, the points of a warning).</param>
    /// <param name="itemId">The id of the item the action created (e.g. the warning).</param>
    /// <returns>The entry, or <see langword="null"/> if nothing was written.</returns>
    Task<ModerationAction> AddAsync(
        IForumActor actor,
        ModerationActionType action,
        int? userId,
        Topic topic = null,
        int? messageId = null,
        string reason = null,
        string details = null,
        int? itemId = null);

    /// <summary>
    /// Gets a page of the log the actor can see: moderators and admins the entries of their forums, the other members
    /// the entries of the readable forums (not the warnings and suspensions of others) and the own ones.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="mine">Only the entries about the actor.</param>
    /// <param name="openAppeals">Only the entries with an open appeal.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The page with the users and topics of its entries.</returns>
    Task<ModerationLogPage> GetLogAsync(IForumActor actor, bool mine, bool openAppeals, int pageIndex, int pageSize);

    /// <summary>
    /// Gets whether the member can appeal against the action (the own entry, within the appeal days of the board).
    /// </summary>
    /// <param name="action">The entry.</param>
    /// <param name="userId">The member.</param>
    /// <returns>If the member can appeal.</returns>
    bool CanAppeal(ModerationAction action, int userId);

    /// <summary>
    /// Appeals against an action.
    /// </summary>
    /// <param name="actor">The member the action is about.</param>
    /// <param name="actionId">The entry.</param>
    /// <param name="text">Why the member disagrees.</param>
    /// <returns>The result (fails with <c>APPEAL_EMPTY</c> or <c>APPEAL_CLOSED</c>).</returns>
    Task<ServiceResult> AppealAsync(IForumActor actor, int actionId, string text);

    /// <summary>
    /// Gets whether the actor can decide the open appeal: an admin, or another moderator of the forum (a suspension
    /// only an admin).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="action">The entry.</param>
    /// <returns>If the actor can decide.</returns>
    Task<bool> CanDecideAsync(IForumActor actor, ModerationAction action);

    /// <summary>
    /// Decides an appeal; an accepted appeal undoes the action where that is possible (a deleted post or topic is
    /// restored, a locked topic unlocked, a warning removed, a suspension ended).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="actionId">The entry.</param>
    /// <param name="accept">Accept or reject the appeal.</param>
    /// <param name="answer">The answer to the member.</param>
    /// <returns>The result (fails when the appeal can't be decided by the actor or was decided already).</returns>
    Task<ServiceResult> DecideAsync(IForumActor actor, int actionId, bool accept, string answer);

    /// <summary>
    /// Gets the open appeals the actor can decide.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <returns>The entries with their users and topics.</returns>
    Task<ModerationLogPage> GetDecidableAppealsAsync(IForumActor actor);

    /// <summary>
    /// Marks the notifications of the moderation actions and appeals of the actor as read.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <returns>A task.</returns>
    Task MarkNotificationsReadAsync(IForumActor actor);
}
