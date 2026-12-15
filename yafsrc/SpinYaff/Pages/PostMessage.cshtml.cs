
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

using System.Linq;
using System.Threading.Tasks;
using System.Web;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// The post message Page.
/// </summary>
public class PostMessageModel : ForumPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public PostMessageInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the time of the draft that is shown in the editor (or null).
    /// </summary>
    public DateTime? DraftRestored { get; set; }

    /// <summary>
    /// The edit or quoted message.
    /// </summary>
    private Message quotedMessage;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostMessageModel"/> class.
    /// </summary>
    public PostMessageModel()
        : base("POSTMESSAGE", ForumPages.PostMessage)
    {
        this.PageBoardContext.CurrentForumPage.PageTitle = this.GetText("reply");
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
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);

        // add topic link...
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        // add "reply" text...
        this.PageBoardContext.PageLinks.AddLink(this.GetText("reply"));
    }

    /// <summary>
    /// The topic must exist and the user needs reply access, locked topics and forums only for moderators
    /// (all handlers, also when saving the reply).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageTopic is null)
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            return;
        }

        // replying needs the reply access (the post access is for new topics)
        if (this.PageBoardContext.PageForumID == 0 ||
            !this.PageBoardContext.ForumReplyAccess ||
            ((this.PageBoardContext.PageTopic.TopicFlags.IsLocked || this.PageBoardContext.PageForum.ForumFlags.IsLocked)
             && !this.PageBoardContext.ForumModeratorAccess))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(int? q = null, string text = null)
    {
        // in case topic is deleted or not existent
        if (this.PageBoardContext.PageTopic is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.Input = new PostMessageInputModel();

        // the name of a guest (the entered name is kept when the page is shown again)
        if (this.PageBoardContext.IsGuest)
        {
            this.Input.From = this.PageBoardContext.PageUser.DisplayOrUserName();
        }

        if (this.PageBoardContext.PageForumID == 0 ||
            !this.PageBoardContext.ForumReplyAccess ||
            (this.PageBoardContext.PageTopic.TopicFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (this.PageBoardContext.PageForum.ForumFlags.IsLocked
            && !this.PageBoardContext.ForumModeratorAccess)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.AccessDenied);
        }

        // we reply to a post with a quote
        if (q.HasValue)
        {
            this.quotedMessage = this.Get<ITopicQueryService>().GetMessage(q.Value);

            if (this.quotedMessage != null)
            {
                if (text.IsSet())
                {
                    var quotedMessageText = HttpUtility.UrlDecode(text);

                    this.quotedMessage.MessageText = quotedMessageText;
                }

                if (!this.CanQuoteMessage(this.quotedMessage) || !this.CanQuotePostCheck(this.PageBoardContext.PageTopic))
                {
                    return this.Get<ILinkBuilder>().AccessDenied();
                }
            }
        }

        // update options...
        if (!this.PageBoardContext.IsGuest)
        {
            // "topics I post to" (auto watch) also for the replies (it was only used without a topic)
            this.Input.TopicWatch = this.PageBoardContext.PageUser.AutoWatchTopics
                                    || this.PageBoardContext.PageTopicID > 0
                                    && await this.Get<ITopicService>().IsWatchingAsync(
                                           this.Get<ICurrentForumUser>(),
                                           this.PageBoardContext.PageTopicID);

            // the draft the user saved for this topic (a quote is added below it)
            var draft = this.Get<IDraftService>().GetReplyDraft(this.Get<ICurrentForumUser>(), this.PageBoardContext.PageTopicID);

            if (draft is not null)
            {
                this.Input.Editor = draft.MessageText.IsSet() ? $"{draft.MessageText.TrimEnd()}\r\n" : null;
                this.DraftRestored = draft.Updated;
            }
        }

        if (this.quotedMessage != null && q.HasValue)
        {
            if (this.Get<ISessionService>().MultiQuoteIds != null)
            {
                var quoteId = q;
                var multiQuote = new MultiQuote
                    { MessageID = quoteId.Value, TopicID = this.PageBoardContext.PageTopicID };

                if (!this.Get<ISessionService>().MultiQuoteIds.Exists(m => m.MessageID.Equals(quoteId)))
                {
                    this.Get<ISessionService>().MultiQuoteIds.Add(multiQuote);
                }

                // the ids of the multi quote list come from the client, only quote what can be quoted here
                var messages = this.Get<ITopicQueryService>().GetMessages(
                    this.Get<ISessionService>().MultiQuoteIds.Select(i => i.MessageID)).Where(this.CanQuoteMessage);

                foreach (var quoted in messages)
                {
                    await this.InitQuotedReplyAsync(quoted);
                }

                // Clear Multi-quotes
                this.Get<ISessionService>().MultiQuoteIds = null;
            }
            else
            {
                await this.InitQuotedReplyAsync(this.quotedMessage);
            }
        }

        return this.Page();
    }

    /// <summary>
    /// Handles the PostReply click including: Replying, Editing and New post.
    /// </summary>
    public async Task<IActionResult> OnPostPostReplyAsync(int? q = null)
    {
        var posting = this.Get<IPostingService>();
        var actor = this.Get<ICurrentForumUser>();

        var command = new ReplyCommand(
            this.PageBoardContext.PageTopicID,
            q,
            this.Input.Editor,
            this.Input.Persistent,
            this.Input.TopicWatch,
            this.Input.From);

        // the form shows the guest name the way it is posted
        var validation = posting.ValidateReply(actor, command);

        this.Input.From = validation.GuestName;

        if (this.NotifyIfFailed(validation.Result))
        {
            return this.Page();
        }

        var result = await posting.ReplyAsync(actor, command with { GuestName = validation.GuestName });

        if (!result.Succeeded)
        {
            // the spam check deleted and banned the user
            return result.Error.Tag == PostingErrors.SpamUserDeleted ? this.Page() : this.FailureResult(result);
        }

        if (!result.Value.NeedsApproval)
        {
            // regular redirect...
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
    /// Checks if the message can be quoted by the current user.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>Returns if the message can be quoted</returns>
    private bool CanQuoteMessage(Message message)
    {
        // only posts of this topic, deleted and not approved posts (of others) only for moderators
        if (message.TopicID != this.PageBoardContext.PageTopicID)
        {
            return false;
        }

        return MessageAccessHelper.CanViewMessage(
            message,
            this.PageBoardContext.PageUserID,
            this.PageBoardContext.ForumModeratorAccess);
    }

    /// <summary>
    /// Checks if the user can quote posts in the topic.
    /// </summary>
    /// <param name="topicInfo">The topic.</param>
    /// <returns>Returns if posts can be quoted</returns>
    private bool CanQuotePostCheck(Topic topicInfo)
    {
        // get topic and forum information
        var forumInfo = this.PageBoardContext.PageForum;

        if (topicInfo is null || forumInfo is null)
        {
            return false;
        }

        // Ederon : 9/9/2007 - moderator can reply to locked topics
        return (!forumInfo.ForumFlags.IsLocked && !topicInfo.TopicFlags.IsLocked)
               || (this.PageBoardContext.ForumModeratorAccess && this.PageBoardContext.ForumReplyAccess);
    }

    /// <summary>
    /// Initializes the quoted reply.
    /// </summary>
    /// <param name="message">
    /// The current TypedMessage.
    /// </param>
    private async Task InitQuotedReplyAsync(Message message)
    {
        var messageContent = BBCodeHelper.DecodeCodeBlocks(message.MessageText);

        if (this.PageBoardContext.BoardSettings.RemoveNestedQuotes)
        {
            messageContent = this.Get<IFormatMessage>().RemoveNestedQuotes(messageContent);
        }

        if (message.MessageFlags.IsHtml)
        {
            // If the message is in HTML but the editor uses YafBBCode, convert the message text to BBCode
            messageContent = await this.Get<IBBCodeService>().ConvertHtmlToBBCodeForEditAsync(messageContent);
        }

        // Ensure quoted replies have bad words removed from them
        messageContent = this.Get<IBadWordReplace>().Replace(messageContent);

        // Remove HIDDEN Text
        messageContent = this.Get<IFormatMessage>().RemoveHiddenBBCodeContent(messageContent);

        // Quote the original message
        this.Input.Editor +=
            $"[quote={this.Get<IUserDisplayName>().GetNameById(message.UserID.ToType<int>())};{message.ID}]{messageContent}[/quote]\r\n"
                .TrimStart();
    }

}
