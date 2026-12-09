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

namespace SpinYaff.Types.Objects;

using SpinYaff.Types.Constants;

/// <summary>
/// The rights of a user in a forum. <see cref="Upload"/> and <see cref="Download"/> are board-wide
/// rights of the groups of the user, they are the same in every forum.
/// </summary>
/// <param name="ForumId">The forum id.</param>
/// <param name="Read">Read the forum.</param>
/// <param name="Post">Create topics.</param>
/// <param name="Reply">Reply to topics.</param>
/// <param name="Priority">Create sticky / announcement topics.</param>
/// <param name="Poll">Create polls.</param>
/// <param name="Vote">Vote in polls.</param>
/// <param name="Moderate">Moderate the forum.</param>
/// <param name="Edit">Edit own posts.</param>
/// <param name="Delete">Delete own posts.</param>
/// <param name="Upload">Upload attachments.</param>
/// <param name="Download">Download attachments.</param>
/// <param name="IsForumModerator">The user is in a forum moderator group.</param>
public record ForumRights(
    int ForumId,
    bool Read,
    bool Post,
    bool Reply,
    bool Priority,
    bool Poll,
    bool Vote,
    bool Moderate,
    bool Edit,
    bool Delete,
    bool Upload,
    bool Download,
    bool IsForumModerator)
{
    /// <summary>
    /// No rights in the forum.
    /// </summary>
    /// <param name="forumId">The forum id.</param>
    /// <returns>The rights.</returns>
    public static ForumRights None(int forumId)
    {
        return new ForumRights(forumId, false, false, false, false, false, false, false, false, false, false, false, false);
    }

    /// <summary>
    /// Checks one right.
    /// </summary>
    /// <param name="right">The right.</param>
    /// <returns>Returns if the user has the right.</returns>
    public bool Has(ForumRight right)
    {
        return right switch
            {
                ForumRight.Read => this.Read,
                ForumRight.Post => this.Post,
                ForumRight.Reply => this.Reply,
                ForumRight.Priority => this.Priority,
                ForumRight.Poll => this.Poll,
                ForumRight.Vote => this.Vote,
                ForumRight.Moderate => this.Moderate,
                ForumRight.Edit => this.Edit,
                ForumRight.Delete => this.Delete,
                ForumRight.Upload => this.Upload,
                ForumRight.Download => this.Download,
                _ => throw new ArgumentOutOfRangeException(nameof(right), right, null)
            };
    }
}
