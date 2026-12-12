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

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// Reading topics and their posts: what a custom page shows as the "discussion" of a topic.
/// The methods with an actor return nothing (<c>null</c> / empty) when the actor cannot read the forum. The methods
/// that only take ids (the messages, replies, revisions and tags of the posting pages, the cached topics of a forum)
/// do not check the access: the caller has checked the forum already.
/// </summary>
public interface ITopicQueryService
{
    /// <summary>
    /// Gets a topic the actor can read.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The topic, <c>null</c> when it does not exist or the actor cannot read it.</returns>
    Task<Topic> GetTopicAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Checks if the actor sees deleted posts in a forum: admins, moderators of the forum, or everybody
    /// when the board shows deleted messages to all.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>Returns if deleted posts are shown.</returns>
    Task<bool> ShowDeletedAsync(IForumActor actor, int forumId);

    /// <summary>
    /// Gets a page of the posts of a topic.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="pageIndex">The page (0-based).</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="messagePosition">The position of a message whose page is loaded instead (-1 for none).</param>
    /// <param name="countView">Count the view of the topic.</param>
    /// <param name="showDeleted">Show deleted posts; <c>null</c> for the rule of <see cref="ShowDeletedAsync"/>.</param>
    /// <returns>The posts (empty when the actor cannot read the topic).</returns>
    Task<List<PagedMessage>> GetPostsAsync(
        IForumActor actor,
        int topicId,
        int pageIndex,
        int pageSize,
        int messagePosition = -1,
        bool countView = false,
        bool? showDeleted = null);

    /// <summary>
    /// Whether a topic has no visible post because its posts wait for the approval of a moderator (a new topic in a
    /// moderated forum, or a topic whose only post the spam check held back).
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>Whether the topic has posts waiting for approval and no approved post (false when the actor cannot read the topic).</returns>
    Task<bool> IsAwaitingApprovalAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Finds a message of a topic and its position: the given message, or the first message posted after
    /// <paramref name="lastRead"/> (the first unread one).
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="messageId">The message, or <c>null</c> for the first unread one.</param>
    /// <param name="lastRead">The time the actor last read the topic.</param>
    /// <returns>The position and id of the message (id 0 when there is none or the actor cannot read the topic).</returns>
    Task<(int MessagePosition, int MessageID)> FindMessageAsync(
        IForumActor actor,
        int topicId,
        int? messageId,
        DateTime lastRead);

    /// <summary>
    /// Marks the notifications (activity stream) of a topic as seen (members with the activity stream only).
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="topicId">The topic.</param>
    void MarkTopicNotificationsSeen(IForumActor actor, int topicId);

    /// <summary>
    /// Marks the notification (activity stream) of a message as seen (members with the activity stream only).
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="messageId">The message.</param>
    void MarkMessageNotificationSeen(IForumActor actor, int messageId);

    /// <summary>
    /// Gets the next or previous topic of the forum.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="next">The next (<c>true</c>) or the previous topic.</param>
    /// <returns>The topic, or <c>null</c>.</returns>
    Task<Topic> GetAdjacentTopicAsync(IForumActor actor, int topicId, bool next);

    /// <summary>
    /// Gets a page of the (not announcement) topics of a forum.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="forumId">The forum.</param>
    /// <param name="since">Only topics with posts since this time.</param>
    /// <param name="pageIndex">The page (0-based).</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The topics (empty when the actor cannot read the forum).</returns>
    Task<List<PagedTopic>> GetTopicsAsync(IForumActor actor, int forumId, DateTime since, int pageIndex, int pageSize);

    /// <summary>
    /// Gets a page of the announcements of a forum.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="forumId">The forum.</param>
    /// <param name="pageIndex">The page (0-based).</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The announcements (empty when the actor cannot read the forum).</returns>
    Task<List<PagedTopic>> GetAnnouncementsAsync(IForumActor actor, int forumId, int pageIndex, int pageSize);

    /// <summary>
    /// Gets a page of the topics of a list of the actor (the topics page of the account: active, unanswered,
    /// watched or own topics) in the forums the actor can read.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="mode">The list.</param>
    /// <param name="since">The topics since this date.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The topics (empty for an unknown list).</returns>
    List<PagedTopic> GetTopicList(IForumActor actor, TopicListMode mode, DateTime since, int pageIndex, int pageSize);

    /// <summary>
    /// Checks if the actor can list the topics of a forum to move a post (admins and moderators of the forum, only
    /// forums of the board).
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>If the actor can list the topics.</returns>
    bool CanListMoveTargets(IForumActor actor, int forumId);

    /// <summary>
    /// Gets all topics of a forum (cached for five minutes; the search of the move dialog).
    /// </summary>
    /// <param name="forumId">The forum.</param>
    /// <returns>The topics.</returns>
    List<Topic> GetForumTopicsCached(int forumId);

    /// <summary>
    /// Gets a page of the topics of a forum, of all times (the move dialog).
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="forumId">The forum.</param>
    /// <param name="pageIndex">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The topics.</returns>
    List<PagedTopic> GetForumTopicsPaged(IForumActor actor, int forumId, int pageIndex, int pageSize);

    /// <summary>
    /// Gets the tags of the board of the actor (not cached).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The tags.</returns>
    Task<List<Tag>> GetBoardTagsAsync(IForumActor actor);

    /// <summary>
    /// Gets the revisions of a message (the message history page); the revisions older than the days to log are
    /// deleted first.
    /// </summary>
    /// <param name="messageId">The message.</param>
    /// <param name="daysToLog">The days the revisions are kept.</param>
    /// <returns>The revisions.</returns>
    List<MessageHistoryTopic> GetMessageRevisions(int messageId, int daysToLog);

    /// <summary>
    /// Gets whether the actor can read a message (its forum).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message.</param>
    /// <returns><c>true</c> when the message is found with read access.</returns>
    bool CanReadMessage(IForumActor actor, int messageId);

    /// <summary>
    /// Gets the replies to a message (the replies that quote or answer it).
    /// </summary>
    /// <param name="messageId">The message.</param>
    /// <returns>The replies.</returns>
    List<Message> GetReplies(int messageId);

    /// <summary>
    /// Gets the tags of a topic.
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>The topic tags with their tag.</returns>
    List<Tuple<TopicTag, Tag>> GetTopicTags(int topicId);

    /// <summary>
    /// Gets a message (the quoted message of a reply).
    /// </summary>
    /// <param name="messageId">The message.</param>
    /// <returns>The message, or <c>null</c>.</returns>
    Message GetMessage(int messageId);

    /// <summary>
    /// Gets messages by their ids (the multi quote list).
    /// </summary>
    /// <param name="messageIds">The messages.</param>
    /// <returns>The found messages.</returns>
    List<Message> GetMessages(IEnumerable<int> messageIds);

    /// <summary>
    /// Gets the latest posts of a topic with their authors (shown below the reply editor). The access is not checked.
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>The posts with their authors.</returns>
    List<Tuple<Message, User>> GetLatestPosts(int topicId);

    /// <summary>
    /// Gets the active discussions of the board of the actor (the latest topics of the forums the actor can read,
    /// of one category or of all). The lists of the guests are cached per category.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="categoryId">The category, 0 for all.</param>
    /// <returns>The latest topics.</returns>
    List<LatestTopic> GetActiveDiscussions(IForumActor actor, int categoryId);
}
