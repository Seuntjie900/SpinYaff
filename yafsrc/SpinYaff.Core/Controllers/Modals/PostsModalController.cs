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

namespace SpinYaff.Core.Controllers.Modals;

using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Filters;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// Quick Reply Controller
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class PostsModalController : ForumBaseController
{
    /// <summary>
    /// Move Topic
    /// </summary>
    /// <param name="model">The model.</param>
    /// <returns>IActionResult.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("MoveTopic")]
    [Authorization(AuthorizationAccess.ModeratorAccess)]
    public async Task<IActionResult> MoveTopic([FromBody] MoveTopicModal model)
    {
        var result = await this.Get<ITopicService>().MoveTopicAsync(
                         this.Get<ICurrentForumUser>(),
                         this.PageBoardContext.PageTopicID,
                         model.ForumListSelected,
                         model.LeavePointer,
                         model.LinkDays);

        if (!result.Succeeded)
        {
            // the topic can only be moved to another forum the user moderates (of this board)
            return this.Ok(
                new MessageModalNotification(
                    result.Failure == ServiceFailure.Validation
                        ? this.Get<ILocalization>().GetErrorText(result.Error)
                        : this.GetText("INFO", "TITLE_ACCESSDENIED"),
                    MessageTypes.danger));
        }

        return this.Ok(
            this.Get<ILinkBuilder>().GetLink(
                ForumPages.Topics,
                new { f = this.PageBoardContext.PageForum.ID, name = this.PageBoardContext.PageForum.Name }));
    }

    /// <summary>
    /// Quick Reply
    /// </summary>
    /// <param name="model">The model.</param>
    /// <param name="returnUrl">The local url shown after the reply instead of the new post (a page that embeds the discussion).</param>
    /// <returns>IActionResult.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Reply")]
    public async Task<IActionResult> Reply([FromBody] QuickReplyModal model, [FromQuery] string returnUrl = null)
    {
        try
        {
            var result = await this.Get<IPostingService>().QuickReplyAsync(
                             this.Get<ICurrentForumUser>(),
                             new QuickReplyCommand(this.PageBoardContext.PageTopicID, model.QuickReplyEditor, model.TopicWatch));

            if (!result.Succeeded)
            {
                // the spam check deleted and banned the user
                return result.Error.Tag == PostingErrors.SpamUserDeleted
                           ? this.Ok()
                           : this.Ok(
                               new MessageModalNotification(
                                   this.Get<ILocalization>().GetErrorText(result.Error),
                                   result.Severity));
            }

            var outcome = result.Value;

            if (!outcome.NeedsApproval)
            {
                // a page that embeds the discussion shows itself again (only a local url)
                if (returnUrl.IsSet() && this.Url.IsLocalUrl(returnUrl))
                {
                    return this.Ok(returnUrl);
                }

                // redirect to newly posted message
                return this.Ok(this.Get<ILinkBuilder>().GetMessageLink(outcome.Topic, outcome.Message.ID));
            }

            // tell the user that the reply has to be approved by a moderator
            return this.Ok(this.Get<ILinkBuilder>().GetLink(ForumPages.Info, new { info = InfoMessage.Moderated.ToType<int>() }));
        }
        catch (Exception exception)
        {
            if (exception.GetType() != typeof(ThreadAbortException))
            {
                this.Get<ILogger<PostsModalController>>().Log(this.PageBoardContext.PageUserID, this, exception);
            }

            return this.Ok();
        }
    }
}
