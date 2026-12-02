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

namespace YAF.Types.Interfaces.Services;

using System.Threading.Tasks;

using YAF.Types.Objects;
using YAF.Types.Objects.Commands.Posting;

/// <summary>
/// Creating topics, replying and editing messages: validation, access, flood delay, spam check,
/// approval, watch, tags, notifications and the activity stream.
/// </summary>
/// <remarks>
/// The errors use the localization page of the forum page the flow belongs to:
/// <c>POSTTOPIC</c> for new topics, <c>POSTMESSAGE</c> for replies and edits.
/// A failure with the tag <see cref="PostingErrors.SpamUserDeleted"/> means the spam check deleted
/// and banned the user; nothing is shown.
/// </remarks>
public interface IPostingService
{
    /// <summary>
    /// Validates a new topic: the message (empty, too long), the guest name, the subject (empty, duplicate).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="command">The command.</param>
    /// <returns>The result and the guest name the form shows again.</returns>
    PostValidation ValidateNewTopic(IForumActor actor, NewTopicCommand command);

    /// <summary>
    /// Validates a reply: the message (empty, too long) and the guest name.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="command">The command.</param>
    /// <returns>The result and the guest name the form shows again.</returns>
    PostValidation ValidateReply(IForumActor actor, ReplyCommand command);

    /// <summary>
    /// Validates an edit: the message, the guest name and (when the actor may change the topic) the subject.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="command">The command.</param>
    /// <returns>The result and the guest name the form shows again.</returns>
    Task<PostValidation> ValidateEditAsync(IForumActor actor, EditMessageCommand command);

    /// <summary>
    /// Checks the flood delay (admins and moderators of the forum have none).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="forumId">The forum.</param>
    /// <param name="localizationPage">The localization page of the "wait" text.</param>
    /// <returns>The result (the <c>WAIT</c> text with the seconds to wait).</returns>
    Task<ServiceResult> CheckFloodDelayAsync(IForumActor actor, int forumId, string localizationPage = "POSTMESSAGE");

    /// <summary>
    /// Creates a topic.
    /// </summary>
    /// <param name="actor">The author.</param>
    /// <param name="command">The command.</param>
    /// <param name="options">The options of trusted callers.</param>
    /// <returns>The new topic and message.</returns>
    Task<ServiceResult<PostOutcome>> CreateTopicAsync(IForumActor actor, NewTopicCommand command, PostingOptions options = null);

    /// <summary>
    /// Replies to a topic.
    /// </summary>
    /// <param name="actor">The author.</param>
    /// <param name="command">The command.</param>
    /// <param name="options">The options of trusted callers.</param>
    /// <returns>The new message.</returns>
    Task<ServiceResult<PostOutcome>> ReplyAsync(IForumActor actor, ReplyCommand command, PostingOptions options = null);

    /// <summary>
    /// The quick reply of the topic page.
    /// </summary>
    /// <param name="actor">The author.</param>
    /// <param name="command">The command.</param>
    /// <returns>The new message.</returns>
    Task<ServiceResult<PostOutcome>> QuickReplyAsync(IForumActor actor, QuickReplyCommand command);

    /// <summary>
    /// Edits a message.
    /// </summary>
    /// <param name="actor">The editor.</param>
    /// <param name="command">The command.</param>
    /// <param name="options">The options of trusted callers.</param>
    /// <returns>The edited message.</returns>
    Task<ServiceResult<PostOutcome>> EditAsync(IForumActor actor, EditMessageCommand command, PostingOptions options = null);

    /// <summary>
    /// Checks if the actor can edit a message: edit access, and unless a moderator: the own message
    /// (a guest only from the same address), not locked (also by the lock period), forum and topic not locked.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message.</param>
    /// <returns>Returns if the actor can edit the message.</returns>
    Task<bool> CanEditAsync(IForumActor actor, int messageId);
}
