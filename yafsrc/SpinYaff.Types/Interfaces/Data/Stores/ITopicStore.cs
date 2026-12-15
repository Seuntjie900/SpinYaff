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
using System.Linq.Expressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The data operations of <see cref="Topic"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface ITopicStore
{
    /// <summary>
    /// Get the Topic From Message.
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// The <see cref="Topic"/>.
    /// </returns>
    Task<Topic> GetTopicFromMessageAsync(int messageId);

    /// <summary>
    /// Attach a Poll to a Topic
    /// </summary>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="pollId">
    /// The poll id.
    /// </param>
    void AttachPoll(int topicId, int pollId);

    /// <summary>
    /// Sets the answer message.
    /// </summary>
    /// <param name="topicId">The topic identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    Task SetAnswerMessageAsync(int topicId, int messageId);

    /// <summary>
    /// Removes answer message.
    /// </summary>
    /// <param name="topicId">The topic identifier.</param>
    Task RemoveAnswerMessageAsync(int topicId);

    /// <summary>
    /// Gets the answer message.
    /// </summary>
    /// <param name="topicId">The topic identifier.</param>
    /// <returns>Returns the Answer Message identifier</returns>
    int? GetAnswerMessage(int topicId);

    /// <summary>
    /// Locks/Unlock the topic.
    /// </summary>
    /// <param name="topicId">The topic identifier.</param>
    /// <param name="flags">The topic flags.</param>
    void Lock(int topicId, int flags);

    /// <summary>
    /// Returns topics which have no replies.
    /// </summary>
    /// <param name="pageUserId">
    /// The page user id.
    /// </param>
    /// <param name="sinceDate">
    /// The since Date.
    /// </param>
    /// <param name="toDate">
    /// The to Date.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    /// <param name="findLastRead">
    /// Indicates if the Table should contain the last Access Date
    /// </param>
    /// <returns>
    /// Returns the List with the Topics
    /// </returns>
    List<PagedTopic> ListUnansweredPaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead);

    /// <summary>
    /// Lists the Active Topics
    /// </summary>
    /// <param name="pageUserId">
    /// The page user id.
    /// </param>
    /// <param name="sinceDate">
    /// The since Date.
    /// </param>
    /// <param name="toDate">
    /// The to Date.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    /// <param name="findLastRead">
    /// Indicates if the Table should contain the last Access Date
    /// </param>
    /// <returns>
    /// Returns the Active Topics
    /// </returns>
    List<PagedTopic> ListActivePaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead);

    /// <summary>
    /// Gets the topics with posts the user has not read yet: the active topics whose last post is newer than the
    /// read tracking of the topic and of its forum in the database (upstream YAF.NET a43673c6bb).
    /// </summary>
    /// <param name="pageUserId">The user.</param>
    /// <param name="sinceDate">The topics with a post since.</param>
    /// <param name="toDate">The topics with a post until.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="findLastRead">Read the last access dates of the user.</param>
    /// <returns>The unread topics.</returns>
    List<PagedTopic> ListUnreadPaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead);

    /// <summary>
    /// List all Topics Watched by a user
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="sinceDate">
    /// The since Date.
    /// </param>
    /// <param name="toDate">
    /// The to Date.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    /// <param name="findLastRead">
    /// Indicates if the Table should contain the last Access Date
    /// </param>
    /// <returns>
    /// Returns the List with the Topics Watched by a user
    /// </returns>
    List<PagedTopic> ListWatchedPaged(int userId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead = false);

    /// <summary>
    /// Gets all topics where the page User id has posted
    /// </summary>
    /// <param name="pageUserId">
    /// The page user id.
    /// </param>
    /// <param name="sinceDate">
    /// The since Date.
    /// </param>
    /// <param name="toDate">
    /// The to Date.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    /// <param name="findLastRead">
    /// Indicates if the Table should contain the last Access Date
    /// </param>
    /// <returns>
    /// Returns the List with the User Topics
    /// </returns>
    List<PagedTopic> ListByUserPaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead = false);

    /// <summary>
    /// Create New Topic By Message.
    /// </summary>
    /// <param name="messageId">
    /// The message Id.
    /// </param>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    /// <param name="newTopicSubject">
    /// The new topic subject.
    /// </param>
    /// <returns>
    /// Returns the new Topic ID
    /// </returns>
    Task<int> CreateByMessageAsync(int messageId, int forumId, string newTopicSubject);

    /// <summary>
    /// Get the Latest Topics for the RSS Feed.
    /// </summary>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="numOfPostsToRetrieve">
    /// The number of posts to retrieve.
    /// </param>
    /// <param name="pageUserId">
    /// The page UserId id.
    /// </param>
    /// <returns>
    /// Returns the Latest Topics for the RSS Feed.
    /// </returns>
    List<Tuple<Message, Topic, User>> RssLatest(int boardId, int numOfPostsToRetrieve, int pageUserId);

    /// <summary>
    /// Gets all Topics for an RSS Feed of specified forum id.
    /// </summary>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    /// <param name="pageUserId">
    /// The page User Id.
    /// </param>
    /// <param name="topicLimit">
    /// The topic limit.
    /// </param>
    /// <returns>
    /// Returns all Topics for an RSS Feed of specified forum id.
    /// </returns>
    List<LatestTopic> RssList(int forumId, int pageUserId, int topicLimit);

    /// <summary>
    /// Get the Latest Topics
    /// </summary>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="categoryId">
    /// The category Id.
    /// </param>
    /// <param name="numOfPostsToRetrieve">
    /// The number of posts to retrieve.
    /// </param>
    /// <param name="pageUserId">
    /// The page UserId id.
    /// </param>
    /// <param name="showNoCountPosts">
    /// The show No Count Posts.
    /// </param>
    /// <param name="findLastRead">
    /// Indicates if the Table should contain the last Access Date
    /// </param>
    /// <param name="sortOrder">
    /// The sort Order 0 == LastPosted, 1 == Views, 2 == Number of Posts.
    /// </param>
    /// <returns>
    /// The List of Latest Topics
    /// </returns>
    List<LatestTopic> Latest(int boardId, int categoryId, int numOfPostsToRetrieve, int pageUserId, bool showNoCountPosts, bool findLastRead, int sortOrder = 0);

    /// <summary>
    /// Gets the paged Topic List
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="sinceDate">
    /// The since Date.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    /// <param name="findLastRead">
    /// Indicates if the list should contain the last Access Date
    /// </param>
    /// <returns>
    /// Returns the paged Topic List
    /// </returns>
    List<PagedTopic> ListPaged(int forumId, int userId, DateTime? sinceDate, int pageIndex, int pageSize, bool findLastRead);

    /// <summary>
    /// Gets the paged Topic List
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    /// <param name="findLastRead">
    /// Indicates if the list should contain the last Access Date
    /// </param>
    /// <param name="whereCriteria">
    /// The where Criteria.
    /// </param>
    /// <returns>
    /// Returns the paged Topic List
    /// </returns>
    List<PagedTopic> ListPaged(int userId, int pageIndex, int pageSize, bool findLastRead, Expression<Func<Topic, ActiveAccess, Category, bool>> whereCriteria);

    /// <summary>
    /// Get the Paged Announcements Topics
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    /// <param name="findLastRead">
    /// Indicates if the list should Contain the last Access Date
    /// </param>
    /// <returns>
    /// Returns the Paged Announcements Topics
    /// </returns>
    List<PagedTopic> ListAnnouncementsPaged(int forumId, int userId, int pageIndex, int pageSize, bool findLastRead);

    /// <summary>
    /// The topic_save.
    /// </summary>
    /// <param name="forum">
    /// The forum.
    /// </param>
    /// <param name="subject">
    /// The subject.
    /// </param>
    /// <param name="status">
    /// The status.
    /// </param>
    /// <param name="styles">
    /// The styles.
    /// </param>
    /// <param name="description">
    /// The description.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="priority">
    /// The priority.
    /// </param>
    /// <param name="userName">
    /// The user name.
    /// </param>
    /// <param name="userDisplayName">
    /// The user Display Name.
    /// </param>
    /// <param name="ip">
    /// The IP Address.
    /// </param>
    /// <param name="posted">
    /// The posted.
    /// </param>
    /// <param name="flags">
    /// The flags.
    /// </param>
    /// <returns>
    /// Returns the Topic
    /// </returns>
    Task<Tuple<Topic, Message>> SaveNewAsync(Forum forum, string subject, string status, string styles, string description, string message, User user, short priority, string userName, string userDisplayName, string ip, DateTime posted, MessageFlags flags);

    /// <summary>
    /// Move the Topic.
    /// </summary>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="oldForumId">
    /// The old Forum Id.
    /// </param>
    /// <param name="newForumId">
    /// The new Forum Id.
    /// </param>
    /// <param name="showMoved">
    /// The show moved.
    /// </param>
    /// <param name="linkDays">
    /// The link Days.
    /// </param>
    Task MoveAsync(int topicId, int oldForumId, int newForumId, bool showMoved, int linkDays);

    /// <summary>
    /// Move the Topic.
    /// </summary>
    /// <param name="topic">
    /// The topic.
    /// </param>
    /// <param name="oldForumId">
    /// The old Forum Id.
    /// </param>
    /// <param name="newForumId">
    /// The new Forum Id.
    /// </param>
    /// <param name="showMoved">
    /// The show moved.
    /// </param>
    /// <param name="linkDays">
    /// The link Days.
    /// </param>
    Task MoveAsync(Topic topic, int oldForumId, int newForumId, bool showMoved, int linkDays);

    /// <summary>
    /// Deletes the topics that had no new posts for the given number of days
    /// (sticky and persistent topics are kept).
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="forumId">
    /// The forum id, 0 for all forums of the board.
    /// </param>
    /// <param name="days">
    /// The days.
    /// </param>
    /// <param name="permDelete">
    /// Erase the topics instead of flagging them as deleted.
    /// </param>
    /// <returns>
    /// The number of pruned topics.
    /// </returns>
    Task<int> PruneAsync(int boardId, int forumId, int days, bool permDelete);

    /// <summary>
    /// Delete Topic
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    Task DeleteAsync(int forumId, int topicId);

    /// <summary>
    /// Delete Topic
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="eraseTopic">
    /// The erase topic.
    /// </param>
    Task DeleteAsync(int forumId, int topicId, bool eraseTopic);

    /// <summary>
    /// The check for duplicate topic.
    /// </summary>
    /// <param name="topicSubject">
    /// The topic subject.
    /// </param>
    /// <param name="topicId">
    /// The topic id of an edited topic, the topic itself doesn't count.
    /// </param>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    bool CheckForDuplicate(string topicSubject, int? topicId = null);

    /// <summary>
    /// The find next topic.
    /// </summary>
    /// <param name="currentTopic">
    /// The current topic.
    /// </param>
    /// <returns>
    /// The <see cref="Topic"/>.
    /// </returns>
    Topic FindNext(Topic currentTopic);

    /// <summary>
    /// The find previous topic.
    /// </summary>
    /// <param name="currentTopic">
    /// The current topic.
    /// </param>
    /// <returns>
    /// The <see cref="Topic"/>.
    /// </returns>
    Topic FindPrevious(Topic currentTopic);

    /// <summary>
    /// The simple list.
    /// </summary>
    /// <param name="startId">
    /// The start id.
    /// </param>
    /// <param name="limit">
    /// The limit.
    /// </param>
    /// <returns>
    /// Returns Topic List
    /// </returns>
    List<Topic> SimpleList(int startId = 0, int limit = 500);

    /// <summary>
    /// Un-encode All Topics and Subjects
    /// </summary>
    /// <param name="decodeTopicFunc">
    /// The decode topic function
    /// </param>
    void UnEncodeAllTopicsSubjects(Func<string, string> decodeTopicFunc);

    /// <summary>
    /// Get Deleted Topics
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="filter">
    /// The filter.
    /// </param>
    /// <returns>
    /// Returns the list of Deleted Topics
    /// </returns>
    Task<List<Tuple<Forum, Topic>>> GetDeletedTopicsAsync(int boardId, string filter);

    /// <summary>
    /// Get Deleted Topics paged.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="filter">
    /// The filter.
    /// </param>
    /// <param name="pageIndex">
    /// The page index.
    /// </param>
    /// <param name="pageSize">
    /// The page size.
    /// </param>
    List<PagedTopic> GetDeletedTopicsPaged(int boardId, string filter, int pageIndex, int pageSize);

    /// <summary>
    /// Updates the Forum Last Post.
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    Task UpdateLastPostAsync(int topicId);

    /// <summary>
    /// Get Topic with References
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <returns>
    /// Returns topic with references
    /// </returns>
    Topic GetTopic(int topicId);
}
