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

namespace SpinYaff.Pages;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// The post New Topic Page.
/// </summary>
public class PostTopicModel : ForumPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public PostTopicInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the time of the draft that is shown in the editor (or null).
    /// </summary>
    public DateTime? DraftRestored { get; set; }

    /// <summary>
    /// Gets or sets the Topic Priorities.
    /// </summary>
    public IReadOnlyCollection<SelectListItem> Priorities => StaticDataHelper.TopicPriorities();

    /// <summary>
    /// Initializes a new instance of the <see cref="PostTopicModel"/> class.
    /// </summary>
    public PostTopicModel()
        : base("POSTTOPIC", ForumPages.PostTopic)
    {
        this.PageBoardContext.CurrentForumPage.PageTitle = this.GetText("NEWTOPIC");
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);

        // add the "New Topic" page link last...
        this.PageBoardContext.PageLinks.AddLink(this.GetText("NEWTOPIC"));
    }

    /// <summary>
    /// Canceling Posting New Message Or editing Message.
    /// </summary>
    public IActionResult OnPostCancel()
    {
        // new topic -- cancel back to forum
        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Topics,
            new {f = this.PageBoardContext.PageForumID, name = this.PageBoardContext.PageForum.Name});
    }

    /// <summary>
    /// The user needs post access in the forum, locked forums only for moderators
    /// (all handlers, also when saving the topic).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageForumID == 0)
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            return;
        }

        if (!this.PageBoardContext.ForumPostAccess
            || this.PageBoardContext.PageForum.ForumFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet()
    {
        this.Input = new PostTopicInputModel {
            Persistent = true
        };

        // the name of a guest (the entered name is kept when the page is shown again)
        if (this.PageBoardContext.IsGuest)
        {
            this.Input.From = this.PageBoardContext.PageUser.DisplayOrUserName();
        }

        // the forum and the post access are checked by OnPageHandlerExecuting
        this.Input.Priority = 0;

        // a new topic applies to the current version of the product of the forum
        this.Input.Version = ProductVersions.Current(this.PageBoardContext.PageForum.Versions);

        // update options...
        if (this.PageBoardContext.IsGuest)
        {
            return this.Page();
        }

        // the page creates a new topic: there is no topic to watch yet
        this.Input.TopicWatch = this.PageBoardContext.PageUser.AutoWatchTopics;

        // the draft the user saved in this forum
        var draft = this.Get<IDraftService>().GetTopicDraft(this.Get<ICurrentForumUser>(), this.PageBoardContext.PageForumID);

        if (draft is not null)
        {
            this.Input.TopicSubject = draft.Subject;
            this.Input.TopicDescription = draft.Description;
            this.Input.Editor = draft.MessageText;
            this.DraftRestored = draft.Updated;
        }

        return this.Page();
    }

    /// <summary>
    /// Handles the PostReply click including: Replying, Editing and New post.
    /// </summary>
    public async Task<IActionResult> OnPostPostReplyAsync()
    {
        var posting = this.Get<IPostingService>();
        var actor = this.Get<ICurrentForumUser>();

        var command = new NewTopicCommand(
            this.PageBoardContext.PageForumID,
            this.Input.TopicSubject,
            this.Input.TopicDescription,
            this.Input.TopicStyles,
            this.Input.Editor,
            this.Input.Priority,
            this.Input.Persistent,
            this.Input.TopicWatch,
            this.Input.From,
            this.Input.TagsValue,
            this.Input.Version);

        // the form shows the guest name the way it is posted
        var validation = posting.ValidateNewTopic(actor, command);

        this.Input.From = validation.GuestName;

        if (this.NotifyIfFailed(validation.Result))
        {
            return this.Page();
        }

        // the event of the topic (members only, the fields are not shown to guests)
        if (this.EventError() is { } eventError)
        {
            return this.PageBoardContext.Notify(this.GetText("CALENDAR", eventError), MessageTypes.warning);
        }

        // a topic that is published later (the time between two posts does not apply)
        if (this.CanSchedule && this.Input.PublishAt.HasValue)
        {
            return await this.ScheduleAsync(command);
        }

        var result = await posting.CreateTopicAsync(actor, command with { GuestName = validation.GuestName });

        if (!result.Succeeded)
        {
            // the spam check deleted and banned the user
            return result.Error.Tag == PostingErrors.SpamUserDeleted ? this.Page() : this.FailureResult(result);
        }

        var newMessage = result.Value.Message;

        // the event of the topic (members only, the fields are not shown to guests)
        if (!this.PageBoardContext.IsGuest && this.Input.Event is { AddEvent: true })
        {
            await this.Get<ITopicEventService>().SaveAsync(
                actor,
                newMessage.TopicID,
                TopicEventHelper.ToCommand(this.Input.Event),
                this.PageBoardContext.PageUser.TimeZoneInfo);
        }

        // the end of the priority (sticky or announcement)
        if (this.GetPriorityEnd() is { } priorityEnd)
        {
            await this.Get<IScheduledTopicService>().SetPriorityEndAsync(actor, newMessage.TopicID, priorityEnd);
        }

        // vzrus^ the poll access controls are enabled and this is a new topic - we add the variables
        var attachPollParameter = this.PageBoardContext.ForumPollAccess;

        if (!result.Value.NeedsApproval)
        {
            if (!attachPollParameter || !this.Input.AddPoll)
            {
                // regular redirect...
                return this.Get<ILinkBuilder>().Redirect(
                    ForumPages.Posts,
                    new {t = newMessage.TopicID, name = newMessage.Topic.TopicName});
            }

            // poll edit redirect...
            return this.Get<ILinkBuilder>().Redirect(ForumPages.PollEdit, new {t = newMessage.TopicID});
        }

        // 't' variable is required only for poll and this is a attach poll token for attachments page
        if (!this.Input.AddPoll)
        {
            attachPollParameter = false;
        }

        // Tell user that his message will have to be approved by a moderator
        if (!attachPollParameter)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Moderated);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.PollEdit,
            new {ra = 1, t = newMessage.TopicID, f = this.PageBoardContext.PageForumID});
    }

    /// <summary>
    /// Previews the new Message
    /// </summary>
    public IActionResult OnPostPreview()
    {
        this.Input.PreviewMessage = this.Input.Editor;

        return this.Page();
    }

    /// <summary>
    /// Gets a value indicating whether the user publishes the topic later: admins, moderators and members with the
    /// priority access (the service checks it again).
    /// </summary>
    public bool CanSchedule =>
        !this.PageBoardContext.IsGuest && (this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess
                                                                       || this.PageBoardContext.ForumPriorityAccess);

    /// <summary>
    /// The error of the event fields (a text of CALENDAR), or <c>null</c>: a scheduled topic gets its event when it
    /// is published (edit the first post), upstream YAF.NET 84ebda62ac.
    /// </summary>
    /// <returns>The error, or <c>null</c>.</returns>
    private string EventError()
    {
        if (this.PageBoardContext.IsGuest || this.Input.Event is not { AddEvent: true })
        {
            return null;
        }

        return this.CanSchedule && this.Input.PublishAt.HasValue ? "SCHEDULED_EVENT" : TopicEventHelper.Validate(this.Input.Event);
    }

    /// <summary>
    /// The end of the priority of a sticky topic or announcement (UTC), from the time of the user.
    /// </summary>
    /// <returns>The time, or <c>null</c>.</returns>
    private DateTime? GetPriorityEnd()
    {
        if (this.Input.Priority == 0 || !this.PageBoardContext.ForumPriorityAccess || !this.Input.PriorityEnd.HasValue)
        {
            return null;
        }

        return DateTimeHelper.UserTimeToUtc(this.Input.PriorityEnd.Value, this.PageBoardContext.PageUser.TimeZoneInfo);
    }

    /// <summary>
    /// Schedules the topic: My Drafts lists it until it is published.
    /// </summary>
    /// <param name="command">The new topic.</param>
    /// <returns>My Drafts.</returns>
    private async Task<IActionResult> ScheduleAsync(NewTopicCommand command)
    {
        var publishAt = DateTimeHelper.UserTimeToUtc(this.Input.PublishAt!.Value, this.PageBoardContext.PageUser.TimeZoneInfo);

        var result = await this.Get<IScheduledTopicService>().ScheduleAsync(
                         this.Get<ICurrentForumUser>(),
                         command,
                         publishAt,
                         this.GetPriorityEnd());

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        this.PageBoardContext.SessionNotify(
            this.GetTextFormatted("SCHEDULED", this.Get<IDateTimeService>().FormatDateTime(publishAt)),
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.MyDrafts);
    }
}
