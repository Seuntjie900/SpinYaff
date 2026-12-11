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

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The read side of the members: the profile of a user, the account page, the team, the active users and the
/// members list.
/// </summary>
public interface IMemberQueryService
{
    /// <summary>
    /// Gets the groups (roles) of a user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The groups.</returns>
    List<Group> GetGroups(int userId);

    /// <summary>
    /// Gets the thanks a user received.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The number of thanked posts and the number of thanks.</returns>
    (int Posts, string ThanksReceived) GetThanksReceived(int userId);

    /// <summary>
    /// Gets the last posts of a user the viewer can read.
    /// </summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="userId">The user.</param>
    /// <param name="count">The number of posts.</param>
    /// <returns>The posts.</returns>
    List<Tuple<Message, Topic, User>> GetLastPosts(IForumActor viewer, int userId, int count);

    /// <summary>
    /// Gets a page of the albums of a user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The albums.</returns>
    List<UserAlbum> GetAlbums(int userId, int pageIndex, int pageSize);

    /// <summary>
    /// Gets the friends of a user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The friends.</returns>
    List<BuddyUser> GetFriends(int userId);

    /// <summary>
    /// Gets a value indicating whether a user has another user in the friend list (an approved friend, not a
    /// request).
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="friendId">The other user.</param>
    /// <returns>True when the other user is a friend.</returns>
    bool HasFriend(int userId, int friendId);

    /// <summary>
    /// Gets the custom profile fields of a user (cached).
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The values with their fields.</returns>
    List<Tuple<ProfileCustom, ProfileDefinition>> GetCustomProfile(int userId);

    /// <summary>
    /// Gets the activity stream of the actor.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The activities.</returns>
    List<Tuple<Activity, Topic>> GetTimeline(IForumActor actor);

    /// <summary>
    /// Gets the admins of the team (approved and not deleted).
    /// </summary>
    /// <returns>The admins.</returns>
    Task<List<User>> GetTeamAdminsAsync();

    /// <summary>
    /// Gets the moderators of the team with the forums they moderate that the viewer can read.
    /// </summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The moderators.</returns>
    Task<List<SimpleModerator>> GetTeamModeratorsAsync(IForumActor viewer);

    /// <summary>
    /// Gets a forum the viewer can read.
    /// </summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>The forum (null: not found or not readable).</returns>
    Task<Forum> GetReadableForumAsync(IForumActor viewer, int forumId);

    /// <summary>
    /// Gets a page of the active users.
    /// </summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="showGuests">Show the guests.</param>
    /// <param name="showCrawlers">Show the crawlers.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="guestsOnly">Only the guests.</param>
    /// <param name="hiddenOnly">Only the hidden users.</param>
    /// <param name="hideHidden">Leave out the hidden users.</param>
    /// <returns>The active users.</returns>
    List<ActiveUser> GetActiveUsers(
        IForumActor viewer,
        bool showGuests,
        bool showCrawlers,
        int pageIndex,
        int pageSize,
        bool guestsOnly = false,
        bool hiddenOnly = false,
        bool hideHidden = false);

    /// <summary>
    /// Gets the ranks of the board (the filter of the members list).
    /// </summary>
    /// <returns>The ranks.</returns>
    IList<Rank> GetRanks();

    /// <summary>
    /// Gets the groups (roles) of the board (the filter of the members list).
    /// </summary>
    /// <returns>The groups.</returns>
    IList<Group> GetBoardGroups();

    /// <summary>
    /// Gets a user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The user, null for an unknown user.</returns>
    User GetUser(int userId);

    /// <summary>
    /// Finds the users of the board whose (display) name starts with a text (the mentions of the editor).
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="prefix">The start of the name.</param>
    /// <returns>The users.</returns>
    Task<List<User>> FindUsersAsync(IForumActor actor, string prefix);

    /// <summary>
    /// Gets the active users of the online status (cached).
    /// </summary>
    /// <returns>The active users.</returns>
    List<ActiveUser> GetOnlineUsers();

    /// <summary>
    /// Gets the active users and guests of the board of the actor (the browser and platform statistics).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The active entries.</returns>
    Task<List<Active>> GetBoardActiveAsync(IForumActor actor);

    /// <summary>
    /// Gets the users of the board of the actor who registered in the last two years (cached).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The users.</returns>
    Task<List<User>> GetRecentRegistrationsAsync(IForumActor actor);

    /// <summary>
    /// Gets a user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The user, or <c>null</c>.</returns>
    Task<User> GetUserAsync(int userId);

    /// <summary>
    /// Gets the number of albums of a user (the pager of the albums page and of the profile).
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The number of albums.</returns>
    int CountAlbums(int userId);

    /// <summary>
    /// Gets how often a user has thanked for posts (the profile).
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The number of thanks the user gave.</returns>
    long GetThanksFromUser(int userId);

    /// <summary>
    /// Gets the users who are in a forum right now (the active users of the forum page).
    /// </summary>
    /// <param name="forumId">The forum.</param>
    /// <returns>The active users.</returns>
    List<ActiveUser> GetForumActiveUsers(int forumId);

    /// <summary>
    /// Gets the users who read a topic right now (the active users of the topic page).
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>The active users.</returns>
    List<ActiveUser> GetTopicActiveUsers(int topicId);
}
