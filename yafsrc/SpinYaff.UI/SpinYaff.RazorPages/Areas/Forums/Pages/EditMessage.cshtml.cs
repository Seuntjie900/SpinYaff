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

using SpinYaff.Types.Models;

namespace SpinYaff.Pages;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// The Edit message Page.
/// </summary>
public class EditMessageModel : ForumPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditMessageInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the Topic Priorities.
    /// </summary>
    public IReadOnlyCollection<SelectListItem> Priorities => StaticDataHelper.TopicPriorities();

    /// <summary>
    /// Initializes a new instance of the <see cref="EditMessageModel"/> class.
    /// </summary>
    public EditMessageModel()
        : base("POSTMESSAGE", ForumPages.EditMessage)
    {
        this.PageBoardContext.CurrentForumPage.PageTitle = this.GetText("EDIT");
    }

    /// <summary>
    /// Canceling Posting New Message Or editing Message.
    /// </summary>
    public IActionResult OnPostCancel()
    {
        // reply to existing topic or editing of existing topic
        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new {t = this.PageBoardContext.PageTopicID, name = this.PageBoardContext.PageTopic.TopicName});
    }

    /// <summary>
    /// Only the author (or a moderator) can edit the post, also when saving (all handlers).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageMessage is null || !this.CanEditPostCheck())
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        this.Input = new EditMessageInputModel();

        if (this.PageBoardContext.PageMessage is null)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (!this.PageBoardContext.ForumPostAccess && !this.PageBoardContext.ForumReplyAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (!this.CanEditPostCheck())
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // Ederon : 9/9/2007 - moderators can reply in locked topics
        if (this.PageBoardContext.PageTopic.TopicFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Posts,
                new {t = this.PageBoardContext.PageTopicID, name = this.PageBoardContext.PageTopic.TopicName});
        }

        this.Input.Priority = 0;

        // update options...
        if (!this.PageBoardContext.IsGuest)
        {
            if (this.PageBoardContext.PageTopicID > 0)
            {
                this.Input.TopicWatch = await this.Get<ITopicService>().IsWatchingAsync(
                                            this.Get<ICurrentForumUser>(),
                                            this.PageBoardContext.PageTopicID);
            }
            else
            {
                this.Input.TopicWatch = this.PageBoardContext.PageUser.AutoWatchTopics;
            }
        }

        // editing a message...
        await this.InitEditedPostAsync();

        return this.Page();
    }

    /// <summary>
    /// The create page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);

        // add topic link...
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        // editing..
        this.PageBoardContext.PageLinks.AddLink(this.GetText("EDIT"));
    }

    /// <summary>
    /// Handles the PostReply click including: Replying, Editing and New post.
    /// </summary>
    public async Task<IActionResult> OnPostPostReplyAsync()
    {
        var posting = this.Get<IPostingService>();
        var actor = this.Get<ICurrentForumUser>();

        var command = new EditMessageCommand(
            this.PageBoardContext.PageMessage.ID,
            this.Input.TopicSubject,
            this.Input.TopicDescription,
            this.Input.TopicStyles,
            this.Input.Editor,
            this.Input.Priority,
            this.Input.ReasonEditor,
            this.Input.Persistent,
            this.Input.TopicWatch,
            this.Input.From,
            this.Input.TagsValue,
            this.Input.Version);

        // the form shows the guest name the way it is posted
        var validation = await posting.ValidateEditAsync(actor, command);

        this.Input.From = validation.GuestName;

        if (this.NotifyIfFailed(validation.Result))
        {
            return this.Page();
        }

        // the event of the topic (the fields are only shown in the first post)
        if (this.CanEditEvent && TopicEventHelper.Validate(this.Input.Event) is { } eventError)
        {
            return this.PageBoardContext.Notify(this.GetText("CALENDAR", eventError), MessageTypes.warning);
        }

        if (!this.PageBoardContext.ForumEditAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var result = await posting.EditAsync(actor, command with { GuestName = validation.GuestName });

        if (!result.Succeeded)
        {
            // the spam check deleted and banned the user
            return result.Error.Tag == PostingErrors.SpamUserDeleted ? this.Page() : this.FailureResult(result);
        }

        // the event of the topic (the fields are only shown in the first post)
        if (this.CanEditEvent)
        {
            await this.Get<ITopicEventService>().SaveAsync(
                actor,
                this.PageBoardContext.PageTopicID,
                TopicEventHelper.ToCommand(this.Input.Event),
                this.PageBoardContext.PageUser.TimeZoneInfo);
        }

        // the end of the priority (sticky or announcement), with the priority field
        if (this.PageBoardContext.ForumPriorityAccess && this.CanEditTopic)
        {
            DateTime? priorityEnd = this.Input.Priority > 0 && this.Input.PriorityEnd.HasValue
                                        ? DateTimeHelper.UserTimeToUtc(
                                            this.Input.PriorityEnd.Value,
                                            this.PageBoardContext.PageUser.TimeZoneInfo)
                                        : null;

            await this.Get<IScheduledTopicService>().SetPriorityEndAsync(actor, this.PageBoardContext.PageTopicID, priorityEnd);
        }

        if (!result.Value.NeedsApproval)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Post,
                new {m = result.Value.Message.ID, name = this.PageBoardContext.PageTopic.TopicName});
        }

        // Tell user that his message will have to be approved by a moderator
        return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Moderated);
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
    /// Gets a value indicating whether the event of the topic is edited too: in the first post, for the users who
    /// edit the topic (upstream YAF.NET 84ebda62ac).
    /// </summary>
    public bool CanEditEvent =>
        !this.PageBoardContext.IsGuest && this.PageBoardContext.PageMessage.Position == 0 && this.CanEditTopic;

    /// <summary>
    /// Gets a value indicating whether the version of the product the topic applies to can be changed (the first post,
    /// a forum with versions; upstream YAF.NET bd7208e134).
    /// </summary>
    public bool CanEditVersion =>
        this.PageBoardContext.PageMessage.Position == 0 && this.CanEditTopic
                                                        && ProductVersions.Parse(this.PageBoardContext.PageForum.Versions).Count > 0;

    /// <summary>
    /// Gets a value indicating whether the subject, description and tags of the topic are edited too: the topic
    /// starter in the own first post, or a moderator (not a member who edits a wiki post).
    /// </summary>
    public bool CanEditTopic =>
        this.PageBoardContext.PageTopic.UserID == this.PageBoardContext.PageMessage.UserID
        && this.PageBoardContext.PageMessage.UserID == this.PageBoardContext.PageUserID
        || this.PageBoardContext.ForumModeratorAccess;

    /// <summary>
    /// The can edit post check.
    /// </summary>
    /// <returns>
    /// Returns if user can edit post check.
    /// </returns>
    private bool CanEditPostCheck()
    {
        var message = this.PageBoardContext.PageMessage;

        // locked by a moderator
        var postLocked = message.MessageFlags.IsLocked;

        // the lock period starts when the post was written, editing does not extend it
        if (!postLocked && !this.PageBoardContext.IsAdmin && this.PageBoardContext.BoardSettings.LockPosts > 0
            && message.Posted.AddDays(this.PageBoardContext.BoardSettings.LockPosts) < DateTime.UtcNow)
        {
            postLocked = true;
        }

        // get  forum information
        var forumInfo = this.PageBoardContext.PageForum;

        // moderators can edit in locked topics, everybody needs edit access (all guests are the same user:
        // a guest can only edit the guest posts of the own address, like the edit button of the post)
        return (!postLocked && !forumInfo.ForumFlags.IsLocked && !this.PageBoardContext.PageTopic.TopicFlags.IsLocked
                && message.UserID == this.PageBoardContext.PageUserID
                && (!this.PageBoardContext.IsGuest || message.IP == this.HttpContext.GetUserRealIPAddress())
                || this.PageBoardContext.ForumModeratorAccess) && this.PageBoardContext.ForumEditAccess
               || WikiPostHelper.CanEditAsWiki(
                   this.PageBoardContext,
                   message.MessageFlags,
                   this.PageBoardContext.PageTopic.TopicFlags,
                   forumInfo.ForumFlags);
    }

    /// <summary>
    /// The initializes the edited post.
    /// </summary>
    private async Task InitEditedPostAsync()
    {
        if (this.CanEditEvent)
        {
            this.Input.Event = TopicEventHelper.ToInput(
                this.Get<ITopicEventService>().GetEvent(this.PageBoardContext.PageTopicID),
                this.PageBoardContext.PageUser.TimeZoneInfo);
        }

        // the end of the priority in the time zone of the user (minutes, the field has no seconds)
        if (this.PageBoardContext.PageTopic.PriorityEnd is { } priorityEnd)
        {
            var userTime = this.Get<IDateTimeService>().GetUserDateTime(priorityEnd, this.PageBoardContext.PageUser.TimeZoneInfo);

            this.Input.PriorityEnd = userTime.AddSeconds(-userTime.Second).AddMilliseconds(-userTime.Millisecond);
        }

        if (this.PageBoardContext.PageMessage.MessageFlags.IsHtml)
        {
            // If the message is in HTML but the editor uses YafBBCode, convert the message text to BBCode
            this.PageBoardContext.PageMessage.MessageText = await this.Get<IBBCodeService>()
                .ConvertHtmlToBBCodeForEditAsync(this.PageBoardContext.PageMessage.MessageText);
        }

        this.Input.Editor = BBCodeHelper.DecodeCodeBlocks(this.PageBoardContext.PageMessage.MessageText);

        this.Input.TopicSubject = HttpUtility.HtmlDecode(this.PageBoardContext.PageTopic.TopicName);
        this.Input.TopicDescription = HttpUtility.HtmlDecode(this.PageBoardContext.PageTopic.Description);

        this.Input.TopicStyles = this.PageBoardContext.PageTopic.Styles;

        this.Input.Priority = this.PageBoardContext.PageTopic.Priority;

        this.Input.ReasonEditor = HttpUtility.HtmlDecode(this.PageBoardContext.PageMessage.EditReason);

        // the first post shows the option of the topic
        this.Input.Persistent = this.PageBoardContext.PageMessage.Position == 0
                                    ? this.PageBoardContext.PageTopic.TopicFlags.IsPersistent
                                    : this.PageBoardContext.PageMessage.MessageFlags.IsPersistent;

        var topicsList = this.Get<ITopicQueryService>().GetTopicTags(this.PageBoardContext.PageTopicID);

        if (topicsList.Count == 0)
        {
            return;
        }

        this.Input.Version = this.PageBoardContext.PageTopic.Version;


        this.Input.TagsValue = topicsList.Select(t => t.Item2.TagName).ToDelimitedString(",");
        this.Input.Tags = topicsList.Select(t => t.Item2.TagName);
    }

}
