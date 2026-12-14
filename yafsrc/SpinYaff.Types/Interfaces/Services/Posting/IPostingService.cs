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

using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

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
    /// (a guest only from the same address), not locked (also by the lock period), forum and topic not locked;
    /// a wiki post also every member with the reply and edit access (not locked, without the lock period).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message.</param>
    /// <returns>Returns if the actor can edit the message.</returns>
    Task<bool> CanEditAsync(IForumActor actor, int messageId);

    /// <summary>
    /// Makes a post a wiki post (every member with the reply and edit access of the forum can edit it), or a
    /// normal post again: the author (with the edit access) or a moderator, not for a deleted post or a guest.
    /// </summary>
    /// <param name="actor">The author or moderator.</param>
    /// <param name="messageId">The post.</param>
    /// <returns><c>true</c> when the post is a wiki post now.</returns>
    Task<ServiceResult<bool>> ToggleWikiAsync(IForumActor actor, int messageId);

    /// <summary>
    /// Checks if the actor can delete a message: delete access, and unless a moderator: the own message
    /// (a guest only from the same address), not locked (also by the lock period), forum and topic not locked.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message.</param>
    /// <returns>Returns if the actor can delete the message.</returns>
    Task<bool> CanDeleteAsync(IForumActor actor, int messageId);

    /// <summary>
    /// Checks if the actor can restore a deleted message: the delete rule, and a message deleted by a
    /// moderator only moderators.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message.</param>
    /// <returns>Returns if the actor can restore the message.</returns>
    Task<bool> CanRestoreAsync(IForumActor actor, int messageId);

    /// <summary>
    /// Deletes a message. Only moderators delete the linked replies, only admins erase the message.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message.</param>
    /// <param name="reason">The reason (html encoded, at most 100 characters).</param>
    /// <param name="deleteLinkedReplies">Also delete the replies to the message (moderators).</param>
    /// <param name="eraseMessage">Erase the message from the database (admins).</param>
    /// <returns>The topic of the message, <c>null</c> when it was deleted with its only post.</returns>
    Task<ServiceResult<Topic>> DeleteMessageAsync(
        IForumActor actor,
        int messageId,
        string reason,
        bool deleteLinkedReplies,
        bool eraseMessage);

    /// <summary>
    /// Restores a deleted message (moderators also restore the replies).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> RestoreMessageAsync(IForumActor actor, int messageId);

    /// <summary>
    /// Restores an old version of a message (admins and moderators of the forum).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="messageId">The message.</param>
    /// <param name="edited">The time of the version, <c>yyyy-MM-dd HH:mm:ss.fff</c> (invariant).</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> RestoreHistoryAsync(IForumActor actor, int messageId, string edited);

    /// <summary>
    /// Moves a message (and the messages after it) to another topic in a forum the actor moderates.
    /// </summary>
    /// <param name="actor">The moderator of the forum of the message.</param>
    /// <param name="messageId">The message.</param>
    /// <param name="targetTopicId">The topic.</param>
    /// <returns>The target topic.</returns>
    Task<ServiceResult<Topic>> MoveMessageAsync(IForumActor actor, int messageId, int targetTopicId);

    /// <summary>
    /// Moves a message (and the messages after it) to a new topic in a forum the actor moderates.
    /// </summary>
    /// <param name="actor">The moderator of the forum of the message.</param>
    /// <param name="messageId">The message.</param>
    /// <param name="forumId">The forum of the new topic.</param>
    /// <param name="subject">The subject of the new topic.</param>
    /// <returns>The id of the new topic.</returns>
    Task<ServiceResult<int>> SplitToNewTopicAsync(IForumActor actor, int messageId, int forumId, string subject);
}
