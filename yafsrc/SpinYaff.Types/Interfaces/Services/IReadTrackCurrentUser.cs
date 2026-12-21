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

using System.ComponentModel;
using System.Threading.Tasks;

/// <summary>
/// Read Tracking Interface for the Current User
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IReadTrackCurrentUser
{
    /// <summary>
    /// Gets the Global Last Read DateTime a user Reads a topic or marks a forum as read
    /// </summary>
    /// <value>
    /// The last read.
    /// </value>
    DateTime LastRead { get; }

    /// <summary>
    /// Returns the last time that the forum was read or marked as Read.
    /// </summary>
    /// <param name="forumId">The forum Id of the Forum</param>
    /// <param name="readTimeOverride">The read time override.</param>
    /// <returns>
    /// Returns the DateTime object from the Forum Id.
    /// </returns>
    DateTime GetForumRead(int forumId, DateTime? readTimeOverride);

    /// <summary>
    /// Returns the last time that the Topic was read.
    /// </summary>
    /// <param name="topicId">The topic Id you wish to find the DateTime object for.</param>
    /// <param name="readTimeOverride">The read time override.</param>
    /// <returns>
    /// Returns the DateTime object from the topic Id.
    /// </returns>
    DateTime GetTopicRead(int topicId, DateTime? readTimeOverride);

    /// <summary>
    /// Gets the time the user last opened the topic itself (not the read time of its forum or of the last visit).
    /// </summary>
    /// <param name="topicId">The topic id.</param>
    /// <returns>
    /// The read time, <see langword="null"/> when the user is a guest or never opened the topic.
    /// </returns>
    DateTime? GetTopicVisit(int topicId);

    /// <summary>
    /// Add Or Update The Forum Read DateTime
    /// </summary>
    /// <param name="forumId">
    /// The forum Id of the Forum.
    /// </param>
    void SetForumRead(int forumId);

    /// <summary>
    /// Add Or Update The topic Read DateTime
    /// </summary>
    /// <param name="topicId">
    /// The topic id to mark read.
    /// </param>
    void SetTopicRead(int topicId);

    /// <summary>
    /// Marks a topic as read until a time: the later posts are unread again. When the forum was marked read later,
    /// the other topics of the forum with posts between the two times stay read (upstream YAF.NET 94c5534589).
    /// </summary>
    /// <param name="forumId">The forum of the topic.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="readTime">The time the topic is read until.</param>
    void SetTopicUnread(int forumId, int topicId, DateTime readTime);

    /// <summary>
    /// Marks a topic as unread: all posts, or a post and the posts after it.
    /// </summary>
    /// <param name="forumId">The forum of the topic.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="messageId">The first unread post (of the topic), or <c>null</c> for all posts.</param>
    /// <returns><c>false</c> when the topic has no posts or the post is not a post of the topic.</returns>
    Task<bool> MarkTopicUnreadAsync(int forumId, int topicId, int? messageId);
}
