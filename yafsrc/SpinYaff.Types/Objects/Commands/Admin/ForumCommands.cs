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

namespace SpinYaff.Types.Objects.Commands.Admin;

using System.Collections.Generic;

/// <summary>
/// Saves a category of the board.
/// </summary>
/// <param name="Id">The category, null for a new one.</param>
/// <param name="Name">The name (unique in the board).</param>
/// <param name="Image">The file name of the image, or null.</param>
/// <param name="SortOrder">The sort order.</param>
/// <param name="IsActive">The category is active.</param>
public record SaveCategoryCommand(int? Id, string Name, string Image, short SortOrder, bool IsActive);

/// <summary>
/// Saves a forum of the board with the access of the roles.
/// </summary>
/// <param name="Id">The forum, null for a new forum or a copy.</param>
/// <param name="Copy">The forum is a copy of another forum.</param>
/// <param name="CategoryId">The category (0 is no category).</param>
/// <param name="ParentId">The parent forum, or null.</param>
/// <param name="Name">The name.</param>
/// <param name="Description">The description.</param>
/// <param name="SortOrder">The sort order.</param>
/// <param name="Locked">The forum is locked.</param>
/// <param name="Hidden">The forum is hidden from users without read access.</param>
/// <param name="IsTest">The forum is a test forum.</param>
/// <param name="Moderated">The forum is moderated.</param>
/// <param name="ModeratedPostCount">The posts of users with fewer posts are moderated (null: all posts).</param>
/// <param name="ModerateNewTopicOnly">Only new topics are moderated.</param>
/// <param name="RemoteUrl">The remote URL.</param>
/// <param name="ThemeUrl">The theme.</param>
/// <param name="ImageUrl">The file name of the image, or null.</param>
/// <param name="Styles">The styles.</param>
/// <param name="Access">The access masks of the roles.</param>
public record SaveForumCommand(
    int? Id,
    bool Copy,
    int CategoryId,
    int? ParentId,
    string Name,
    string Description,
    int SortOrder,
    bool Locked,
    bool Hidden,
    bool IsTest,
    bool Moderated,
    int? ModeratedPostCount,
    bool ModerateNewTopicOnly,
    string RemoteUrl,
    string ThemeUrl,
    string ImageUrl,
    string Styles,
    IReadOnlyList<GroupAccessMask> Access)
{
    /// <summary>
    /// Gets the days without a new post after which a topic of the forum is locked (null or 0: never).
    /// </summary>
    public int? AutoLockDays { get; init; }

    /// <summary>
    /// Gets the days after the last post after which a solved topic of the forum is locked (null or 0: never).
    /// </summary>
    public int? AutoLockSolvedDays { get; init; }

    /// <summary>
    /// Gets the versions of the product the forum is about, separated by commas, the oldest first.
    /// </summary>
    public string Versions { get; init; }
}
