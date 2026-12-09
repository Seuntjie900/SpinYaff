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
///     The UserGroup repository extensions.
/// </summary>
public static class UserGroupRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<UserGroup> repository)
    {
        /// <summary>
        /// Gets the User Groups by User Id
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        public List<Group> List(int userId)
        {
            return repository.Stores.Get<IUserGroupStore>().List(userId);
        }

        /// <summary>
        /// Remove the User Group
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="groupId">
        /// The group Id.
        /// </param>
        public void Remove(int userId, int groupId)
        {
            repository.Stores.Get<IUserGroupStore>().Remove(userId, groupId);
        }

        /// <summary>
        /// Add or Removes the User Group
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="groupId">
        /// The group Id.
        /// </param>
        /// <param name="isMember">
        /// The is Member.
        /// </param>
        public void AddOrRemove(int userId, int groupId, bool isMember)
        {
            repository.Stores.Get<IUserGroupStore>().AddOrRemove(userId, groupId, isMember);
        }

        /// <summary>
        /// Sets the user roles
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="role">
        /// The role.
        /// </param>
        public void SetRole(int boardId, int userId, string role)
        {
            repository.Stores.Get<IUserGroupStore>().SetRole(boardId, userId, role);
        }

        /// <summary>
        /// Gets the User Style from the Groups.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// The <see cref="string"/>.
        /// </returns>
        public Task<string> GetGroupStyleForUserAsync(int userId)
        {
            return repository.Stores.Get<IUserGroupStore>().GetGroupStyleForUserAsync(userId);
        }
    }
}