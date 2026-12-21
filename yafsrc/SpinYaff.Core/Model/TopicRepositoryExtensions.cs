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

namespace SpinYaff.Core.Model;

using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Data;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
///     The Topic repository extensions.
/// </summary>
public static class TopicRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<Topic> repository)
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
        public Task<Topic> GetTopicFromMessageAsync(int messageId)
        {
            return repository.Stores.Get<ITopicStore>().GetTopicFromMessageAsync(messageId);
        }

        /// <summary>
        /// Attach a Poll to a Topic
        /// </summary>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        /// <param name="pollId">
        /// The poll id.
        /// </param>
        public void AttachPoll(int topicId, int pollId)
        {
            repository.Stores.Get<ITopicStore>().AttachPoll(topicId, pollId);
        }

        /// <summary>
        /// Sets the answer message.
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        /// <param name="messageId">The message identifier.</param>
        public Task SetAnswerMessageAsync(int topicId, int messageId)
        {
            return repository.Stores.Get<ITopicStore>().SetAnswerMessageAsync(topicId, messageId);
        }

        /// <summary>
        /// Removes answer message.
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        public Task RemoveAnswerMessageAsync(int topicId)
        {
            return repository.Stores.Get<ITopicStore>().RemoveAnswerMessageAsync(topicId);
        }

        /// <summary>
        /// Gets the answer message.
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        /// <returns>Returns the Answer Message identifier</returns>
        public int? GetAnswerMessage(int topicId)
        {
            return repository.Stores.Get<ITopicStore>().GetAnswerMessage(topicId);
        }

        /// <summary>
        /// Locks/Unlock the topic.
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        /// <param name="flags">The topic flags.</param>
        public void Lock(int topicId, int flags)
        {
            repository.Stores.Get<ITopicStore>().Lock(topicId, flags);
        }

        /// <summary>
        /// Restores a deleted topic with its first post (Admin > Restore, an accepted appeal).
        /// </summary>
        /// <param name="topic">The topic.</param>
        /// <returns>A task.</returns>
        public async Task RestoreAsync(Topic topic)
        {
            var firstMessage = await BoardContext.Current.GetRepository<Message>()
                                   .GetSingleAsync(m => m.TopicID == topic.ID && m.Position == 0);

            if (firstMessage != null)
            {
                await BoardContext.Current.GetRepository<Message>().RestoreAsync(topic.ForumID, topic.ID, firstMessage);
            }

            var flags = topic.TopicFlags;

            flags.IsDeleted = false;

            await repository.UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, t => t.ID == topic.ID);

            // the links of the moved topic in the old forums were deleted with it
            await repository.UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, t => t.TopicMovedID == topic.ID);
        }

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
        public List<PagedTopic> ListUnansweredPaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead)
        {
            return repository.Stores.Get<ITopicStore>().ListUnansweredPaged(pageUserId, sinceDate, toDate, pageIndex, pageSize, findLastRead);
        }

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
        public List<PagedTopic> ListActivePaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead)
        {
            return repository.Stores.Get<ITopicStore>().ListActivePaged(pageUserId, sinceDate, toDate, pageIndex, pageSize, findLastRead);
        }

        /// <inheritdoc cref="ITopicStore.ListUnreadPaged"/>
        public List<PagedTopic> ListUnreadPaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead)
        {
            return repository.Stores.Get<ITopicStore>().ListUnreadPaged(pageUserId, sinceDate, toDate, pageIndex, pageSize, findLastRead);
        }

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
        public List<PagedTopic> ListWatchedPaged(int userId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead = false)
        {
            return repository.Stores.Get<ITopicStore>().ListWatchedPaged(userId, sinceDate, toDate, pageIndex, pageSize, findLastRead);
        }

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
        public List<PagedTopic> ListByUserPaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead = false)
        {
            return repository.Stores.Get<ITopicStore>().ListByUserPaged(pageUserId, sinceDate, toDate, pageIndex, pageSize, findLastRead);
        }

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
        public Task<int> CreateByMessageAsync(int messageId, int forumId, string newTopicSubject)
        {
            return repository.Stores.Get<ITopicStore>().CreateByMessageAsync(messageId, forumId, newTopicSubject);
        }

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
        public List<Tuple<Message, Topic, User>> RssLatest(int boardId, int numOfPostsToRetrieve, int pageUserId)
        {
            return repository.Stores.Get<ITopicStore>().RssLatest(boardId, numOfPostsToRetrieve, pageUserId);
        }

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
        public List<LatestTopic> RssList(int forumId, int pageUserId, int topicLimit)
        {
            return repository.Stores.Get<ITopicStore>().RssList(forumId, pageUserId, topicLimit);
        }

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
        public List<LatestTopic> Latest(int boardId, int categoryId, int numOfPostsToRetrieve, int pageUserId, bool showNoCountPosts, bool findLastRead, int sortOrder = 0)
        {
            return repository.Stores.Get<ITopicStore>().Latest(boardId, categoryId, numOfPostsToRetrieve, pageUserId, showNoCountPosts, findLastRead, sortOrder);
        }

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
        public List<PagedTopic> ListPaged(int forumId, int userId, DateTime? sinceDate, int pageIndex, int pageSize, bool findLastRead)
        {
            return repository.Stores.Get<ITopicStore>().ListPaged(forumId, userId, sinceDate, pageIndex, pageSize, findLastRead);
        }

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
        public List<PagedTopic> ListPaged(int userId, int pageIndex, int pageSize, bool findLastRead, Expression<Func<Topic, ActiveAccess, Category, bool>> whereCriteria)
        {
            return repository.Stores.Get<ITopicStore>().ListPaged(userId, pageIndex, pageSize, findLastRead, whereCriteria);
        }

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
        public List<PagedTopic> ListAnnouncementsPaged(int forumId, int userId, int pageIndex, int pageSize, bool findLastRead)
        {
            return repository.Stores.Get<ITopicStore>().ListAnnouncementsPaged(forumId, userId, pageIndex, pageSize, findLastRead);
        }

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
        public Task<Tuple<Topic, Message>> SaveNewAsync(Forum forum, string subject, string status, string styles, string description, string message, User user, short priority, string userName, string userDisplayName, string ip, DateTime posted, MessageFlags flags)
        {
            return repository.Stores.Get<ITopicStore>().SaveNewAsync(forum, subject, status, styles, description, message, user, priority, userName, userDisplayName, ip, posted, flags);
        }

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
        public Task MoveAsync(int topicId, int oldForumId, int newForumId, bool showMoved, int linkDays)
        {
            return repository.Stores.Get<ITopicStore>().MoveAsync(topicId, oldForumId, newForumId, showMoved, linkDays);
        }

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
        public Task MoveAsync(Topic topic, int oldForumId, int newForumId, bool showMoved, int linkDays)
        {
            return repository.Stores.Get<ITopicStore>().MoveAsync(topic, oldForumId, newForumId, showMoved, linkDays);
        }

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
        public Task<int> PruneAsync(int boardId, int forumId, int days, bool permDelete)
        {
            return repository.Stores.Get<ITopicStore>().PruneAsync(boardId, forumId, days, permDelete);
        }

        /// <summary>
        /// Delete Topic
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        public Task DeleteAsync(int forumId, int topicId)
        {
            return repository.Stores.Get<ITopicStore>().DeleteAsync(forumId, topicId);
        }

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
        public Task DeleteAsync(int forumId, int topicId, bool eraseTopic)
        {
            return repository.Stores.Get<ITopicStore>().DeleteAsync(forumId, topicId, eraseTopic);
        }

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
        public bool CheckForDuplicate(string topicSubject, int? topicId = null)
        {
            return repository.Stores.Get<ITopicStore>().CheckForDuplicate(topicSubject, topicId);
        }

        /// <summary>
        /// The find next topic.
        /// </summary>
        /// <param name="currentTopic">
        /// The current topic.
        /// </param>
        /// <returns>
        /// The <see cref="Topic"/>.
        /// </returns>
        public Topic FindNext(Topic currentTopic)
        {
            return repository.Stores.Get<ITopicStore>().FindNext(currentTopic);
        }

        /// <summary>
        /// The find previous topic.
        /// </summary>
        /// <param name="currentTopic">
        /// The current topic.
        /// </param>
        /// <returns>
        /// The <see cref="Topic"/>.
        /// </returns>
        public Topic FindPrevious(Topic currentTopic)
        {
            return repository.Stores.Get<ITopicStore>().FindPrevious(currentTopic);
        }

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
        public List<Topic> SimpleList(int startId = 0, int limit = 500)
        {
            return repository.Stores.Get<ITopicStore>().SimpleList(startId, limit);
        }

        /// <summary>
        /// Un-encode All Topics and Subjects
        /// </summary>
        /// <param name="decodeTopicFunc">
        /// The decode topic function
        /// </param>
        public void UnEncodeAllTopicsSubjects(Func<string, string> decodeTopicFunc)
        {
            repository.Stores.Get<ITopicStore>().UnEncodeAllTopicsSubjects(decodeTopicFunc);
        }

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
        public Task<List<Tuple<Forum, Topic>>> GetDeletedTopicsAsync(int boardId, string filter)
        {
            return repository.Stores.Get<ITopicStore>().GetDeletedTopicsAsync(boardId, filter);
        }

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
        public List<PagedTopic> GetDeletedTopicsPaged(int boardId, string filter, int pageIndex, int pageSize)
        {
            return repository.Stores.Get<ITopicStore>().GetDeletedTopicsPaged(boardId, filter, pageIndex, pageSize);
        }

        /// <summary>
        /// Updates the Forum Last Post.
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        public Task UpdateLastPostAsync(int topicId)
        {
            return repository.Stores.Get<ITopicStore>().UpdateLastPostAsync(topicId);
        }

        /// <summary>
        /// Get Topic with References
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <returns>
        /// Returns topic with references
        /// </returns>
        public Topic GetTopic(int topicId)
        {
            return repository.Stores.Get<ITopicStore>().GetTopic(topicId);
        }
    }
}