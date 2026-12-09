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
using System.Threading.Tasks;
using System.Web;

using SpinYaff.Core.Data;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The Forum Repository Extensions
/// </summary>
public static class ForumRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<Forum> repository)
    {
        /// <summary>
        /// Saves a Forum or if forumId is null creates a new Forum
        /// </summary>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        /// <param name="categoryId">
        /// The category id.
        /// </param>
        /// <param name="parentId">
        /// The parent id.
        /// </param>
        /// <param name="name">
        /// The name.
        /// </param>
        /// <param name="description">
        /// The description.
        /// </param>
        /// <param name="sortOrder">
        /// The sort order.
        /// </param>
        /// <param name="locked">
        /// The locked.
        /// </param>
        /// <param name="hidden">
        /// The hidden.
        /// </param>
        /// <param name="isTest">
        /// The is test.
        /// </param>
        /// <param name="moderated">
        /// The moderated.
        /// </param>
        /// <param name="moderatedPostCount">
        /// The moderated post count.
        /// </param>
        /// <param name="isModeratedNewTopicOnly">
        /// The is moderated new topic only.
        /// </param>
        /// <param name="remoteUrl">
        /// The remote url.
        /// </param>
        /// <param name="themeUrl">
        /// The theme url.
        /// </param>
        /// <param name="imageUrl">
        /// The image url.
        /// </param>
        /// <param name="styles">
        /// The styles.
        /// </param>
        /// <returns>
        /// The <see cref="int"/>.
        /// </returns>
        public int Save(int? forumId, int categoryId, int? parentId, string name, string description, int sortOrder, bool locked, bool hidden, bool isTest, bool moderated, int? moderatedPostCount, bool isModeratedNewTopicOnly, string remoteUrl, string themeUrl, string imageUrl, string styles)
        {
            return repository.Stores.Get<IForumStore>().Save(forumId, categoryId, parentId, name, description, sortOrder, locked, hidden, isTest, moderated, moderatedPostCount, isModeratedNewTopicOnly, remoteUrl, themeUrl, imageUrl, styles);
        }

        /// <summary>
        /// Checks if selected forum has already sub forums
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <returns>
        /// The <see cref="bool"/>.
        /// </returns>
        public bool IsParentsChecker(int forumId)
        {
            return repository.Stores.Get<IForumStore>().IsParentsChecker(forumId);
        }

        /// <summary>
        /// Checks if a forum would be its own (indirect) parent: the new parent is the forum itself
        /// or one of its sub forums (the forums would be a loop).
        /// </summary>
        /// <param name="forumId">The forum identifier.</param>
        /// <param name="parentId">The new parent forum identifier.</param>
        /// <returns>Returns if the parent is the forum or one of its sub forums.</returns>
        public bool IsOwnSubForum(int forumId, int parentId)
        {
            return repository.Stores.Get<IForumStore>().IsOwnSubForum(forumId, parentId);
        }

        /// <summary>
        /// Lists all forums by Board Id
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <returns>
        /// Returns all Forums for the selected Board Id
        /// </returns>
        public List<Tuple<Category,Forum>> ListAll(int boardId)
        {
            return repository.Stores.Get<IForumStore>().ListAll(boardId);
        }

        /// <summary>
        /// Lists all forums accessible to a user
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <returns>
        /// Returns all forums accessible to a user
        /// </returns>
        public List<Tuple<Forum, Category, ActiveAccess>> ListAllWithAccess(int boardId, int userId)
        {
            return repository.Stores.Get<IForumStore>().ListAllWithAccess(boardId, userId);
        }

        /// <summary>
        /// Lists the forums of a category that can be the parent of a forum: all forums of the category (also of an
        /// inactive category) as a tree, indented per level, without the forum and its sub forums.
        /// </summary>
        /// <param name="categoryId">The category identifier.</param>
        /// <param name="forumId">The edited forum (null for a new forum).</param>
        /// <returns>The forums in the order of the tree.</returns>
        public List<ForumSorted> ListParentForums(int categoryId, int? forumId)
        {
            return repository.Stores.Get<IForumStore>().ListParentForums(categoryId, forumId);
        }

        /// <summary>
        /// Lists all forums within a given category
        /// </summary>
        /// <param name="categoryId">
        /// The category ID.
        /// </param>
        /// <returns>
        /// Returns Sorted Forums
        /// </returns>
        public List<ForumSorted> ListAllFromCategory(int categoryId)
        {
            return repository.Stores.Get<IForumStore>().ListAllFromCategory(categoryId);
        }

        /// <summary>
        /// Gets the forum list all sorted, with Access and paged, by search term
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="searchTerm">
        /// Filter Forums by Search Term
        /// </param>
        /// <returns>
        /// Returns all Sorted Forums
        /// </returns>
        public List<SelectGroup> ListAllSorted(int boardId, int userId, string searchTerm)
        {
            return repository.Stores.Get<IForumStore>().ListAllSorted(boardId, userId, searchTerm);
        }

        /// <summary>
        /// Gets the forum list all sorted, with Access and paged, by search term
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="forumId">
        /// Filter Forums by forum Id
        /// </param>
        /// <returns>
        /// Return the selected forum as Select Group
        /// </returns>
        public List<SelectGroup> ListAllSorted(int boardId, int userId, int forumId)
        {
            return repository.Stores.Get<IForumStore>().ListAllSorted(boardId, userId, forumId);
        }

        /// <summary>
        /// Gets the forum list all sorted, with Access and paged.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="pageIndex">
        /// The page index
        /// </param>
        /// <param name="pageSize">
        /// The page size
        /// </param>
        /// <param name="pager">
        /// the pager
        /// </param>
        /// <returns>
        /// Returns Paged list of forums
        /// </returns>
        public List<SelectGroup> ListAllSorted(int boardId, int userId, int pageIndex, int pageSize, out Paging pager)
        {
            return repository.Stores.Get<IForumStore>().ListAllSorted(boardId, userId, pageIndex, pageSize, out pager);
        }

        /// <summary>
        /// Lists all forums
        /// </summary>
        /// <param name="boardId">
        /// The Board ID
        /// </param>
        /// <param name="userId">
        /// The user ID.
        /// </param>
        /// <param name="categoryId">
        /// The category ID.
        /// </param>
        /// <param name="parentId">
        /// The Parent ID.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates if the Table should Contain the last Access Date
        /// </param>
        /// <param name="pageIndex">
        /// The Current Page Index
        /// </param>
        /// <param name="pageSize">
        /// The Number of items to retrieve.
        /// </param>
        /// <returns>
        /// Returns List of Forum Read
        /// </returns>
        public Task<List<ForumRead>> ListReadAsync(int boardId, int userId, int? categoryId, int? parentId, bool findLastRead, int pageIndex, int pageSize)
        {
            return repository.Stores.Get<IForumStore>().ListReadAsync(boardId, userId, categoryId, parentId, findLastRead, pageIndex, pageSize);
        }

        /// <summary>
        /// Deletes a forum
        /// </summary>
        /// <param name="forumId">
        /// The forum ID.
        /// </param>
        /// <returns>
        /// Indicate that forum has been deleted
        /// </returns>
        public Task<bool> DeleteAsync(int forumId)
        {
            return repository.Stores.Get<IForumStore>().DeleteAsync(forumId);
        }

        /// <summary>
        /// Deletes a Forum and Moves the Content to a new Forum
        /// </summary>
        /// <param name="oldForumId">
        /// The Current Forum ID
        /// </param>
        /// <param name="newForumId">
        /// The New Forum ID
        /// </param>
        /// <returns>
        /// Indicates that forum has been deleted
        /// </returns>
        public Task<bool> MoveAsync(int oldForumId, int newForumId)
        {
            return repository.Stores.Get<IForumStore>().MoveAsync(oldForumId, newForumId);
        }

        /// <summary>
        /// Return admin view of Categories with Forums/Sub-forums ordered accordingly.
        /// </summary>
        /// <param name="userId">
        /// The User ID
        /// </param>
        /// <param name="boardId">
        /// The Board ID
        /// </param>
        /// <returns>
        /// Returns the Moderator List for the Board
        /// </returns>
        public List<ModerateForum> ModerateList(int userId, int boardId)
        {
            return repository.Stores.Get<IForumStore>().ModerateList(userId, boardId);
        }

        /// <summary>
        /// Updates the Forum Stats (Posts and Topics Count).
        /// </summary>
        /// <param name="forumId">The forum identifier.</param>
        public void UpdateStats(int forumId)
        {
            repository.Stores.Get<IForumStore>().UpdateStats(forumId);
        }

        /// <summary>
        /// Updates the Forum Last Post.
        /// </summary>
        /// <param name="forumId">The forum identifier.</param>
        public void UpdateLastPost(int forumId)
        {
            repository.Stores.Get<IForumStore>().UpdateLastPost(forumId);
        }

        /// <summary>
        /// Re-Order all Forums By Name Ascending
        /// </summary>
        /// <param name="forums">
        /// The List of forums to be sorted
        /// </param>
        public void ReOrderAllAscending(List<Forum> forums)
        {
            repository.Stores.Get<IForumStore>().ReOrderAllAscending(forums);
        }

        /// <summary>
        /// Re-Order all Forums By Name Descending
        /// </summary>
        /// <param name="forums">
        /// The List of forums to be sorted
        /// </param>
        public void ReOrderAllDescending(List<Forum> forums)
        {
            repository.Stores.Get<IForumStore>().ReOrderAllDescending(forums);
        }

        /// <summary>
        /// The SortList.
        /// </summary>
        /// <param name="listSource">
        /// The list source.
        /// </param>
        /// <returns>
        /// Returns the Sorted Moderator List
        /// </returns>
        public List<ForumSorted> SortModeratorList(IEnumerable<ModeratorsForums> listSource)
        {
            return repository.Stores.Get<IForumStore>().SortModeratorList(listSource);
        }
    }
}