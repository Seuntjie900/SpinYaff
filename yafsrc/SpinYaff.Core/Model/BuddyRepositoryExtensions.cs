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

using SpinYaff.Core.Data;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

#pragma warning disable S1125

/// <summary>
/// The Buddy repository extensions.
/// </summary>
public static class BuddyRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<Buddy> repository)
    {
        /// <summary>
        /// Adds a buddy request. (Should be approved later by "ToUserID")
        /// </summary>
        /// <param name="fromUserId">
        /// The from User Id.
        /// </param>
        /// <param name="toUserId">
        /// The to User Id.
        /// </param>
        /// <returns>
        /// The name of the second user + Whether this request is approved or not.
        /// </returns>
        public bool AddRequest(int fromUserId, int toUserId)
        {
            return repository.Stores.Get<IBuddyStore>().AddRequest(fromUserId, toUserId);
        }

        /// <summary>
        /// Approves a buddy request.
        /// </summary>
        /// <param name="fromUser">
        /// The from User.
        /// </param>
        /// <param name="toUser">
        /// The to User.
        /// </param>
        /// <returns>
        /// the name of the second user.
        /// </returns>
        public bool ApproveRequest(BuddyUser fromUser, User toUser)
        {
            return repository.Stores.Get<IBuddyStore>().ApproveRequest(fromUser, toUser);
        }

        /// <summary>
        /// Denies a friend request.
        /// </summary>
        /// <param name="fromUserId">
        /// The from User Id.
        /// </param>
        /// <param name="toUserId">
        /// The to User Id.
        /// </param>
        public void DenyRequest(int fromUserId, int toUserId)
        {
            repository.Stores.Get<IBuddyStore>().DenyRequest(fromUserId, toUserId);
        }

        /// <summary>
        /// removes a friend request
        /// </summary>
        /// <param name="toUserId">
        /// The to User Id.
        /// </param>
        public void RemoveRequest(int toUserId)
        {
            repository.Stores.Get<IBuddyStore>().RemoveRequest(toUserId);
        }

        /// <summary>
        /// Removes the "ToUserID" from "FromUserID"'s buddy list, and "FromUserID" from the list of "ToUserID" (a
        /// friendship is stored for both members).
        /// </summary>
        /// <param name="fromUserId">
        /// The from user id.
        /// </param>
        /// <param name="toUserId">
        /// The to user id.
        /// </param>
        public void Remove(int fromUserId, int toUserId)
        {
            repository.Stores.Get<IBuddyStore>().Remove(fromUserId, toUserId);
        }

        /// <summary>
        /// Gets all the friends of a certain user.
        /// </summary>
        /// <param name="userId">From user identifier.</param>
        /// <returns>
        /// The containing the friend list.
        /// </returns>
        public List<BuddyUser> GetAllFriends(int userId)
        {
            return repository.Stores.Get<IBuddyStore>().GetAllFriends(userId);
        }

        /// <summary>
        /// Gets all pending Received Requests
        /// </summary>
        /// <param name="userId">From user identifier.</param>
        /// <returns>
        /// Returns all pending Received Requests
        /// </returns>
        public List<BuddyUser> GetReceivedRequests(int userId)
        {
            return repository.Stores.Get<IBuddyStore>().GetReceivedRequests(userId);
        }

        /// <summary>
        /// Gets all pending Send Requests
        /// </summary>
        /// <param name="userId">From user identifier.</param>
        /// <returns>
        /// Returns all pending Send Requests
        /// </returns>
        public List<BuddyUser> GetSendRequests(int userId)
        {
            return repository.Stores.Get<IBuddyStore>().GetSendRequests(userId);
        }
    }
}