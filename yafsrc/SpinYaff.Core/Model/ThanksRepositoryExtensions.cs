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

/// <summary>
///     The Thanks repository extensions.
/// </summary>
public static class ThanksRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<Thanks> repository)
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
        public long ThanksFromUser(int thanksFromUserId)
        {
            return repository.Stores.Get<IThanksStore>().ThanksFromUser(thanksFromUserId);
        }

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
        public (int Posts, string ThanksReceived) ThanksToUser(int thanksToUserId)
        {
            return repository.Stores.Get<IThanksStore>().ThanksToUser(thanksToUserId);
        }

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
        public void AddMessageThanks(int fromUserId, int toUserId, int messageId, ReactionType reaction = ReactionType.Love)
        {
            repository.Stores.Get<IThanksStore>().AddMessageThanks(fromUserId, toUserId, messageId, reaction);
        }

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
        public void UpdateMessageReaction(int fromUserId, int messageId, ReactionType reaction)
        {
            repository.Stores.Get<IThanksStore>().UpdateMessageReaction(fromUserId, messageId, reaction);
        }

        /// <summary>
        /// Gets the thanks of the posts with the users who gave them.
        /// </summary>
        /// <param name="messageIds">
        /// The message ids.
        /// </param>
        /// <returns>
        /// The thanks of each post (posts without thanks are left out), each with the user who gave it.
        /// </returns>
        public ILookup<int, Tuple<Thanks, User>> MessagesGetThanksList(List<int> messageIds)
        {
            if (messageIds.Count == 0)
            {
                return Enumerable.Empty<Tuple<Thanks, User>>().ToLookup(t => t.Item1.MessageID);
            }

            return repository.Stores.Get<IThanksStore>().MessagesGetThanksList(messageIds).ToLookup(t => t.Item1.MessageID);
        }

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
        public List<Tuple<Thanks, User>> MessageGetThanksList(int messageId)
        {
            return repository.Stores.Get<IThanksStore>().MessageGetThanksList(messageId);
        }

        /// <summary>
        /// The message remove thanks.
        /// </summary>
        /// <param name="fromUserId">
        /// The from user id.
        /// </param>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        public void RemoveMessageThanks(int fromUserId, int messageId)
        {
            repository.Stores.Get<IThanksStore>().RemoveMessageThanks(fromUserId, messageId);
        }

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
        public bool ThankedMessage(int messageId, int userId)
        {
            return repository.Stores.Get<IThanksStore>().ThankedMessage(messageId, userId);
        }
    }
}