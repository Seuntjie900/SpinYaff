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

namespace SpinYaff.Core.Services;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Removing a poll and voting (moved from the poll controller).
/// </summary>
public partial class PollService
{
    /// <inheritdoc />
    public ServiceResult<Topic> RemovePoll(IForumActor actor, int pollId)
    {
        var poll = this.GetRepository<Poll>().GetById(pollId);

        if (poll is null)
        {
            return ServiceResult<Topic>.From(ServiceResult.NotFound());
        }

        var topic = this.GetRepository<Topic>().GetSingle(t => t.PollID == pollId);

        if (topic is null)
        {
            return ServiceResult<Topic>.From(ServiceResult.NotFound());
        }

        // moderator access of the forum the poll is in, not of the forum the request names
        var isTopicModerator = this.GetRepository<ActiveAccess>().Exists(
            x => x.UserID == actor.UserId && x.ForumID == topic.ForumID && x.ModeratorAccess);

        if (!actor.IsAdmin && !isTopicModerator && actor.UserId != poll.UserID)
        {
            return ServiceResult<Topic>.From(ServiceResult.AccessDenied());
        }

        this.GetRepository<Poll>().Remove(poll.ID);

        return ServiceResult.Ok(topic);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PollVoteResult>> VoteAsync(
        IForumActor actor,
        int choiceId,
        int topicId,
        int pollId,
        int forumId)
    {
        var poll = await this.GetRepository<Poll>().GetByIdAsync(pollId);
        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);
        var choice = await this.GetRepository<Choice>().GetByIdAsync(choiceId);

        // the ids come from the client: the choice must belong to the poll, the poll to the topic
        // and the vote access is checked for the forum of the topic
        if (poll is null || topic is null || choice is null || choice.PollID != poll.ID || topic.PollID != poll.ID
            || topic.ForumID != forumId)
        {
            return ServiceResult<PollVoteResult>.From(ServiceResult.NotFound());
        }

        var forumAccess = await this.GetRepository<ActiveAccess>()
            .GetSingleAsync(x => x.UserID == actor.UserId && x.ForumID == topic.ForumID);

        if (forumAccess is null)
        {
            return ServiceResult<PollVoteResult>.From(ServiceResult.NotFound());
        }

        var userPollVotes = this.GetRepository<PollVote>().VoteCheck(poll.ID, actor.UserId);

        var isClosed = this.IsPollClosed(poll);

        // one vote per poll, or one vote per choice if the poll allows multiple choices
        var canVote = forumAccess.VoteAccess
                      && (userPollVotes.NullOrEmpty() || poll.PollFlags.AllowMultipleChoice
                          && userPollVotes.TrueForAll(v => choiceId != v.ChoiceID));

        if (!canVote)
        {
            return ServiceResult.Ok(new PollVoteResult(topic, "WARN_ALREADY_VOTED"));
        }

        if (topic.TopicFlags.IsLocked)
        {
            return ServiceResult.Ok(new PollVoteResult(topic, "WARN_TOPIC_LOCKED"));
        }

        if (isClosed)
        {
            return ServiceResult.Ok(new PollVoteResult(topic, "WARN_POLL_CLOSED"));
        }

        // only count the vote if it was recorded (the vote check is repeated right before the insert)
        if (this.GetRepository<PollVote>().Vote(
                choiceId,
                actor.UserId,
                pollId,
                poll.PollFlags.AllowMultipleChoice))
        {
            await this.GetRepository<Choice>().VoteAsync(choiceId);
        }

        return ServiceResult.Ok(new PollVoteResult(topic, null));
    }

    /// <inheritdoc />
    public List<Tuple<Poll, Choice>> GetPollAndChoices(int pollId)
    {
        return this.GetRepository<Poll>().GetPollAndChoices(pollId);
    }

    /// <inheritdoc />
    public List<PollVote> GetVotes(IForumActor actor, int pollId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<PollVote>().VoteCheck(pollId, actor.UserId);
    }

    /// <inheritdoc />
    public List<Tuple<PollVote, User>> GetVoters(int pollId)
    {
        return this.GetRepository<PollVote>().Voters(pollId);
    }
}
