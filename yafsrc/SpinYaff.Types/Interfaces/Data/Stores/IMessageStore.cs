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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The data operations of <see cref="Message"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IMessageStore
{
    /// <summary>
    /// Checks if the User has replied to the specific topic.
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// Returns if true or not
    /// </returns>
    bool RepliedTopic(int topicId, int userId);

    /// <summary>
    /// The get message.
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// The <see cref="Tuple"/>.
    /// </returns>
    Message GetMessage(int messageId);

    /// <summary>
    /// The get message.
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// The <see cref="Tuple"/>.
    /// </returns>
    Tuple<Topic, Message, User, Forum> GetMessageAsTuple(int messageId);

    /// <summary>
    /// Gets the message with access.
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// The <see cref="Tuple"/>.
    /// </returns>
    Tuple<Topic, Message, User, Forum> GetMessageWithAccess(int messageId, int userId);

    /// <summary>
    /// Gets the deleted posts.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <returns>
    /// List of deleted posts.
    /// </returns>
    List<Tuple<Forum, Topic, Message>> GetDeletedMessages(int boardId);

    /// <summary>
    /// Get the (paged) deleted posts.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="pageIndex">
    /// The page index.
    /// </param>
    /// <param name="pageSize">
    /// The page size.
    /// </param>
    /// <returns>
    /// List of deleted Topics
    /// </returns>
    List<PagedMessage> GetDeletedMessagesPaged(int boardId, int pageIndex, int pageSize);

    /// <summary>
    /// Gets the Post List Paged
    /// </summary>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="updateViewCount">
    /// The update view count.
    /// </param>
    /// <param name="showDeleted">
    /// The show deleted.
    /// </param>
    /// <param name="sincePostedDate">
    /// The posted date.
    /// </param>
    /// <param name="toPostedDate">
    /// The to Posted Date.
    /// </param>
    /// <param name="pageIndex">
    /// The page index.
    /// </param>
    /// <param name="pageSize">
    /// The Page size.
    /// </param>
    /// <param name="messagePosition">
    /// The message Position.
    /// </param>
    /// <returns>
    /// Returns the Paged Post List
    /// </returns>
    List<PagedMessage> PostListPaged(int topicId, int userId, bool updateViewCount, bool showDeleted, DateTime sincePostedDate, DateTime toPostedDate, int pageIndex, int pageSize, int messagePosition);

    /// <summary>
    /// Gets the 10 Newest Posts of a Topic
    /// </summary>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    List<Tuple<Message, User>> LastPosts(int topicId);

    /// <summary>
    /// Gets all the post by a user.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <returns>
    /// Returns all the post by a user.
    /// </returns>
    IOrderedEnumerable<Message> GetAllUserMessages(int userId);

    /// <summary>
    /// Gets all the post by a user. (With Read Access of current Page User)
    /// </summary>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="pageUserId">
    /// The page User Id.
    /// </param>
    /// <param name="count">
    /// The count.
    /// </param>
    List<Tuple<Message, Topic, User>> GetAllUserMessagesWithAccess(int boardId, int userId, int pageUserId, int count);

    /// <summary>
    /// Gets all messages by forum as Typed Search Message List.
    /// </summary>
    /// <param name="forumId">
    ///     The forum Id.
    /// </param>
    /// <param name="topicTags"></param>
    /// <param name="changedSince">
    ///     Only the messages posted or edited after this time (utc), or all messages if not set.
    /// </param>
    /// <returns>
    /// Returns all Messages as Typed Search Message List
    /// </returns>
    IEnumerable<SearchMessage> GetAllSearchMessagesByForum(int forumId, List<Tag> topicTags, DateTime? changedSince = null);

    /// <summary>
    /// Approves the message.
    /// </summary>
    /// <param name="messageId">
    /// The message identifier.
    /// </param>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    Task ApproveAsync(int messageId, int forumId);

    /// <summary>
    /// Updates the flags.
    /// </summary>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="flags">The flags.</param>
    Task UpdateFlagsAsync(int messageId, int flags);

    /// <summary>
    /// Delete Message(s)
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="isModeratorChanged">
    /// The is moderator changed.
    /// </param>
    /// <param name="deleteReason">
    /// The delete reason.
    /// </param>
    /// <param name="deleteLinked">
    /// The delete linked.
    /// </param>
    /// <param name="eraseMessage">
    /// Delete Message from Db, only set IsDeleted flag
    /// </param>
    /// <param name="isTopicDeleteAction">
    /// Indicator if we delete the entire topic
    /// </param>
    Task DeleteAsync(int forumId, int topicId, Message message, bool isModeratorChanged, string deleteReason, bool deleteLinked, bool eraseMessage, bool isTopicDeleteAction = false);

    /// <summary>
    /// Restore Message(s)
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="restoreLinked">
    /// Restore the replies (quotes) of the message too.
    /// </param>
    Task RestoreAsync(int forumId, int topicId, Message message, bool restoreLinked = true);

    /// <summary>
    /// message move function
    /// </summary>
    /// <param name="oldTopic">
    /// The old topic.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="moveToTopicId">
    /// The move To Topic Id.
    /// </param>
    /// <param name="moveAll">
    /// The move all.
    /// </param>
    Task MoveAsync(Topic oldTopic, Message message, int moveToTopicId, bool moveAll);

    /// <summary>
    /// gets list of replies to message
    /// </summary>
    /// <param name="messageId">
    /// The message Id.
    /// </param>
    List<Message> Replies(int messageId);

    /// <summary>
    /// Finds the first Unread or Newest Message
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="messageId">
    /// The message Id.
    /// </param>
    /// <param name="lastRead">
    /// The last read.
    /// </param>
    /// <param name="showDeleted">
    /// The show Deleted.
    /// </param>
    (int MessagePosition, int MessageID) FindUnread(int topicId, int? messageId, DateTime lastRead, bool showDeleted);

    /// <summary>
    /// Copy current Message text over reported Message text.
    /// </summary>
    /// <param name="messageId">
    /// The message Id.
    /// </param>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    Task ReportResolveAsync(int messageId, int userId);

    /// <summary>
    /// Saves the new Message
    /// </summary>
    /// <param name="forum">
    /// The forum.
    /// </param>
    /// <param name="topic">
    /// The topic.
    /// </param>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="guestUserName">
    /// The guest user name.
    /// </param>
    /// <param name="ipAddress">
    /// The IP Address.
    /// </param>
    /// <param name="posted">
    /// The posted.
    /// </param>
    /// <param name="replyTo">
    /// The reply to.
    /// </param>
    /// <param name="flags">
    /// The Message flags.
    /// </param>
    /// <returns>
    /// Returns the Message ID
    /// </returns>
    Task<Message> SaveNewAsync(Forum forum, Topic topic, User user, string message, string guestUserName, string ipAddress, DateTime posted, int? replyTo, MessageFlags flags);

    /// <summary>
    /// The message_unapproved.
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    Task<List<Tuple<Topic, Message, User>>> UnapprovedAsync(int forumId);

    /// <summary>
    /// Updating the Message (Post)
    /// </summary>
    /// <param name="priority">
    /// The priority.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="description">
    /// The description.
    /// </param>
    /// <param name="status">
    /// The status.
    /// </param>
    /// <param name="styles">
    /// The styles.
    /// </param>
    /// <param name="subject">
    /// The subject.
    /// </param>
    /// <param name="reasonOfEdit">
    /// The reason of edit.
    /// </param>
    /// <param name="isModeratorChanged">
    /// The is moderator changed.
    /// </param>
    /// <param name="overrideApproval">
    /// The override approval.
    /// </param>
    /// <param name="topic">
    /// The Topic
    /// </param>
    /// <param name="originalMessage">
    /// The original Message.
    /// </param>
    /// <param name="originalMessageUser">
    /// The Original Message User.
    /// </param>
    /// <param name="editedBy">
    /// UserId of who edited the message.
    /// </param>
    /// <param name="forum">
    /// The Forum.
    /// </param>
    Task UpdateAsync(short? priority, string message, string description, string status, string styles, string subject, string reasonOfEdit, bool isModeratorChanged, bool overrideApproval, Topic topic, Message originalMessage, Forum forum, User originalMessageUser, int editedBy, bool isPossibleSpam = false);

    /// <summary>
    /// Gets the user last posted date time.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="ip">Only the posts of this address (all guests are the same user), null for all posts.</param>
    /// <returns>System.Nullable&lt;System.DateTime&gt;.</returns>
    DateTime? GetUserLastPosted(int userId, string ip = null);

    /// <summary>
    /// Counts the posts of a user again (approved, not deleted, not in test forums), e.g. after a topic was
    /// deleted.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    Task UpdateUserPostCountAsync(int userId);

    /// <summary>
    /// Updates the search index entries of the posts of a topic after the topic or posts were moved: the entries
    /// keep the topic and the forum, the read access is checked with the forum of the entry (a topic moved to a
    /// forum the users can't read was still found).
    /// </summary>
    /// <param name="topicId">The topic identifier.</param>
    Task UpdateSearchIndexOfTopicAsync(int topicId);

    /// <summary>
    /// Gets the time of the newest post of a topic before a time, or the time of the first post when
    /// <paramref name="before"/> is null (mark as unread, upstream YAF.NET 94c5534589).
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <param name="before">The time, or <c>null</c> for the first post.</param>
    /// <returns>The time, <c>null</c> when there is no such post.</returns>
    Task<DateTime?> GetPostedTimeAsync(int topicId, DateTime? before);

    /// <summary>
    /// Gets the approved, not deleted posts of a board since a time: the time, the forum and whether it is the first
    /// post of its topic (the activity charts of the admin dashboard, upstream YAF.NET 4841c049e9 and 2679228a4a).
    /// </summary>
    /// <param name="boardId">The board.</param>
    /// <param name="since">The first time (UTC).</param>
    /// <returns>One entry for every post.</returns>
    Task<List<(DateTime Posted, int ForumId, bool IsFirst)>> GetPostActivityAsync(int boardId, DateTime since);
}
