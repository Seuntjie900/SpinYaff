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
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.InputModels;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Creating and editing the poll of a topic (moved from the PollEdit page).
/// </summary>
public partial class PollService : IPollService
{
    /// <inheritdoc />
    public async Task<ServiceResult<PollEditInputModel>> GetPollEditAsync(IForumActor actor, int topicId, int? pollId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // Check if the user has the page access and variables are correct
        var (denied, rights) = await this.CheckPollAccessAsync(actor, topicId, pollId);

        if (denied is not null)
        {
            return ServiceResult<PollEditInputModel>.From(denied);
        }

        var input = new PollEditInputModel();
        var allowedChoices = this.Get<BoardSettings>().AllowedPollChoiceNumber;

        List<Choice> choices;

        if (pollId.HasValue)
        {
            // we edit existing poll
            var pollAndChoices = this.GetRepository<Poll>().GetPollAndChoices(pollId.Value);

            var poll = pollAndChoices.FirstOrDefault()!.Item1;

            if (poll.UserID != actor.UserId && !actor.IsAdmin && !rights.Moderate)
            {
                return ServiceResult<PollEditInputModel>.From(ServiceResult.NotFound());
            }

            input.IsClosedBoundCheckBox = poll.PollFlags.IsClosedBound;
            input.AllowMultipleChoicesCheckBox = poll.PollFlags.AllowMultipleChoice;
            input.ShowVotersCheckBox = poll.PollFlags.ShowVoters;
            input.Question = poll.Question;
            input.QuestionObjectPath = poll.ObjectPath;

            if (poll.Closes.HasValue)
            {
                var closing = poll.Closes.Value - DateTime.UtcNow;

                input.PollExpire = (closing.TotalDays + 1).ToType<int>().ToString();
            }
            else
            {
                input.PollExpire = string.Empty;
            }

            choices = [.. pollAndChoices.Select(c => c.Item2)];

            var count = allowedChoices - 1 - choices.Count;

            if (count > 0)
            {
                for (var i = 0; i <= count; i++)
                {
                    choices.Add(new Choice { ID = 0 });
                }
            }
        }
        else
        {
            // A new poll is created (the topic was checked, the page allowed every new poll of a topic)
            input.PollExpire = string.Empty;
            input.Question = string.Empty;

            choices = [];

            // we add dummy rows to data table to fill in repeater empty fields
            var dummyRowsCount = allowedChoices - 1;
            for (var i = 0; i <= dummyRowsCount; i++)
            {
                choices.Add(new Choice { ID = 0 });
            }
        }

        input.Choices = choices;

        return ServiceResult.Ok(input);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SavePollAsync(IForumActor actor, int topicId, PollEditInputModel input)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // the edited poll is the poll of the topic
        var pollId = (await this.GetRepository<Topic>().GetByIdAsync(topicId))?.PollID;

        // the same checks as for showing the form, the post can be sent without it
        var (denied, rights) = await this.CheckPollAccessAsync(actor, topicId, pollId);

        if (denied is not null)
        {
            return denied;
        }

        if (input?.Question is null || input.Question.Trim().Length == 0)
        {
            return ServiceResult.Fail("POLLEDIT", "NEED_QUESTION");
        }

        input.Question = HtmlTagHelper.StripHtml(input.Question);

        var boardSettings = this.Get<BoardSettings>();

        // the form has as many fields as choices are allowed, more can only be posted directly
        input.Choices = [.. (input.Choices ?? []).Take(boardSettings.AllowedPollChoiceNumber)];

        var count = input.Choices.Count(choice => choice.ChoiceName.IsSet());

        if (count < 2)
        {
            return ServiceResult.Fail("POLLEDIT", "NEED_CHOICES");
        }

        // the options are only shown with these settings, the values are sent by the client
        // (the images could be loaded from any site)
        if (!(actor.IsAdmin || boardSettings.AllowUsersImagedPoll) || !rights.Poll)
        {
            input.QuestionObjectPath = null;
            input.Choices.ForEach(choice => choice.ObjectPath = null);
        }

        if (!(boardSettings.AllowMultipleChoices || actor.IsAdmin || rights.Moderate))
        {
            input.AllowMultipleChoicesCheckBox = false;
        }

        if (!(boardSettings.AllowUsersHidePollResults || actor.IsAdmin || rights.IsForumModerator))
        {
            input.IsClosedBoundCheckBox = false;
        }

        // Set default value
        if (input.PollExpire.IsNotSet() && input.IsClosedBoundCheckBox)
        {
            input.PollExpire = "1";
        }

        this.CreateOrUpdatePoll(actor, topicId, pollId, input);

        return ServiceResult.Ok();
    }

