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

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The drafts of new topics and replies: saved while a member writes, restored when the page is opened again,
/// deleted when the post is posted, listed on the page My Drafts. Guests have no drafts.
/// </summary>
public interface IDraftService
{
    /// <summary>
    /// Gets the draft of a new topic in a forum.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>The newest draft, or null.</returns>
    Draft GetTopicDraft(IForumActor actor, int forumId);

    /// <summary>
    /// Gets the draft of a reply in a topic (the reply page, the quick reply).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The newest draft, or null.</returns>
    Draft GetReplyDraft(IForumActor actor, int topicId);

    /// <summary>
    /// Saves the draft of a new topic (<paramref name="topicId"/> null) or of a reply: the existing draft is
    /// updated. The subject is cut to 100 characters, the description to 255, the text to the maximum post size.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="forumId">The forum of a new topic.</param>
    /// <param name="topicId">The topic of a reply.</param>
    /// <param name="data">The text of the editor.</param>
    /// <returns>The saved draft, or null for a guest.</returns>
    Task<Draft> SaveAsync(IForumActor actor, int? forumId, int? topicId, DraftData data);

    /// <summary>
    /// Deletes the draft of a new topic in a forum (the topic was posted or the draft discarded).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>A task.</returns>
    Task DeleteTopicDraftAsync(IForumActor actor, int forumId);

    /// <summary>
    /// Deletes the draft of a reply in a topic (the reply was posted or the draft discarded).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>A task.</returns>
    Task DeleteReplyDraftAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Gets the drafts of the member, the newest first, with the forum of a new topic or the topic of a reply;
    /// drafts whose forum or topic no longer exists (or the topic is deleted) are left out.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <returns>The drafts.</returns>
    Task<List<(Draft Draft, Forum Forum, Topic Topic)>> GetOwnDraftsAsync(IForumActor actor);

    /// <summary>
    /// Deletes a draft of the member (not the draft of another member).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="draftId">The draft.</param>
    /// <returns>True if a draft was deleted.</returns>
    Task<bool> DeleteOwnAsync(IForumActor actor, int draftId);
}
