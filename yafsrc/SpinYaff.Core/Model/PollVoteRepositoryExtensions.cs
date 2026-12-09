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
/// The PollVote Repository Extensions
/// </summary>
public static class PollVoteRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<PollVote> repository)
    {
        /// <summary>
        /// Checks for a vote in the database
        /// </summary>
        /// <param name="pollId">
        /// The poll Id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        public List<PollVote> VoteCheck(int pollId, int userId)
        {
            return repository.Stores.Get<IPollVoteStore>().VoteCheck(pollId, userId);
        }

        /// <summary>
        /// Get all Voters for the Current Poll
        /// </summary>
        /// <param name="pollId">
        /// The poll id.
        /// </param>
        public List<Tuple<PollVote, User>> Voters(int pollId)
        {
            return repository.Stores.Get<IPollVoteStore>().Voters(pollId);
        }

        /// <summary>
        /// Adds a Vote
        /// </summary>
        /// <param name="choiceId">
        /// The choice id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="pollId">
        /// The poll id.
        /// </param>
        /// <param name="allowMultipleChoice">
        /// The poll allows one vote per choice instead of one vote per poll.
        /// </param>
        /// <returns>
        /// <c>true</c> if the vote was recorded, <c>false</c> if the user already voted.
        /// </returns>
        public bool Vote(int choiceId, int userId, int pollId, bool allowMultipleChoice = false)
        {
            return repository.Stores.Get<IPollVoteStore>().Vote(choiceId, userId, pollId, allowMultipleChoice);
        }
    }
}