    /// <summary>
    /// Changes the poll of the topic, or creates a new poll and attaches it to the topic.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="pollId">The poll of the topic, or null.</param>
    /// <param name="input">The checked values.</param>
    private void CreateOrUpdatePoll(IForumActor actor, int topicId, int? pollId, PollEditInputModel input)
    {
        DateTime? datePollExpire = null;

        // the days are sent as text, not a number or a huge value can not be used (no expiry then)
        if (int.TryParse(input.PollExpire, out var days) && days > 0)
        {
            datePollExpire = DateTime.UtcNow.AddDays(Math.Min(days, 36500));
        }

        // we are just using existing poll
        if (pollId.HasValue)
        {
            // only the choices of this poll can be changed or removed
            var pollChoiceIds = this.GetRepository<Choice>().Get(c => c.PollID == pollId.Value).Select(c => c.ID)
                .ToHashSet();

            this.GetRepository<Poll>().Update(
                pollId.Value,
                input.Question,
                datePollExpire,
                input.IsClosedBoundCheckBox,
                input.AllowMultipleChoicesCheckBox,
                input.ShowVotersCheckBox,
                input.QuestionObjectPath);

            input.Choices.ForEach(
                item =>
                {
                    var choiceId = item.ID;

                    var choiceName = item.ChoiceName;
                    var choiceObjectPath = item.ObjectPath;

                    if (choiceId == 0 && choiceName.IsSet())
                    {
                        // add choice
                        this.GetRepository<Choice>().AddChoice(pollId.Value, choiceName, choiceObjectPath);
                    }
                    else if (pollChoiceIds.Contains(choiceId))
                    {
                        if (choiceName.IsSet())
                        {
                            // update choice
                            this.GetRepository<Choice>().UpdateChoice(choiceId, choiceName, choiceObjectPath);
                        }
                        else
                        {
                            // remove choice
                            this.GetRepository<Choice>().DeleteById(choiceId);
                        }
                    }
                });

            return;
        }

        // Create New Poll
        var newPollId = this.GetRepository<Poll>().Create(
            actor.UserId,
            input.Question,
            datePollExpire,
            input.IsClosedBoundCheckBox,
            input.AllowMultipleChoicesCheckBox,
            input.ShowVotersCheckBox,
            input.QuestionObjectPath);

        input.Choices.ForEach(
            item =>
            {
                var choiceName = item.ChoiceName;
                var choiceObjectPath = item.ObjectPath;

                if (choiceName.IsSet())
                {
                    // add choice
                    this.GetRepository<Choice>().AddChoice(newPollId, choiceName, choiceObjectPath);
                }
            });

        // Attach Poll to topic
        this.GetRepository<Topic>().AttachPoll(topicId, newPollId);
    }

    /// <summary>
    /// Checks the access to the poll of a topic.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="pollId">The poll, or null for a new poll.</param>
    /// <returns>The failure (null when the access is allowed) and the rights of the actor in the forum of the topic.</returns>
    private async Task<(ServiceResult Denied, ForumRights Rights)> CheckPollAccessAsync(
        IForumActor actor,
        int topicId,
        int? pollId)
    {
        // polls always belong to a topic (all links contain it), the moderator access is the one of its forum
        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null)
        {
            return (ServiceResult.AccessDenied(), null);
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, topic.ForumID);

        if (!rights.Poll)
        {
            return (ServiceResult.AccessDenied(), rights);
        }

        var isModerator = actor.IsAdmin || rights.Moderate;

        // all guests are the same user: a guest only owns the guest topic (and its poll) of the own address
        var isOwnTopic = topic.UserID == actor.UserId && (!actor.IsGuest || this.IsTopicOfAddress(topic, actor.IpAddress));

        if (pollId.HasValue)
        {
            // the poll of the topic, by its owner or a moderator
            var poll = await this.GetRepository<Poll>().GetByIdAsync(pollId.Value);

            if (poll is null || topic.PollID != poll.ID || (poll.UserID != actor.UserId || !isOwnTopic) && !isModerator)
            {
                return (ServiceResult.NotFound(), rights);
            }

            return (null, rights);
        }

        // a new poll only for an own topic (moderators: any topic) without a poll
        if (topic.PollID.HasValue || !isOwnTopic && !isModerator)
        {
            return (ServiceResult.AccessDenied(), rights);
        }

        return (null, rights);
    }

    /// <summary>
    /// Checks if the first post of a topic was written from an address.
    /// </summary>
    /// <param name="topic">The topic.</param>
    /// <param name="ip">The address.</param>
    /// <returns>Returns if the topic was started from the address.</returns>
    private bool IsTopicOfAddress(Topic topic, string ip)
    {
        return this.GetRepository<Message>().Exists(m => m.TopicID == topic.ID && m.Position == 0 && m.IP == ip);
    }
}
