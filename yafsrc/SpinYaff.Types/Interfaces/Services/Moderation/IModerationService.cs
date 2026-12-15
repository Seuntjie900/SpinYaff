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
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The moderation of the forums: the posts that wait for the approval, the reported posts, the topics of a
/// forum and the forum access of single users. Allowed for the moderators of the forum and the admins (like the
/// moderation pages); the forum access of users only for admins.
/// </summary>
public interface IModerationService
{
    /// <summary>
    /// Gets the forums the actor moderates with the number of unapproved and reported posts, and the categories.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <returns>The categories and forums (empty for a user who moderates no forum).</returns>
    Task<(List<Category> Categories, List<ModerateForum> Forums)> GetOverviewAsync(IForumActor actor);

    /// <summary>
    /// Gets the posts of a forum that wait for the approval.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum id.</param>
    /// <returns>The posts (empty without the right).</returns>
    Task<List<Tuple<Topic, Message, User>>> GetUnapprovedAsync(IForumActor actor, int forumId);

    /// <summary>
    /// Approves a post: counted, the mentioned and quoted users and the watching users are notified.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum of the post.</param>
    /// <param name="messageId">The message id.</param>
    /// <returns><c>false</c> when the post was approved already (nothing is done again).</returns>
    Task<ServiceResult<bool>> ApproveMessageAsync(IForumActor actor, int forumId, int messageId);

    /// <summary>
    /// Deletes (erases) a post that waits for the approval.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum of the post.</param>
    /// <param name="messageId">The message id.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> RejectMessageAsync(IForumActor actor, int forumId, int messageId);

    /// <summary>
    /// Approves the selected posts of a forum that wait for the approval (at most 500); each is approved like
    /// <see cref="ApproveMessageAsync"/>.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum of the posts.</param>
    /// <param name="messageIds">The selected posts.</param>
    /// <returns>The number of approved posts; fails when none of them waits for the approval in the forum.</returns>
    Task<ServiceResult<int>> ApproveMessagesAsync(IForumActor actor, int forumId, IEnumerable<int> messageIds);

    /// <summary>
    /// Deletes (erases) the selected posts of a forum that wait for the approval (at most 500).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum of the posts.</param>
    /// <param name="messageIds">The selected posts.</param>
    /// <returns>The number of deleted posts; fails when none of them waits for the approval in the forum.</returns>
    Task<ServiceResult<int>> RejectMessagesAsync(IForumActor actor, int forumId, IEnumerable<int> messageIds);

    /// <summary>
    /// Gets the authors of posts in the queue of a forum (the reported posts list only their ids).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum.</param>
    /// <param name="userIds">The authors.</param>
    /// <returns>The authors by id; empty when the actor does not moderate the forum.</returns>
    Task<Dictionary<int, User>> GetAuthorsAsync(IForumActor actor, int forumId, IEnumerable<int> userIds);

    /// <summary>
    /// Gets the reported posts of a forum.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum id.</param>
    /// <returns>The posts (empty without the right).</returns>
    Task<List<ReportedMessage>> GetReportedAsync(IForumActor actor, int forumId);

    /// <summary>
    /// Gets the topic of a post of the moderated forum (the link to the post).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum of the post.</param>
    /// <param name="messageId">The message id.</param>
    /// <returns>The topic, null when the post is not in the forum or without the right.</returns>
    Task<Topic> GetMessageTopicAsync(IForumActor actor, int forumId, int messageId);

    /// <summary>
    /// The reports of a post are resolved.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum of the post.</param>
    /// <param name="messageId">The message id.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> ResolveReportAsync(IForumActor actor, int forumId, int messageId);

    /// <summary>
    /// The text of the post at the time of the report is shown in the report again.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum of the post.</param>
    /// <param name="messageId">The message id.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> CopyOverReportedAsync(IForumActor actor, int forumId, int messageId);

    /// <summary>
    /// Deletes (erases) a reported post.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum of the post.</param>
    /// <param name="messageId">The message id.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> DeleteReportedMessageAsync(IForumActor actor, int forumId, int messageId);

    /// <summary>
    /// Gets a page of the topics of a forum (the moderation of the topics).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum id.</param>
    /// <param name="pageIndex">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The topics (empty without the right).</returns>
    Task<List<PagedTopic>> GetForumTopicsAsync(IForumActor actor, int forumId, int pageIndex, int pageSize);

    /// <summary>
    /// Is the topic in the forum (the selected topics of the moderation page are sent by the client).
    /// </summary>
    /// <param name="forumId">The forum id.</param>
    /// <param name="topicId">The topic id.</param>
    /// <returns><c>true</c> when the topic is in the forum.</returns>
    Task<bool> IsTopicInForumAsync(int forumId, int topicId);

    /// <summary>
    /// Gets the users with an own access mask in the forum (one user with <paramref name="userId"/>).
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="forumId">The forum id.</param>
    /// <param name="userId">The user id, null for all.</param>
    /// <returns>The users with their access masks (empty without the right).</returns>
    Task<List<Tuple<User, UserForum, AccessMask>>> GetForumUsersAsync(IForumActor actor, int forumId, int? userId = null);

    /// <summary>
    /// Gives a user an own access mask in a forum (admins). User, forum and access mask must belong to the board
    /// of the actor.
    /// </summary>
    /// <param name="actor">The admin.</param>
    /// <param name="forumId">The forum id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="accessMaskId">The access mask id.</param>
    /// <returns>The result (not found for ids of another board).</returns>
    Task<ServiceResult> SetUserForumAccessAsync(IForumActor actor, int forumId, int userId, int accessMaskId);

    /// <summary>
    /// Removes the own access mask of a user in a forum (admins).
    /// </summary>
    /// <param name="actor">The admin.</param>
    /// <param name="forumId">The forum id.</param>
    /// <param name="userId">The user id.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> RemoveUserForumAccessAsync(IForumActor actor, int forumId, int userId);

    /// <summary>
    /// Gets the users who reported a message, with their reports (the reported posts page). The access is not
    /// checked: the page lists only the reports of a forum the actor moderates.
    /// </summary>
    /// <param name="messageId">The message.</param>
    /// <returns>The reporters with their reports.</returns>
    Task<List<MessageReporter>> GetReportersAsync(int messageId);

    /// <summary>
    /// Gets the access masks of the board of the actor that the actor can give a user in a forum: all for an admin,
    /// the masks without moderator access for a moderator.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The access masks.</returns>
    Task<IList<AccessMask>> GetAssignableAccessMasksAsync(IForumActor actor);
}
