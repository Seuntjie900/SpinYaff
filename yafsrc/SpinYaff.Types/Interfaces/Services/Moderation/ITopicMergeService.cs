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
/// Merging and splitting topics (moderators of both forums): a topic is merged into another topic, posts of a
/// topic are split into a new or another topic.
/// </summary>
public interface ITopicMergeService
{
    /// <summary>
    /// Gets the posts of a topic (in their order) with their authors, for the selection of the posts to split.
    /// </summary>
    /// <param name="actor">The moderator.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The posts, empty if the actor does not moderate the forum of the topic.</returns>
    Task<List<(Message Message, User Author)>> GetTopicPostsAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Merges a topic into another topic: its posts are sorted in by their dates, the watchers, tags, poll and
    /// answer go with them (the other topic keeps its own poll and answer); the merged topic stays as a link to the
    /// other topic for <paramref name="linkDays"/> days or is deleted.
    /// </summary>
    /// <param name="actor">The moderator (of both forums).</param>
    /// <param name="sourceTopicId">The topic that is merged.</param>
    /// <param name="targetTopicId">The topic it is merged into.</param>
    /// <param name="leavePointer">Leave a link in the old place (only when the board shows moved topics).</param>
    /// <param name="linkDays">The days the link is shown.</param>
    /// <returns>The other topic; not found if it can't take the posts (deleted, a link, the same topic).</returns>
    Task<ServiceResult<Topic>> MergeAsync(IForumActor actor, int sourceTopicId, int targetTopicId, bool leavePointer, int linkDays);

    /// <summary>
    /// Moves posts of a topic (not its first post) into another topic.
    /// </summary>
    /// <param name="actor">The moderator (of both forums).</param>
    /// <param name="topicId">The topic of the posts.</param>
    /// <param name="messageIds">The posts.</param>
    /// <param name="targetTopicId">The other topic.</param>
    /// <returns>The other topic and the number of moved posts.</returns>
    Task<ServiceResult<(Topic Topic, int Moved)>> SplitAsync(IForumActor actor, int topicId, IList<int> messageIds, int targetTopicId);

    /// <summary>
    /// Moves posts of a topic (not its first post) into a new topic in a forum; the first of them starts it.
    /// </summary>
    /// <param name="actor">The moderator (of both forums).</param>
    /// <param name="topicId">The topic of the posts.</param>
    /// <param name="messageIds">The posts.</param>
    /// <param name="forumId">The forum of the new topic.</param>
    /// <param name="subject">The subject of the new topic (cut to 100 characters, bad words replaced).</param>
    /// <returns>The new topic and the number of moved posts.</returns>
    Task<ServiceResult<(Topic Topic, int Moved)>> SplitToNewTopicAsync(IForumActor actor, int topicId, IList<int> messageIds, int forumId, string subject);
}
