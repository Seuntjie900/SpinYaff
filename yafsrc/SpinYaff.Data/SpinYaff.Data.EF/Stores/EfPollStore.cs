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
/// The EF implementation of <see cref="IPollStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfPollStore(IRepository<Poll> repository, IYafDbContextFactory factory) : IPollStore
{
    /// <inheritdoc />
    public List<Tuple<Poll, Choice>> GetPollAndChoices(int pollId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from p in context.Set<Poll>()
                join c in context.Set<Choice>() on p.ID equals c.PollID
                where p.ID == pollId
                select new { Poll = p, Choice = c }).AsEnumerable()
                .Select(x => Tuple.Create(x.Poll, x.Choice))
        ];
    }

    /// <inheritdoc />
    public void Remove(int pollId)
    {
        // delete vote records first
        BoardContext.Current.GetRepository<PollVote>().Delete(p => p.PollID == pollId);

        // delete choices
        BoardContext.Current.GetRepository<Choice>().Delete(p => p.PollID == pollId);

        // update topics
        BoardContext.Current.GetRepository<Topic>().UpdateOnly(
            () => new Topic
            {
                PollID = null
            },
            t => t.PollID == pollId);

        repository.DeleteById(pollId);
    }

    /// <inheritdoc />
    public void Update(int pollId, string question, DateTime? closes, bool isClosedBounded, bool allowMultipleChoices, bool showVoters, string questionPath)
    {
        var flags = new PollFlags
        {
            IsClosedBound = isClosedBounded,
            AllowMultipleChoice = allowMultipleChoices,
            ShowVoters = showVoters,
            AllowSkipVote = false
        };

        repository.UpdateOnly(
            () => new Poll
            {
                Question = question,
                Closes = closes,
                ObjectPath = questionPath,
                Flags = flags.BitValue
            },
            p => p.ID == pollId);
    }

    /// <inheritdoc />
    public int Create(int userId, string question, DateTime? closes, bool isClosedBounded, bool allowMultipleChoices, bool showVoters, string questionPath)
    {
        var flags = new PollFlags
        {
            IsClosedBound = isClosedBounded,
            AllowMultipleChoice = allowMultipleChoices,
            ShowVoters = showVoters,
            AllowSkipVote = false
        };

        return repository.Insert(
            new Poll
            {
                UserID = userId,
                Question = question,
                Closes = closes,
                ObjectPath = questionPath,
                Flags = flags.BitValue
            });
    }
}
