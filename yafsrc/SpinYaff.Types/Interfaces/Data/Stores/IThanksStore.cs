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

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;

/// <summary>
/// The data operations of <see cref="Thanks"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IThanksStore
{
    /// <summary>
    /// The thanks from user.
    /// </summary>
    /// <param name="thanksFromUserId">
    /// The thanks from user id.
    /// </param>
    /// <returns>
    /// The <see cref="long"/>.
    /// </returns>
    long ThanksFromUser(int thanksFromUserId);

    /// <summary>
    /// Gets the number of times and posts that other users have thanked the
    /// user with the provided userID.
    /// </summary>
    /// <param name="thanksToUserId">
    /// The thanks To User Id.
    /// </param>
    /// <returns>
    /// Returns the number of times and posts that other users have thanked the
    /// user with the provided userID.
    /// </returns>
    (int Posts, string ThanksReceived) ThanksToUser(int thanksToUserId);

    /// <summary>
    /// Add thanks to the Message
    /// </summary>
    /// <param name="fromUserId">
    /// The from user id.
    /// </param>
    /// <param name="toUserId">
    /// The to User Id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="reaction">
    /// The reaction.
    /// </param>
    void AddMessageThanks(int fromUserId, int toUserId, int messageId, ReactionType reaction = ReactionType.Love);

    /// <summary>
    /// Changes the reaction of the user to the message.
    /// </summary>
    /// <param name="fromUserId">
    /// The from user id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="reaction">
    /// The new reaction.
    /// </param>
    void UpdateMessageReaction(int fromUserId, int messageId, ReactionType reaction);

    /// <summary>
    /// Gets the UserIDs and UserNames who have thanked the message
    ///   with the provided messageID.
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// Returns the UserIDs and UserNames who have thanked the message
    ///   with the provided messageID.
    /// </returns>
    List<Tuple<Thanks, User>> MessageGetThanksList(int messageId);

    /// <summary>
    /// Gets the thanks of the posts with the users who gave them, with one query (upstream YAF.NET 8bd18506e3).
    /// </summary>
    /// <param name="messageIds">The message ids.</param>
    /// <returns>The thanks of the posts, each with the user who gave it.</returns>
    List<Tuple<Thanks, User>> MessagesGetThanksList(List<int> messageIds);

    /// <summary>
    /// The message remove thanks.
    /// </summary>
    /// <param name="fromUserId">
    /// The from user id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    void RemoveMessageThanks(int fromUserId, int messageId);

    /// <summary>
    /// Has User Thanked the current Message
    /// </summary>
    /// <param name="messageId">
    /// The message Id.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// If the User Thanked the Current Message
    /// </returns>
    bool ThankedMessage(int messageId, int userId);
}
