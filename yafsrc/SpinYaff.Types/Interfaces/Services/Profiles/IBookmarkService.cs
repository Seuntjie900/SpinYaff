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

/// <summary>
/// The bookmarked posts of the members: the bookmark button of a post and the page My Bookmarks. Guests have no
/// bookmarks.
/// </summary>
public interface IBookmarkService
{
    /// <summary>
    /// Gets the posts of a topic the member bookmarked (for the buttons of the posts of a page).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The ids of the bookmarked posts.</returns>
    HashSet<int> GetTopicBookmarks(IForumActor actor, int topicId);

    /// <summary>
    /// Bookmarks a post or removes the bookmark. A bookmark can always be removed, a new one only for a post the
    /// member can read.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="messageId">The post.</param>
    /// <returns>True if the post is bookmarked now, false if the bookmark was removed, null if the member may not
    /// bookmark the post.</returns>
    Task<bool?> ToggleAsync(IForumActor actor, int messageId);

    /// <summary>
    /// Saves the note of a bookmark of the member (an empty note removes it, a note is cut to 255 characters).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="bookmarkId">The bookmark.</param>
    /// <param name="note">The note.</param>
    /// <returns>A task.</returns>
    Task SetNoteAsync(IForumActor actor, int bookmarkId, string note);

    /// <summary>
    /// Removes a bookmark of the member (not the bookmark of another member).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="bookmarkId">The bookmark.</param>
    /// <returns>True if a bookmark was removed.</returns>
    Task<bool> DeleteOwnAsync(IForumActor actor, int bookmarkId);

    /// <summary>
    /// Gets the bookmarks of the member the member can (still) read, the newest first, with the post, its topic,
    /// forum and author. Posts in deleted topics are only listed for moderators of the forum.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <returns>The bookmarks.</returns>
    Task<List<(Bookmark Bookmark, Message Message, Topic Topic, Forum Forum, User Author)>> GetOwnBookmarksAsync(IForumActor actor);
}
