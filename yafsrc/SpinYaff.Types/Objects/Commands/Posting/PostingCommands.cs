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

namespace SpinYaff.Types.Objects.Commands.Posting;

using SpinYaff.Types.Models;

/// <summary>
/// Create a new topic.
/// </summary>
/// <param name="ForumId">The forum.</param>
/// <param name="Subject">The subject (html is removed).</param>
/// <param name="Description">The description (html is removed).</param>
/// <param name="Styles">The styles of the topic title (only used for moderators and admins when styled titles are enabled).</param>
/// <param name="Body">The message (BBCode).</param>
/// <param name="Priority">The priority (0 normal, 1 sticky, 2 announcement; only with priority access).</param>
/// <param name="Persistent">The message is persistent.</param>
/// <param name="Watch">Watch the topic.</param>
/// <param name="GuestName">The name a guest posts with.</param>
/// <param name="Tags">The comma separated tags, or <c>null</c>.</param>
public record NewTopicCommand(
    int ForumId,
    string Subject,
    string Description,
    string Styles,
    string Body,
    int Priority,
    bool Persistent,
    bool Watch,
    string GuestName,
    string Tags = null,
    string Version = null);

/// <summary>
/// Reply to a topic.
/// </summary>
/// <param name="TopicId">The topic.</param>
/// <param name="ReplyToMessageId">The message this is a reply to, or <c>null</c>.</param>
/// <param name="Body">The message (BBCode).</param>
/// <param name="Persistent">The message is persistent.</param>
/// <param name="Watch">Watch the topic (an existing watch is removed when <c>false</c>).</param>
/// <param name="GuestName">The name a guest posts with.</param>
public record ReplyCommand(
    int TopicId,
    int? ReplyToMessageId,
    string Body,
    bool Persistent,
    bool Watch,
    string GuestName);

/// <summary>
/// The quick reply of the topic page (dialog): fewer options than <see cref="ReplyCommand"/>.
/// </summary>
/// <param name="TopicId">The topic.</param>
/// <param name="Body">The message (BBCode).</param>
/// <param name="Watch">Watch the topic (members only, an existing watch is removed when <c>false</c>).</param>
public record QuickReplyCommand(int TopicId, string Body, bool Watch);

/// <summary>
/// Edit a message (and the topic, when the editor started the topic or moderates the forum).
/// </summary>
/// <param name="MessageId">The message.</param>
/// <param name="Subject">The subject of the topic.</param>
/// <param name="Description">The description of the topic.</param>
/// <param name="Styles">The styles of the topic title.</param>
/// <param name="Body">The message (BBCode).</param>
/// <param name="Priority">The priority of the topic.</param>
/// <param name="EditReason">The reason of the edit.</param>
/// <param name="Persistent">The message is persistent (only moderators and admins can change it).</param>
/// <param name="Watch">Watch the topic (an existing watch is removed when <c>false</c>).</param>
/// <param name="GuestName">The name a guest edits with.</param>
/// <param name="Tags">The comma separated tags of the topic.</param>
public record EditMessageCommand(
    int MessageId,
    string Subject,
    string Description,
    string Styles,
    string Body,
    int Priority,
    string EditReason,
    bool Persistent,
    bool Watch,
    string GuestName,
    string Tags,
    string Version = null);

/// <summary>
/// The result of posting.
/// </summary>
/// <param name="Topic">The topic.</param>
/// <param name="Message">The new or edited message.</param>
/// <param name="NeedsApproval">The message waits for the approval of a moderator.</param>
/// <param name="FlaggedAsSpam">The spam check flagged the message.</param>
public record PostOutcome(Topic Topic, Message Message, bool NeedsApproval, bool FlaggedAsSpam);

/// <summary>
/// The result of validating a post, with the guest name the way the form shows it again
/// (the guest user name when it was empty, cut to 100 characters when it was too long).
/// </summary>
/// <param name="Result">The result.</param>
/// <param name="GuestName">The guest name.</param>
public record PostValidation(ServiceResult Result, string GuestName);

/// <summary>
/// Options of trusted callers (for example a workflow that posts on behalf of a user). Never set them from user input.
/// </summary>
public class PostingOptions
{
    /// <summary>
    /// Gets the default options.
    /// </summary>
    public static PostingOptions Default { get; } = new();

    /// <summary>
    /// Gets a value indicating whether the forum access (post / reply / edit rights, locks) is not checked.
    /// </summary>
    public bool SkipAccessCheck { get; init; }

    /// <summary>
    /// Gets a value indicating whether the spam check is skipped.
    /// </summary>
    public bool SkipSpamCheck { get; init; }

    /// <summary>
    /// Gets a value indicating whether the flood delay is not checked.
    /// </summary>
    public bool SkipFloodCheck { get; init; }

    /// <summary>
    /// Gets a value that overrides the approval of a new topic or reply (for example content that a moderator already approved), or <c>null</c>. Edits ignore it.
    /// </summary>
    public bool? ForceApproved { get; init; }

    /// <summary>
    /// Gets a value indicating whether the users watching the topic / forum get a mail.
    /// </summary>
    public bool SendWatchNotifications { get; init; } = true;

    /// <summary>
    /// Gets the entity of an extension that the new topic is linked to (<see cref="Models.ExternalLink"/>), or <c>null</c>. Replies and edits ignore it.
    /// </summary>
    public ExternalLinkRef ExternalLink { get; init; }
}

/// <summary>
/// The tags of posting errors that are not shown as text.
/// </summary>
public static class PostingErrors
{
    /// <summary>
    /// The spam check deleted and banned the user (the page shows nothing).
    /// </summary>
    public const string SpamUserDeleted = "SPAM_USER_DELETED";
}

/// <summary>
/// The event of a topic (the fields of the new topic and edit page; upstream YAF.NET 84ebda62ac).
/// </summary>
/// <param name="AddEvent">The topic has an event (otherwise an event is removed).</param>
/// <param name="Start">The start in the time of the member (all day: the first day).</param>
/// <param name="End">The end in the time of the member (all day: the last day), or <c>null</c>.</param>
/// <param name="AllDay">The event lasts whole days.</param>
/// <param name="Location">The location (an address or a link).</param>
public record TopicEventCommand(bool AddEvent, System.DateTime? Start, System.DateTime? End, bool AllDay, string Location);
