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

namespace SpinYaff.Types.Interfaces.Services;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.InputModels;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Creating and editing the poll of a topic (the PollEdit page).
/// </summary>
public interface IPollService
{
    /// <summary>
    /// Gets the values of the poll edit form: the poll of the topic, or empty values for a new poll. The form
    /// has as many choices as the board allows.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="topicId">The topic of the poll.</param>
    /// <param name="pollId">The poll, or null for a new poll.</param>
    /// <returns>The form values; access denied without the poll right or for a new poll of a topic of another
    /// user (moderators: any topic) or a topic with a poll; not found for another poll or a poll of another user.</returns>
    Task<ServiceResult<PollEditInputModel>> GetPollEditAsync(IForumActor actor, int topicId, int? pollId);

    /// <summary>
    /// Saves the poll of a topic: the poll of the topic is changed, otherwise a new poll is created.
    /// The input is cleaned up (the question without html, only the allowed choices, the options the actor
    /// cannot use are reset).
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="topicId">The topic of the poll.</param>
    /// <param name="input">The form values.</param>
    /// <returns>The result, the same access checks as for the form; a question and two choices are needed.</returns>
    Task<ServiceResult> SavePollAsync(IForumActor actor, int topicId, PollEditInputModel input);

    /// <summary>
    /// Removes a poll (admins, moderators of the forum of the poll and the owner of the poll).
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="pollId">The poll.</param>
    /// <returns>The topic of the poll, not found for an unknown poll or a poll without a topic, or access
    /// denied.</returns>
    ServiceResult<Topic> RemovePoll(IForumActor actor, int pollId);

    /// <summary>
    /// Votes for a choice of a poll (one vote per poll, or one vote per choice when the poll allows multiple
    /// choices; not in a locked topic or a closed poll).
    /// </summary>
    /// <param name="actor">The voter.</param>
    /// <param name="choiceId">The choice.</param>
    /// <param name="topicId">The topic of the poll.</param>
    /// <param name="pollId">The poll.</param>
    /// <param name="forumId">The forum of the topic.</param>
    /// <returns>The topic and the warning, or not found when the ids don't belong together or the voter has no
    /// access to the forum.</returns>
    Task<ServiceResult<PollVoteResult>> VoteAsync(IForumActor actor, int choiceId, int topicId, int pollId, int forumId);

    /// <summary>
    /// Gets a poll with its choices (the poll of a topic). The access is not checked.
    /// </summary>
    /// <param name="pollId">The poll.</param>
    /// <returns>The poll with each choice, empty when the poll does not exist.</returns>
    List<Tuple<Poll, Choice>> GetPollAndChoices(int pollId);

    /// <summary>
    /// Gets the votes of the actor in a poll.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="pollId">The poll.</param>
    /// <returns>The votes.</returns>
    List<PollVote> GetVotes(IForumActor actor, int pollId);

    /// <summary>
    /// Gets the voters of a poll (shown for a poll that shows its voters).
    /// </summary>
    /// <param name="pollId">The poll.</param>
    /// <returns>The votes with their user.</returns>
    List<Tuple<PollVote, User>> GetVoters(int pollId);
}
