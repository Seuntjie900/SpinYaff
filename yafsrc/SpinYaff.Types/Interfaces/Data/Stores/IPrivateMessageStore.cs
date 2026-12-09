/* Yet Another Forum.NET
*Copyright (C) 2003-2005 Bjørnar Henden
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

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;

/// <summary>
/// The data operations of <see cref="PrivateMessage"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IPrivateMessageStore
{
    /// <summary>
    /// Get conversation with user A (userId) and user B (toUserId)
    /// </summary>
    /// <param name="userId">The from user identifier.</param>
    /// <param name="toUserId">The to user identifier.</param>
    /// <returns>Returns the Conversation as List</returns>
    Task<List<PrivateMessage>> GetConversationAsync(int userId, int toUserId);

    /// <summary>
    /// Delete the Conversation
    /// </summary>
    /// <param name="userId">The from user identifier.</param>
    /// <param name="toUserId">The to user identifier.</param>
    Task DeleteConversationAsync(int userId, int toUserId);

    /// <summary>
    /// Gets a user list with all users of existing conversations.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>Returns the User List</returns>
    Task<List<User>> GetUserListAsync(int userId);

    /// <summary>
    /// Get latest conversation user as an asynchronous operation.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>A Task&lt;User&gt; representing the asynchronous operation.</returns>
    Task<User> GetLatestConversationUserAsync(int userId);

    /// <summary>
    /// Deletes the private messages of the board that are older than the given days.
    /// </summary>
    /// <param name="boardId">The board (the messages of its users).</param>
    /// <param name="days">
    /// The days to delete (at least 1, a lower value would delete all messages)
    /// </param>
    Task<int> PruneAllAsync(int boardId, int days);

    /// <summary>
    /// Counts the private messages of the board that are not deleted by both users.
    /// </summary>
    /// <param name="boardId">The board (the messages of its users).</param>
    /// <returns>The number of messages.</returns>
    long CountBoardMessages(int boardId);

    /// <summary>
    /// The id of the last message of each conversation of the user, by the id of the other user (50-09). Messages
    /// the user deleted on their side are left out.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The last message id by the id of the other user.</returns>
    Task<Dictionary<int, int>> GetLastConversationIdsAsync(int userId);

    /// <summary>
    /// Marks all private messages to the user as read (test data, 50-09).
    /// </summary>
    /// <param name="toUserId">The id of the receiving user.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task MarkAllReadAsync(int toUserId);
}
