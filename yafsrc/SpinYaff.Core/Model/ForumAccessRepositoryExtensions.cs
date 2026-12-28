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

using SpinYaff.Core.Data;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The ForumAccess Repository Extensions
/// </summary>
public static class ForumAccessRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<ForumAccess> repository)
    {
        /// <summary>
        /// Gets the access of a group without any rights ("No Access") in every forum of the board.
        /// </summary>
        /// <param name="boardId">The board id.</param>
        /// <param name="groupId">The group id.</param>
        /// <returns>The access rows (not saved), empty if the board has no access mask without rights.</returns>
        internal List<ForumAccess> GetNoAccessList(int boardId, int groupId)
        {
            var noAccessMask = BoardContext.Current.GetRepository<AccessMask>()
                .GetSingle(m => m.BoardID == boardId && m.Flags == 0);

            if (noAccessMask is null)
            {
                return [];
            }

            var categoryIds = BoardContext.Current.GetRepository<Category>().Get(c => c.BoardID == boardId)
                .Select(c => c.ID).ToList();

            return
            [
                .. BoardContext.Current.GetRepository<Forum>().Get(f => categoryIds.Contains(f.CategoryID)).Select(
                    forum => new ForumAccess
                    {
                        GroupID = groupId, ForumID = forum.ID, AccessMaskID = noAccessMask.ID
                    })
            ];
        }

        /// <summary>
        /// Assign New Role with Initial Access Mask for all forums.
        /// </summary>
        /// <param name="groupId">
        /// The group identifier.
        /// </param>
        /// <param name="accessMaskId">
        /// The access mask identifier.
        /// </param>
        public Task InitialAssignGroupAsync(int groupId, int accessMaskId)
        {
            return repository.Stores.Get<IForumAccessStore>().InitialAssignGroupAsync(groupId, accessMaskId);
        }

        /// <summary>
        /// Lists the by groups.
        /// </summary>
        /// <param name="groupId">
        /// The group identifier.
        /// </param>
        public List<(int ForumID, string ForumName, int? ParentID, int AccessMaskID)> ListByGroups(int groupId)
        {
            return repository.Stores.Get<IForumAccessStore>().ListByGroups(groupId);
        }

        /// <summary>
        /// Save Updated Forum Access
        /// </summary>
        /// <param name="forumId">The forum identifier.</param>
        /// <param name="groupId">The group identifier.</param>
        /// <param name="accessMaskId">The access mask identifier.</param>
        public Task SaveAsync(int forumId, int groupId, int accessMaskId)
        {
            return repository.Stores.Get<IForumAccessStore>().SaveAsync(forumId, groupId, accessMaskId);
        }

        /// <summary>
        /// Creates new Forum Access
        /// </summary>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        /// <param name="groupId">
        /// The group id.
        /// </param>
        /// <param name="accessMaskId">
        /// The access mask id.
        /// </param>
        public void Create(int forumId, int groupId, int accessMaskId)
        {
            repository.Stores.Get<IForumAccessStore>().Create(forumId, groupId, accessMaskId);
        }

        /// <summary>
        /// Gets the forum access mask as List
        /// </summary>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        public List<Tuple<ForumAccess, Group>> GetForumAccessList(int forumId)
        {
            return repository.Stores.Get<IForumAccessStore>().GetForumAccessList(forumId);
        }
    }
}