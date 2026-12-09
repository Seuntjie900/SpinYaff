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

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

namespace SpinYaff.Core.Controllers;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Model;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;

/// <summary>
/// The Poll controller.
/// </summary>
[EnableRateLimiting("fixed")]
[Authorize]
[Route("[controller]")]
public class PollController : ForumBaseController
{
    /// <summary>
    /// Removes the poll.
    /// </summary>
    /// <param name="pollId">The poll identifier.</param>
    /// <returns>IActionResult.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("RemovePoll/{pollId:int}")]
    public IActionResult RemovePoll(int pollId)
    {
        // admins, moderators of the forum of the poll and the owner of the poll
        var result = this.Get<IPollService>().RemovePoll(this.Get<ICurrentForumUser>(), pollId);

        if (!result.Succeeded)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Info,
                new { info = InfoMessage.Invalid.ToType<int>() });
        }

        var topic = result.Value;

        this.PageBoardContext.SessionNotify(this.GetText("REMOVEPOLL_MSG"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new { t = topic.ID, name = topic.TopicName });
    }

    /// <summary>
    /// Submit Poll Vote
    /// </summary>
    /// <param name="choiceId">The choice identifier.</param>
    /// <param name="topicId">The topic identifier.</param>
    /// <param name="pollId">The poll identifier.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <returns>IActionResult.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("Vote/{choiceId:int}/{topicId:int}/{pollId:int}/{forumId:int}")]
    public async Task<IActionResult> Vote(int choiceId, int topicId, int pollId, int forumId)
    {
        if (!this.ModelState.IsValid)
        {
            return this.NotFound();
        }

        // the ids come from the client: the choice must belong to the poll, the poll to the topic and the vote
        // access is checked for the forum of the topic
        var result = await this.Get<IPollService>().VoteAsync(
                         this.Get<ICurrentForumUser>(),
                         choiceId,
                         topicId,
                         pollId,
                         forumId);

        if (!result.Succeeded)
        {
            return this.NotFound();
        }

        var topic = result.Value.Topic;

        var redirect = this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new {t = topic.ID, name = topic.TopicName});

        // already voted, a locked topic or a closed poll
        if (result.Value.WarningTag is not null)
        {
            this.PageBoardContext.SessionNotify(
                this.GetText(result.Value.WarningTag),
                MessageTypes.warning);

            return redirect;
        }

        this.PageBoardContext.SessionNotify(this.GetText("INFO_VOTED"), MessageTypes.success);

        return redirect;
    }
}