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

namespace YAF.Core.Model;

using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
/// The access of the groups to the admin pages.
/// </summary>
public static class GroupPageAccessRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<GroupPageAccess> repository)
    {
        /// <summary>
        /// The pages granted to a group.
        /// </summary>
        /// <param name="groupId">The group.</param>
        /// <returns>The names of the pages.</returns>
        public List<string> List(int groupId)
        {
            return [.. repository.Get(a => a.GroupID == groupId).Select(a => a.PageName)];
        }

        /// <summary>
        /// The pages granted to the groups of a user.
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <returns>The names of the pages.</returns>
        public List<string> ListForUser(int userId)
        {
            var groupIds = BoardContext.Current.GetRepository<UserGroup>().Get(g => g.UserID == userId)
                .Select(g => g.GroupID).ToList();

            return groupIds.Count == 0
                       ? []
                       : [.. repository.Get(a => Sql.In(a.GroupID, groupIds)).Select(a => a.PageName).Distinct()];
        }

        /// <summary>
        /// Checks if one of the groups of a user has the access to a page.
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <param name="pageName">The page name.</param>
        /// <returns>True if a group of the user has the access.</returns>
        public bool HasAccess(int userId, string pageName)
        {
            var groupIds = BoardContext.Current.GetRepository<UserGroup>().Get(g => g.UserID == userId)
                .Select(g => g.GroupID).ToList();

            return groupIds.Count > 0 && repository.Exists(a => Sql.In(a.GroupID, groupIds) && a.PageName == pageName);
        }

        /// <summary>
        /// Grants a page to a group.
        /// </summary>
        /// <param name="groupId">The group.</param>
        /// <param name="pageName">The page name.</param>
        public void Save(int groupId, string pageName)
        {
            if (!repository.Exists(a => a.GroupID == groupId && a.PageName == pageName))
            {
                repository.Insert(new GroupPageAccess { GroupID = groupId, PageName = pageName });
            }
        }

        /// <summary>
        /// Revokes a page of a group.
        /// </summary>
        /// <param name="groupId">The group.</param>
        /// <param name="pageName">The page name.</param>
        public void Delete(int groupId, string pageName)
        {
            repository.Delete(a => a.GroupID == groupId && a.PageName == pageName);
        }
    }
}
