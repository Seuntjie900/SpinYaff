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

namespace SpinYaff.Core.Services.Posting;

using System;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Core.Utilities.StringUtils;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// Creating topics, replying and editing messages (moved from the PostTopic, PostMessage and
/// EditMessage pages and the quick reply of <c>PostsModalController</c>).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal partial class PostingService : IPostingService, IHaveServiceLocator
{
    /// <summary>
    /// The localization page of new topics.
    /// </summary>
    private const string TopicPage = "POSTTOPIC";

    /// <summary>
    /// The localization page of replies and edits.
    /// </summary>
    private const string MessagePage = "POSTMESSAGE";

    /// <summary>
    /// The maximum length of a guest name.
    /// </summary>
    private const int MaxGuestNameLength = 100;

    /// <summary>
    /// The line break of the spam log descriptions (the raw string literals of the pages, the sources are CRLF).
    /// </summary>
    private const string NewLine = "\r\n";

    /// <summary>
    /// The encoder of the edit reason.
    /// </summary>
    private readonly UnicodeEncoder unicodeEncoder = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PostingService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public PostingService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <summary>
    /// What the spam check decided.
    /// </summary>
    private enum SpamVerdict
    {
        /// <summary>
        /// Not spam (or the check was skipped, or the board ignores spam).
        /// </summary>
        None,

        /// <summary>
        /// The message is saved unapproved.
        /// </summary>
        Flagged,

        /// <summary>
        /// The message is rejected.
        /// </summary>
        Rejected,

        /// <summary>
        /// The user was deleted and banned.
        /// </summary>
        UserDeleted
    }

    /// <summary>
    /// Gets the board settings.
    /// </summary>
    private BoardSettings BoardSettings => this.Get<BoardSettings>();

    /// <inheritdoc />
    public PostValidation ValidateNewTopic(IForumActor actor, NewTopicCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        var (result, guestName) = this.ValidateBodyAndGuestName(actor, command.Body, command.GuestName, TopicPage);

        if (!result.Succeeded)
        {
            return new PostValidation(result, guestName);
        }

        if (HtmlTagHelper.StripHtml(command.Subject).IsNotSet())
        {
            return new PostValidation(ServiceResult.Fail(MessagePage, "NEED_SUBJECT"), guestName);
        }

        if (!actor.HasViewPermission((ViewPermissions)this.BoardSettings.AllowCreateTopicsSameName)
            && this.GetRepository<Topic>().CheckForDuplicate(HtmlTagHelper.StripHtml(command.Subject).Trim()))
        {
            return new PostValidation(ServiceResult.Fail(TopicPage, "SUBJECT_EXISTS"), guestName);
        }

        return new PostValidation(ServiceResult.Ok(), guestName);
    }

    /// <inheritdoc />
    public PostValidation ValidateReply(IForumActor actor, ReplyCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        var (result, guestName) = this.ValidateBodyAndGuestName(actor, command.Body, command.GuestName, MessagePage);

        return new PostValidation(result, guestName);
    }

    /// <inheritdoc />
    public async Task<PostValidation> ValidateEditAsync(IForumActor actor, EditMessageCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        var (result, guestName) = this.ValidateBodyAndGuestName(actor, command.Body, command.GuestName, MessagePage);

        if (!result.Succeeded)
        {
            return new PostValidation(result, guestName);
        }

        var message = await this.GetRepository<Message>().GetByIdAsync(command.MessageId);
        var topic = message is null ? null : await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);

        if (topic is null)
        {
            return new PostValidation(ServiceResult.NotFound(), guestName);
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, topic.ForumID);

        return new PostValidation(this.ValidateEditSubject(actor, command, message, topic, rights), guestName);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> CheckFloodDelayAsync(IForumActor actor, int forumId, string localizationPage = MessagePage)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forumId);

        return this.CheckFloodDelay(actor, rights, localizationPage);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PostOutcome>> CreateTopicAsync(
        IForumActor actor,
        NewTopicCommand command,
        PostingOptions options = null)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        options ??= PostingOptions.Default;

        var forum = await this.GetRepository<Forum>().GetByIdAsync(command.ForumId);

        if (forum is null)
        {
            return ServiceResult<PostOutcome>.From(ServiceResult.NotFound());
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);
        var isAdminOrModerator = actor.IsAdmin || rights.Moderate;

        // post access, locked forums only for moderators
        if (!options.SkipAccessCheck && (!rights.Post || forum.ForumFlags.IsLocked && !rights.Moderate))
        {
            return ServiceResult<PostOutcome>.From(ServiceResult.AccessDenied());
        }

        var validation = this.ValidateNewTopic(actor, command);

        if (!validation.Result.Succeeded)
        {
            return ServiceResult<PostOutcome>.From(validation.Result);
        }

        var guestName = validation.GuestName;

        // the limits of a new member (links, posts a day)
        if (this.NewMemberFailure(actor, command.Body, true) is { } newMember)
        {
            return ServiceResult<PostOutcome>.From(newMember);
        }

        if (!options.SkipFloodCheck)
        {
            var flood = this.CheckFloodDelay(actor, rights, TopicPage);

            if (!flood.Succeeded)
            {
                return ServiceResult<PostOutcome>.From(flood);
            }
        }

        var verdict = SpamVerdict.None;

        if (!options.SkipSpamCheck && !isAdminOrModerator)
        {
            verdict = await this.CheckForSpamAsync(
                          actor,
                          actor.IsGuest ? guestName : actor.User.DisplayOrUserName(),
                          CleanForSpamCheck(command.Body),
                          spamResult => $"Spam Check detected possible SPAM ({spamResult}){NewLine}{new string(' ', 27)}posted by PageUser: {(actor.IsGuest ? "Guest" : actor.User.DisplayOrUserName())}");

            var rejected = RejectionResult(verdict, TopicPage);

            if (rejected is not null)
            {
                return rejected;
            }
        }

        var isPossibleSpamMessage = verdict == SpamVerdict.Flagged;

        var approved = DetermineApproval(
            actor,
            forum,
            isAdminOrModerator,
            isNewTopic: true,
            spamApproved: !isPossibleSpamMessage,
            options.ForceApproved);

        // make message flags
        var messageFlags = new MessageFlags
                               {
                                   IsHtml = false, IsBBCode = true, IsPersistent = command.Persistent, IsApproved = approved
                               };

        // Save to Db
        var (topic, message) = await this.GetRepository<Topic>().SaveNewAsync(
                                   forum,
                                   HtmlTagHelper.StripHtml(command.Subject),
                                   string.Empty,
                                   // only moderators and admins can style the topic title (the field is only shown to them)
                                   this.BoardSettings.UseStyledTopicTitles && isAdminOrModerator
                                       ? HtmlTagHelper.StripHtml(command.Styles)
                                       : string.Empty,
                                   HtmlTagHelper.StripHtml(command.Description),
                                   HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(command.Body)),
                                   actor.User,
                                   // sticky topics and announcements need priority access
                                   rights.Priority ? (short)Math.Clamp(command.Priority, 0, 2) : (short)0,
                                   actor.IsGuest ? guestName : actor.User.Name,
                                   actor.IsGuest ? guestName : actor.User.DisplayName,
                                   IpAddressOf(actor),
                                   DateTime.UtcNow,
                                   messageFlags);

        message.Topic = topic;

        // the version of the product the topic applies to (upstream YAF.NET bd7208e134)
        if (ProductVersions.Find(command.Version, forum.Versions) is { } version)
        {
            await this.GetRepository<Topic>().UpdateOnlyAsync(() => new Topic { Version = version }, t => t.ID == topic.ID);

            topic.Version = version;
        }

        if (options.ExternalLink is not null)
        {
            // the entity of an extension that the topic discusses
            await this.GetRepository<ExternalLink>().AddAsync(actor.BoardId, options.ExternalLink, topic.ID, null);
        }

        if (command.Watch)
        {
            // subscribe to this topic...
            await this.GetRepository<WatchTopic>().AddAsync(actor.UserId, topic.ID);
        }

        // Add tags (also to a topic that needs the approval and without the activity stream of the user)
        if (command.Tags.IsSet())
        {
            await this.GetRepository<TopicTag>().AddTagsToTopicAsync(command.Tags, message.TopicID);

            // the post was added to the search index before the tags were saved
            await this.GetRepository<Message>().UpdateSearchIndexOfTopicAsync(message.TopicID);
        }

        var isApproved = message.MessageFlags.IsApproved;

        if (isApproved)
        {
            if (options.SendWatchNotifications)
            {
                await this.Get<ISendNotification>().ToWatchingUsersAsync(message, true);
            }

            if (!actor.IsGuest && actor.User.Activity)
            {
                var strippedMessage = HtmlTagHelper.StripHtml(command.Body);

                // Handle Mentions and User Quoting
                await MentionHelper.NotifyMentionedAndQuotedUsersAsync(
                    strippedMessage,
                    forum.ID,
                    message.TopicID,
                    message.ID,
                    actor.UserId);

                this.Get<IActivityStream>().AddTopicToStream(
                    actor.User,
                    message.TopicID,
                    message.ID,
                    HtmlTagHelper.StripHtml(command.Subject),
                    strippedMessage);
            }
        }
        else if (this.BoardSettings.EmailModeratorsOnModeratedPost)
        {
            // not approved, notify moderators
            await this.Get<ISendNotification>().ToModeratorsThatMessageNeedsApprovalAsync(
                forum.ID,
                message.ID,
                isPossibleSpamMessage);
        }

        // the topic is posted, its draft is not needed any more
        await this.Get<IDraftService>().DeleteTopicDraftAsync(actor, command.ForumId);

        return ServiceResult.Ok(new PostOutcome(topic, message, !isApproved, isPossibleSpamMessage));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PostOutcome>> ReplyAsync(
        IForumActor actor,
        ReplyCommand command,
        PostingOptions options = null)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        options ??= PostingOptions.Default;

        var topic = await this.GetRepository<Topic>().GetByIdAsync(command.TopicId);
        var forum = topic is null ? null : await this.GetRepository<Forum>().GetByIdAsync(topic.ForumID);

        if (forum is null)
        {
            return ServiceResult<PostOutcome>.From(ServiceResult.NotFound());
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);
        var isAdminOrModerator = actor.IsAdmin || rights.Moderate;

        // replying needs the reply access (the post access is for new topics), locked topics and forums only for moderators
        if (!options.SkipAccessCheck
            && (!rights.Reply || (topic.TopicFlags.IsLocked || forum.ForumFlags.IsLocked) && !rights.Moderate))
        {
            return ServiceResult<PostOutcome>.From(ServiceResult.AccessDenied());
        }

        var validation = this.ValidateReply(actor, command);

        if (!validation.Result.Succeeded)
        {
            return ServiceResult<PostOutcome>.From(validation.Result);
        }

        var guestName = validation.GuestName;

        // the limits of a new member (links, posts a day)
        if (this.NewMemberFailure(actor, command.Body, true) is { } newMember)
        {
            return ServiceResult<PostOutcome>.From(newMember);
        }

        if (!options.SkipFloodCheck)
        {
            var flood = this.CheckFloodDelay(actor, rights, MessagePage);

            if (!flood.Succeeded)
            {
                return ServiceResult<PostOutcome>.From(flood);
            }
        }

        var verdict = SpamVerdict.None;

        if (!options.SkipSpamCheck && !isAdminOrModerator)
        {
            verdict = await this.CheckForSpamAsync(
                          actor,
                          actor.IsGuest ? guestName : actor.User.DisplayOrUserName(),
                          CleanForSpamCheck(command.Body),
                          spamResult => $"Spam Check detected possible SPAM ({spamResult}) Original message: [{command.Body}]{NewLine}{new string(' ', 33)}posted by PageUser: {(actor.IsGuest ? "Guest" : actor.User.DisplayOrUserName())}");

            var rejected = RejectionResult(verdict, MessagePage);

            if (rejected is not null)
            {
                return rejected;
            }
        }

        var isPossibleSpamMessage = verdict == SpamVerdict.Flagged;

        var approved = DetermineApproval(
            actor,
            forum,
            isAdminOrModerator,
            isNewTopic: false,
            spamApproved: !isPossibleSpamMessage,
            options.ForceApproved);

        // make message flags
        var messageFlags = new MessageFlags
                               {
                                   IsHtml = false, IsBBCode = true, IsPersistent = command.Persistent, IsApproved = approved
                               };

        var message = await this.GetRepository<Message>().SaveNewAsync(
                          forum,
                          topic,
                          actor.User,
                          HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(command.Body)),
                          actor.IsGuest ? guestName : null,
                          IpAddressOf(actor),
                          DateTime.UtcNow,
                          command.ReplyToMessageId,
                          messageFlags);

        message.Topic = topic;

        await this.UpdateWatchTopicAsync(actor.UserId, topic.ID, command.Watch);

        var isApproved = message.MessageFlags.IsApproved;

        if (isApproved)
        {
            if (options.SendWatchNotifications)
            {
                await this.Get<ISendNotification>().ToWatchingUsersAsync(message);
            }

            if (!actor.IsGuest && actor.User.Activity)
            {
                // Handle Mentions and User Quoting
                await MentionHelper.NotifyMentionedAndQuotedUsersAsync(
                    HtmlTagHelper.StripHtml(command.Body),
                    forum.ID,
                    topic.ID,
                    message.ID,
                    actor.UserId);

                this.Get<IActivityStream>().AddReplyToStream(
                    actor.User,
                    topic.ID,
                    message.ID,
                    topic.TopicName,
                    command.Body);
            }
        }
        else if (this.BoardSettings.EmailModeratorsOnModeratedPost)
        {
            // not approved, notify moderators
            await this.Get<ISendNotification>().ToModeratorsThatMessageNeedsApprovalAsync(
                forum.ID,
                message.ID,
                isPossibleSpamMessage);
        }

        // the reply is posted, its draft is not needed any more
        await this.Get<IDraftService>().DeleteReplyDraftAsync(actor, topic.ID);

        return ServiceResult.Ok(new PostOutcome(topic, message, !isApproved, isPossibleSpamMessage));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PostOutcome>> QuickReplyAsync(IForumActor actor, QuickReplyCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(command.TopicId);
        var forum = topic is null ? null : await this.GetRepository<Forum>().GetByIdAsync(topic.ForumID);

        if (topic is null || forum is null || topic.TopicFlags.IsDeleted)
        {
            return ServiceResult<PostOutcome>.From(ServiceResult.AccessDenied());
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);
        var isAdminOrModerator = actor.IsAdmin || rights.Moderate;

        // locked topics and forums only accept replies from moderators
        if (!rights.Reply || (topic.TopicFlags.IsLocked || forum.ForumFlags.IsLocked) && !rights.Moderate)
        {
            return ServiceResult<PostOutcome>.From(ServiceResult.AccessDenied());
        }

        if (command.Body.IsNotSet())
        {
            // EMPTY_MESSAGE is on many pages: without the page the text of the first one (achievements) was shown
            return ServiceResult<PostOutcome>.From(ServiceResult.Fail("POSTS", "EMPTY_MESSAGE"));
        }

        // No need to check whitespace if they are actually posting something
        if (this.BoardSettings.MaxPostSize > 0 && command.Body.Length >= this.BoardSettings.MaxPostSize)
        {
            return ServiceResult<PostOutcome>.From(ServiceResult.Fail(MessagePage, "ISEXCEEDED"));
        }

        // the limits of a new member (links, posts a day)
        if (this.NewMemberFailure(actor, command.Body, true) is { } newMember)
        {
            return ServiceResult<PostOutcome>.From(newMember);
        }

        var flood = this.CheckFloodDelay(actor, rights, MessagePage);

        if (!flood.Succeeded)
        {
            return ServiceResult<PostOutcome>.From(flood);
        }

        // post message... (prepared like the other post forms, the content of code blocks is encoded)
        var body = HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(command.Body));

        var verdict = SpamVerdict.None;

        if (!isAdminOrModerator)
        {
            verdict = await this.CheckForSpamAsync(
                          actor,
                          actor.IsGuest ? "Guest" : actor.User.DisplayOrUserName(),
                          body,
                          spamResult => $"Spam Check detected possible SPAM ({spamResult}) Original message: [{body}]{NewLine}{new string(' ', 31)}posted by User: {(actor.IsGuest ? "Guest" : actor.User.DisplayOrUserName())}",
                          flaggedSuffix: ", it was flagged as unapproved post");

            var rejected = RejectionResult(verdict, MessagePage);

            if (rejected is not null)
            {
                return rejected;
            }
        }

        // the watch topic option of the dialog (also for admins and moderators)
        if (!actor.IsGuest)
        {
            await this.UpdateWatchTopicAsync(actor.UserId, topic.ID, command.Watch);
        }

        var isPossibleSpamMessage = verdict == SpamVerdict.Flagged;

        var messageFlags = new MessageFlags
                               {
                                   IsHtml = false,
                                   IsBBCode = true,
                                   IsApproved = DetermineApproval(
                                       actor,
                                       forum,
                                       isAdminOrModerator,
                                       isNewTopic: false,
                                       spamApproved: !isPossibleSpamMessage,
                                       forceApproved: null)
                               };

        var message = await this.GetRepository<Message>().SaveNewAsync(
                          forum,
                          topic,
                          actor.User,
                          body,
                          null,
                          IpAddressOf(actor),
                          DateTime.UtcNow,
                          null,
                          messageFlags);

        message.Topic = topic;

        if (messageFlags.IsApproved)
        {
            // send new post notification to users watching this topic/forum
            await this.Get<ISendNotification>().ToWatchingUsersAsync(message);

            if (!actor.IsGuest && actor.User.Activity)
            {
                // the mentioned and quoted users (like for the reply page)
                await MentionHelper.NotifyMentionedAndQuotedUsersAsync(body, forum.ID, topic.ID, message.ID, actor.UserId);

                this.Get<IActivityStream>().AddReplyToStream(actor.User, topic.ID, message.ID, topic.TopicName, body);
            }
        }
        else if (this.BoardSettings.EmailModeratorsOnModeratedPost)
        {
            // not approved, notify moderators
            await this.Get<ISendNotification>().ToModeratorsThatMessageNeedsApprovalAsync(
                forum.ID,
                message.ID,
                isPossibleSpamMessage);
        }

        // the reply is posted, its draft is not needed any more
        await this.Get<IDraftService>().DeleteReplyDraftAsync(actor, topic.ID);

        return ServiceResult.Ok(new PostOutcome(topic, message, !messageFlags.IsApproved, isPossibleSpamMessage));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PostOutcome>> EditAsync(
        IForumActor actor,
        EditMessageCommand command,
        PostingOptions options = null)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        options ??= PostingOptions.Default;

        var message = await this.GetRepository<Message>().GetByIdAsync(command.MessageId);
        var topic = message is null ? null : await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);
        var forum = topic is null ? null : await this.GetRepository<Forum>().GetByIdAsync(topic.ForumID);

        if (forum is null)
        {
            return ServiceResult<PostOutcome>.From(ServiceResult.AccessDenied());
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);
        var isAdminOrModerator = actor.IsAdmin || rights.Moderate;

        if (!options.SkipAccessCheck && !this.CanEdit(actor, message, topic, forum, rights))
        {
            return ServiceResult<PostOutcome>.From(ServiceResult.AccessDenied());
        }

        var (result, guestName) = this.ValidateBodyAndGuestName(actor, command.Body, command.GuestName, MessagePage);

        if (result.Succeeded)
        {
            result = this.ValidateEditSubject(actor, command, message, topic, rights);
        }

        // a new member can not add links by editing (the post is no new post)
        if (result.Succeeded && this.NewMemberFailure(actor, command.Body, false) is { } newMemberEdit)
        {
            result = newMemberEdit;
        }

        if (!result.Succeeded)
        {
            return ServiceResult<PostOutcome>.From(result);
        }

        var verdict = SpamVerdict.None;

        if (!options.SkipSpamCheck && !isAdminOrModerator)
        {
            verdict = await this.CheckForSpamAsync(
                          actor,
                          actor.IsGuest ? guestName : actor.User.DisplayOrUserName(),
                          CleanForSpamCheck(command.Body),
                          spamResult => $"Spam Check detected possible SPAM ({spamResult}) Original message: [{command.Body}]{NewLine}{new string(' ', 27)}posted by User: {(actor.IsGuest ? "Guest" : actor.User.DisplayOrUserName())}");

            var rejected = RejectionResult(verdict, MessagePage);

            if (rejected is not null)
            {
                return rejected;
            }
        }

        var isPossibleSpamMessage = verdict == SpamVerdict.Flagged;

        var subjectSave = string.Empty;
        var descriptionSave = string.Empty;

        // the topic keeps its styles when the user can not change them (the field is not shown)
        var stylesSave = topic.Styles;

        var canChangeTopic = CanChangeTopic(actor, message, topic, rights);

        if (canChangeTopic)
        {
            // the same as for a new topic: no html
            subjectSave = HtmlTagHelper.StripHtml(command.Subject);
            descriptionSave = HtmlTagHelper.StripHtml(command.Description);
        }

        if (this.BoardSettings.UseStyledTopicTitles && isAdminOrModerator)
        {
            stylesSave = HtmlTagHelper.StripHtml(command.Styles);
        }

        // only admins and moderators see (and change) the persistent option, the message keeps it otherwise
        var currentFlags = message.MessageFlags;

        var messageFlags = new MessageFlags(message.Flags)
                               {
                                   IsHtml = false,
                                   IsBBCode = true,
                                   IsPersistent = isAdminOrModerator ? command.Persistent : currentFlags.IsPersistent
                               };

        message.Flags = messageFlags.BitValue;

        // a member who edits a wiki post is no moderator (the post shows who edited it)
        var isModeratorChanged = actor.UserId != message.UserID && (rights.Moderate || actor.IsAdmin);

        var messageUser = await this.GetRepository<User>().GetByIdAsync(message.UserID);

        await this.GetRepository<Message>().UpdateAsync(
            // without priority access (the field is not shown) the topic keeps its priority
            rights.Priority ? (short)Math.Clamp(command.Priority, 0, 2) : topic.Priority,
            HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(command.Body)),
            descriptionSave,
            string.Empty,
            stylesSave,
            subjectSave,
            command.EditReason.EncodeToLength(this.HtmlEncode, 100),
            isModeratorChanged,
            isAdminOrModerator,
            topic,
            message,
            forum,
            messageUser,
            actor.UserId,
            isPossibleSpamMessage);

        // the first post: the topic is persistent too (the prune checks the topic, not its posts)
        if (message.Position == 0 && isAdminOrModerator)
        {
            var topicFlags = topic.TopicFlags;

            topicFlags.IsPersistent = command.Persistent;

            var flags = topicFlags.BitValue;

            await this.GetRepository<Topic>().UpdateOnlyAsync(() => new Topic { Flags = flags }, t => t.ID == topic.ID);

            topic.Flags = flags;
        }

        if (isModeratorChanged)
        {
            await this.Get<IModerationLog>().AddAsync(
                actor,
                ModerationActionType.EditPost,
                message.UserID,
                topic,
                message.ID,
                command.EditReason);
        }

        // the version of the product the topic applies to, with the first post by the starter or a moderator (a version
        // the forum no longer has is kept; upstream YAF.NET bd7208e134)
        if (message.Position == 0 && canChangeTopic && ProductVersions.Parse(forum.Versions).Count > 0)
        {
            var version = ProductVersions.Find(command.Version, forum.Versions)
                          ?? (topic.Version.IsSet() && string.Equals(command.Version, topic.Version, StringComparison.OrdinalIgnoreCase)
                                  ? topic.Version
                                  : null);

            await this.GetRepository<Topic>().UpdateOnlyAsync(() => new Topic { Version = version }, t => t.ID == topic.ID);

            topic.Version = version;
        }

        // Update Topic Tags, only when the tags are shown in the form (topic starter or moderator),
        // otherwise editing a reply would remove the tags of the topic
        if (canChangeTopic)
        {
            await this.GetRepository<TopicTag>().DeleteAsync(x => x.TopicID == topic.ID);

            await this.GetRepository<TopicTag>().AddTagsToTopicAsync(command.Tags, topic.ID);

            // the search finds the topic with the changed tags
            await this.GetRepository<Message>().UpdateSearchIndexOfTopicAsync(topic.ID);
        }

        await this.UpdateWatchTopicAsync(actor.UserId, topic.ID, command.Watch);

        // Check if message is approved (an edit found as spam is not approved any more)
        var isApproved = !isPossibleSpamMessage && message.MessageFlags.IsApproved;

        if (!isApproved && this.BoardSettings.EmailModeratorsOnModeratedPost)
        {
            // not approved, notify moderators
            await this.Get<ISendNotification>().ToModeratorsThatMessageNeedsApprovalAsync(
                forum.ID,
                message.ID,
                isPossibleSpamMessage);
        }

        return ServiceResult.Ok(new PostOutcome(topic, message, !isApproved, isPossibleSpamMessage));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> ToggleWikiAsync(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);
        var topic = message is null ? null : await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);

        if (topic is null || actor.IsGuest || message.MessageFlags.IsDeleted)
        {
            return ServiceResult<bool>.From(ServiceResult.AccessDenied());
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, topic.ForumID);

        if (!rights.Moderate && !(message.UserID == actor.UserId && rights.Edit))
        {
            return ServiceResult<bool>.From(ServiceResult.AccessDenied());
        }

        var flags = message.MessageFlags;

        flags.IsWiki = !flags.IsWiki;

        await this.GetRepository<Message>().UpdateFlagsAsync(message.ID, flags.BitValue);

        return ServiceResult.Ok(flags.IsWiki);
    }

    /// <inheritdoc />
    public async Task<bool> CanEditAsync(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);
        var topic = message is null ? null : await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);
        var forum = topic is null ? null : await this.GetRepository<Forum>().GetByIdAsync(topic.ForumID);

        if (forum is null)
        {
            return false;
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forum.ID);

        return this.CanEdit(actor, message, topic, forum, rights);
    }

    /// <summary>
    /// The address a post is saved with: the address of the request, empty for actors outside a request
    /// (the column is required).
    /// </summary>
    /// <param name="actor">The author.</param>
    /// <returns>The address.</returns>
    private static string IpAddressOf(IForumActor actor)
    {
        return actor.IpAddress ?? string.Empty;
    }

    /// <summary>
    /// The text the spam check gets.
    /// </summary>
    /// <param name="body">The message.</param>
    /// <returns>The text.</returns>
    private static string CleanForSpamCheck(string body)
    {
        return BBCodeHelper.StripBBCode(HtmlTagHelper.StripHtml(HtmlTagHelper.CleanHtmlString(body)))
            .RemoveMultipleWhitespace();
    }

    /// <summary>
    /// The result of a rejected post, or <c>null</c> when the post goes on.
    /// </summary>
    /// <param name="verdict">The verdict.</param>
    /// <param name="localizationPage">The localization page.</param>
    /// <returns>The result.</returns>
    private static ServiceResult<PostOutcome> RejectionResult(SpamVerdict verdict, string localizationPage)
    {
        return verdict switch
            {
                SpamVerdict.Rejected => ServiceResult<PostOutcome>.From(
                    ServiceResult.Fail(new ServiceError(localizationPage, "SPAM_MESSAGE", []), MessageTypes.danger)),
                SpamVerdict.UserDeleted => ServiceResult<PostOutcome>.From(
                    ServiceResult.Fail(
                        new ServiceError(localizationPage, PostingErrors.SpamUserDeleted, []),
                        MessageTypes.danger,
                        ServiceFailure.AccessDenied)),
                _ => null
            };
    }

    /// <summary>
    /// Decides if a new message is approved: not when the spam check flagged it or the forum (or the user) is
    /// moderated, always for admins and moderators of the forum.
    /// </summary>
    /// <param name="actor">The author.</param>
    /// <param name="forum">The forum.</param>
    /// <param name="isAdminOrModerator">The author is an admin or moderator of the forum.</param>
    /// <param name="isNewTopic">The message starts a new topic.</param>
    /// <param name="spamApproved">The spam check did not flag the message.</param>
    /// <param name="forceApproved">The override of a trusted caller.</param>
    /// <returns>Returns if the message is approved.</returns>
    private static bool DetermineApproval(
        IForumActor actor,
        Forum forum,
        bool isAdminOrModerator,
        bool isNewTopic,
        bool spamApproved,
        bool? forceApproved)
    {
        var approved = spamApproved;

        // If Forum is Moderated
        if (IsModerated(actor, forum, isNewTopic))
        {
            approved = false;
        }

        // Bypass Approval if Admin or Moderator
        if (isAdminOrModerator)
        {
            approved = true;
        }

        return forceApproved ?? approved;
    }

    /// <summary>
    /// Checks if the posts of the user in the forum need the approval of a moderator.
    /// </summary>
    /// <param name="actor">The author.</param>
    /// <param name="forum">The forum.</param>
    /// <param name="isNewTopic">The message starts a new topic.</param>
    /// <returns>Returns if the post needs the approval.</returns>
    private static bool IsModerated(IForumActor actor, Forum forum, bool isNewTopic)
    {
        // User Moderate override
        if (actor.User.UserFlags.Moderated)
        {
            return true;
        }

        if (!forum.ForumFlags.IsModerated)
        {
            return false;
        }

        if (forum.IsModeratedNewTopicOnly && !isNewTopic)
        {
            return false;
        }

        if (!forum.ModeratedPostCount.HasValue || actor.IsGuest)
        {
            return true;
        }

        return actor.User.NumPosts < forum.ModeratedPostCount.Value;
    }

    /// <summary>
    /// Validates the message and the guest name.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="body">The message.</param>
    /// <param name="guestName">The guest name.</param>
    /// <param name="localizationPage">The localization page.</param>
    /// <returns>The result and the guest name the form shows again.</returns>
    private (ServiceResult Result, string GuestName) ValidateBodyAndGuestName(
        IForumActor actor,
        string body,
        string guestName,
        string localizationPage)
    {
        // To avoid posting whitespace(s) or empty messages
        var postedMessage = HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(body ?? string.Empty));

        if (postedMessage.IsNotSet())
        {
            return (ServiceResult.Fail(localizationPage, "ISEMPTY"), guestName);
        }

        // No need to check whitespace if they are actually posting something
        if (this.BoardSettings.MaxPostSize > 0 && body.Length >= this.BoardSettings.MaxPostSize)
        {
            return (ServiceResult.Fail(localizationPage, "ISEXCEEDED"), guestName);
        }

        if (!actor.IsGuest)
        {
            return (ServiceResult.Ok(), guestName);
        }

        // a guest without a name posts with the name of the guest user (an empty field is not sent)
        if (guestName.IsNotSet())
        {
            guestName = actor.User.DisplayOrUserName();
        }

        // Check if the Entered Guest Username is not too long
        if (guestName.Length > MaxGuestNameLength)
        {
            return (ServiceResult.Fail(localizationPage, "GUEST_NAME_TOOLONG"), guestName[..MaxGuestNameLength]);
        }

        // a guest can't use the name of a member (the post looked like a post of the member)
        if (UserHelper.IsMemberName(guestName, actor.BoardId))
        {
            return (ServiceResult.Fail(MessagePage, "GUEST_NAME_EXISTS"), guestName);
        }

        return (ServiceResult.Ok(), guestName);
    }

    /// <summary>
    /// Checks if the subject, description and tags of the topic are edited with the post: the topic starter in the
    /// own first post, or a moderator (not a member who edits a wiki post).
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="message">The post.</param>
    /// <param name="topic">The topic.</param>
    /// <param name="rights">The rights of the user in the forum.</param>
    /// <returns><c>true</c> if the topic is edited too.</returns>
    private static bool CanChangeTopic(IForumActor actor, Message message, Topic topic, ForumRights rights)
    {
        return topic.UserID == message.UserID && message.UserID == actor.UserId || rights.Moderate;
    }

    /// <summary>
    /// Validates the subject of an edit (only when the editor started the topic or moderates the forum).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="command">The command.</param>
    /// <param name="message">The message.</param>
    /// <param name="topic">The topic.</param>
    /// <param name="rights">The rights of the actor.</param>
    /// <returns>The result.</returns>
    private ServiceResult ValidateEditSubject(
        IForumActor actor,
        EditMessageCommand command,
        Message message,
        Topic topic,
        ForumRights rights)
    {
        if (!CanChangeTopic(actor, message, topic, rights))
        {
            return ServiceResult.Ok();
        }

        if (command.Subject.IsNotSet())
        {
            return ServiceResult.Fail(MessagePage, "NEED_SUBJECT");
        }

        // a changed subject must not be the subject of another topic (the same check as for a new topic)
        var subject = HtmlTagHelper.StripHtml(command.Subject).Trim();

        if (!actor.HasViewPermission((ViewPermissions)this.BoardSettings.AllowCreateTopicsSameName)
            && !subject.Equals(topic.TopicName.Trim(), StringComparison.OrdinalIgnoreCase)
            && this.GetRepository<Topic>().CheckForDuplicate(subject, topic.ID))
        {
            return ServiceResult.Fail(MessagePage, "SUBJECT_EXISTS");
        }

        return ServiceResult.Ok();
    }

    /// <summary>
    /// The failure of a post of a new member: links, or too many posts in the last 24 hours (upstream YAF.NET
    /// 63f1b9ead1).
    /// </summary>
    /// <param name="actor">The author.</param>
    /// <param name="body">The text.</param>
    /// <param name="newPost">A new post (not an edit).</param>
    /// <returns>The failure, or <c>null</c>.</returns>
    private ServiceResult NewMemberFailure(IForumActor actor, string body, bool newPost)
    {
        var userId = actor.UserId;

        return NewMemberHelper.CheckPostOf(
            actor,
            this.BoardSettings,
            body,
            newPost,
            () =>
                {
                    var since = DateTime.UtcNow.AddDays(-1);

                    return (int)this.GetRepository<Message>().Count(m => m.UserID == userId && m.Posted > since);
                });
    }

    /// <summary>
    /// Verifies the user isn't posting too quickly.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="rights">The rights of the actor in the forum.</param>
    /// <param name="localizationPage">The localization page.</param>
    /// <returns>The result.</returns>
    private ServiceResult CheckFloodDelay(IForumActor actor, ForumRights rights, string localizationPage)
    {
        // see if there is a post delay
        if (actor.IsAdmin || rights.Moderate || this.BoardSettings.PostFloodDelay <= 0)
        {
            return ServiceResult.Ok();
        }

        // all guests are the same user: the delay of a guest is the one of the address
        var lastPosted = this.GetRepository<Message>().GetUserLastPosted(
            actor.UserId,
            actor.IsGuest ? actor.IpAddress : null);

        // see if they've past that delay point
        if (!lastPosted.HasValue || lastPosted <= DateTime.UtcNow.AddSeconds(-this.BoardSettings.PostFloodDelay))
        {
            return ServiceResult.Ok();
        }

        return ServiceResult.Fail(
            localizationPage,
            "WAIT",
            (int)Math.Ceiling(
                (lastPosted.Value - DateTime.UtcNow.AddSeconds(-this.BoardSettings.PostFloodDelay)).TotalSeconds));
    }

    /// <summary>
    /// Checks the post for spam and handles it the way the board is set up (<c>SpamPostHandling</c>).
    /// </summary>
    /// <param name="actor">The author.</param>
    /// <param name="userName">The name the spam check gets.</param>
    /// <param name="text">The text the spam check gets.</param>
    /// <param name="description">The log description for the spam check result.</param>
    /// <param name="flaggedSuffix">The suffix of the log entry of a flagged post.</param>
    /// <returns>The verdict.</returns>
    private async Task<SpamVerdict> CheckForSpamAsync(
        IForumActor actor,
        string userName,
        string text,
        Func<string, string> description,
        string flaggedSuffix = ", it was flagged as unapproved post.")
    {
        if (!this.Get<ISpamCheck>().CheckPostForSpam(
                userName,
                IpAddressOf(actor),
                text,
                actor.IsGuest ? null : actor.User.Email,
                out var spamResult))
        {
            return SpamVerdict.None;
        }

        var logDescription = description(spamResult);
        var logger = this.Get<ILogger<PostingService>>();

        switch (this.BoardSettings.SpamPostHandling)
        {
            case SpamPostHandling.FlagMessageUnapproved:
                logger.SpamMessageDetected(actor.UserId, $"{logDescription}{flaggedSuffix}");
                return SpamVerdict.Flagged;
            case SpamPostHandling.RejectMessage:
                logger.SpamMessageDetected(actor.UserId, $"{logDescription}, post was rejected");
                return SpamVerdict.Rejected;
            case SpamPostHandling.DeleteBanUser:
                logger.SpamMessageDetected(actor.UserId, $"{logDescription}, user was deleted and banned");

                await this.Get<IAspNetUsersHelper>().DeleteAndBanUserAsync(
                    actor.User,
                    await this.Get<IAspNetUsersHelper>().GetMembershipUserByIdAsync(actor.UserId),
                    actor.User.IP);

                return SpamVerdict.UserDeleted;
            case SpamPostHandling.DoNothing:
                logger.SpamMessageDetected(actor.UserId, logDescription);
                return SpamVerdict.None;
            default:
                return SpamVerdict.None;
        }
    }

    /// <summary>
    /// Checks if the actor can edit a message.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="message">The message.</param>
    /// <param name="topic">The topic.</param>
    /// <param name="forum">The forum.</param>
    /// <param name="rights">The rights of the actor in the forum.</param>
    /// <returns>Returns if the actor can edit the message.</returns>
    private bool CanEdit(IForumActor actor, Message message, Topic topic, Forum forum, ForumRights rights)
    {
        // locked by a moderator
        var postLocked = message.MessageFlags.IsLocked;

        // the lock period starts when the post was written, editing does not extend it
        if (!postLocked && !actor.IsAdmin && this.BoardSettings.LockPosts > 0
            && message.Posted.AddDays(this.BoardSettings.LockPosts) < DateTime.UtcNow)
        {
            postLocked = true;
        }

        // moderators can edit in locked topics, everybody needs edit access (all guests are the same user:
        // a guest can only edit the guest posts of the own address, like the edit button of the post)
        return (!postLocked && !forum.ForumFlags.IsLocked && !topic.TopicFlags.IsLocked
                && message.UserID == actor.UserId
                && (!actor.IsGuest || message.IP == actor.IpAddress)
                || rights.Moderate) && rights.Edit
               || CanEditAsWiki(actor, message, topic, rights, forum);
    }

    /// <summary>
    /// Checks if a member edits a wiki post: reply and edit access, the post, topic and forum are not locked (no
    /// lock period), the post is not deleted (upstream YAF.NET 05f317a1e7).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="message">The post.</param>
    /// <param name="topic">The topic.</param>
    /// <param name="rights">The rights of the member in the forum.</param>
    /// <param name="forum">The forum.</param>
    /// <returns><c>true</c> if the member edits the wiki post.</returns>
    private static bool CanEditAsWiki(IForumActor actor, Message message, Topic topic, ForumRights rights, Forum forum)
    {
        var flags = message.MessageFlags;

        return flags.IsWiki && !flags.IsLocked && !flags.IsDeleted && !topic.TopicFlags.IsLocked
               && !forum.ForumFlags.IsLocked && !actor.IsGuest && rights.Reply && rights.Edit;
    }

    /// <summary>
    /// Watches or stops watching the topic.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="watch">Watch the topic.</param>
    private async Task UpdateWatchTopicAsync(int userId, int topicId, bool watch)
    {
        var topicWatchedId = await this.GetRepository<WatchTopic>().CheckAsync(userId, topicId);

        if (topicWatchedId.HasValue && !watch)
        {
            // unsubscribe...
            await this.GetRepository<WatchTopic>().DeleteByIdAsync(topicWatchedId.Value);
        }
        else if (!topicWatchedId.HasValue && watch)
        {
            // subscribe to this topic...
            await this.GetRepository<WatchTopic>().AddAsync(userId, topicId);
        }
    }

    /// <summary>
    /// Encodes the edit reason (like the html encoding of the pages).
    /// </summary>
    /// <param name="data">The text.</param>
    /// <returns>The encoded text.</returns>
    private string HtmlEncode(string data)
    {
        return data is null ? null : this.unicodeEncoder.XSSEncode(data);
    }
}
