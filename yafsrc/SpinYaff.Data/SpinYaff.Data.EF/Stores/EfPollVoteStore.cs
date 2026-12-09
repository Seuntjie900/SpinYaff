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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF implementation of <see cref="IPollVoteStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfPollVoteStore(IRepository<PollVote> repository, IYafDbContextFactory factory) : IPollVoteStore
{
    /// <inheritdoc />
    public List<PollVote> VoteCheck(int pollId, int userId)
    {
        return repository.Get(p => p.UserID == userId && p.PollID == pollId);
    }

    /// <inheritdoc />
    public List<Tuple<PollVote, User>> Voters(int pollId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from p in context.Set<PollVote>()
                join u in context.Set<User>() on p.UserID equals u.ID
                where p.PollID == pollId
                select new { Vote = p, User = u }).AsEnumerable()
                .Select(x => Tuple.Create(x.Vote, x.User))
        ];
    }

    /// <inheritdoc />
    public bool Vote(int choiceId, int userId, int pollId, bool allowMultipleChoice = false)
    {
        // re-check immediately before inserting to narrow the double-vote race window
        if (repository.Exists(
                p => p.UserID == userId && p.PollID == pollId && (!allowMultipleChoice || p.ChoiceID == choiceId)))
        {
            return false;
        }

        var entity = new PollVote { PollID = pollId, UserID = userId, ChoiceID = choiceId };

        repository.Insert(entity);

        return true;
    }
}
