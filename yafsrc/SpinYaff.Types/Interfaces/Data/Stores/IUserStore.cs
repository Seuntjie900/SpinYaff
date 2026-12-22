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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The data operations of <see cref="User"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IUserStore
{
    /// <summary>
    /// Upgrade user, i.e. promote rank if conditions allow it
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    Task PromoteAsync(int userId);

    /// <summary>
    /// Update all User Styles for the Board.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    Task UpdateStylesAsync(int boardId);

    /// <summary>
    /// Update User style
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    Task UpdateStyleAsync(int userId);

    /// <summary>
    /// Gets the Members count by Board Id.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <returns>
    /// The <see cref="long"/>.
    /// </returns>
    Task<long> BoardMembersAsync(int boardId);

    /// <summary>
    /// Gets the first characters of the user names and display names of the members of the board (approved users
    /// with an account, not the guests and not the deleted users).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <returns>The distinct first characters.</returns>
    List<string> GetMemberInitials(int boardId);

    /// <summary>
    /// Gets the Latest Users (for the last 6 month).
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <returns>
    /// The <see cref="User"/>.
    /// </returns>
    Task<List<User>> LatestAsync(int boardId);

    /// <summary>
    /// List the reporters.
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// Returns the List of Message Reporters
    /// </returns>
    Task<List<Tuple<MessageReportedAudit, User>>> MessageReportersAsync(int messageId);

    /// <summary>
    /// List the reporters.
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// The List of Message Reporters
    /// </returns>
    Task<List<Tuple<User, MessageReportedAudit>>> MessageReporterAsync(int messageId, int userId);

    /// <summary>
    /// Get the Last Active Members
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="guestUserId">
    /// The guest User Id.
    /// </param>
    /// <param name="startDate">
    /// The start date.
    /// </param>
    /// <param name="displayNumber">
    /// The display number.
    /// </param>
    /// <returns>
    /// Returns the Last Active Members
    /// </returns>
    Task<List<LastActive>> LastActiveAsync(int boardId, int guestUserId, DateTime startDate, int displayNumber);

    /// <summary>
    /// Add Reputation Points to the specified user id.
    /// </summary>
    /// <param name="userId">
    /// The user ID.
    /// </param>
    /// <param name="fromUserId">
    /// From user ID.
    /// </param>
    /// <param name="points">
    /// The points.
    /// </param>
    Task AddPointsAsync(int userId, int? fromUserId, int points);

    /// <summary>
    /// Remove Reputation Points from the specified user id.
    /// </summary>
    /// <param name="userId">
    /// The user ID.
    /// </param>
    /// <param name="fromUserId">
    /// From user ID.
    /// </param>
    /// <param name="points">
    /// The points.
    /// </param>
    Task RemovePointsAsync(int userId, int? fromUserId, int points);

    /// <summary>
    /// Update the User from the Edit User Page
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="flags">
    /// The flags.
    /// </param>
    /// <param name="rankId">
    /// The rank id.
    /// </param>
    Task AdminSaveAsync(int boardId, int userId, int flags, int rankId);

    /// <summary>
    /// Approves the User
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    Task ApproveAsync(int userId);

    /// <summary>
    /// Approves the User
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    Task ApproveAsync(User user);

    /// <summary>
    /// The user AspNet.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="userName">
    /// The username.
    /// </param>
    /// <param name="displayName">
    /// The display Name.
    /// </param>
    /// <param name="email">
    /// The email.
    /// </param>
    /// <param name="providerUserKey">
    /// The provider user key.
    /// </param>
    /// <param name="pageSize">
    /// The default page size.
    /// </param>
    /// <param name="isApproved">
    /// The is approved.
    /// </param>
    /// <param name="existingUser">
    /// The existing User.
    /// </param>
    /// <returns>
    /// The <see cref="int"/>.
    /// </returns>
    Task<int> AspNetAsync(int boardId, string userName, string displayName, string email, string providerUserKey, int pageSize, bool isApproved, User existingUser = null);

    /// <summary>
    /// Delete the User
    /// </summary>
    /// <param name="user">
    /// The user that will be deleted
    /// </param>
    Task DeleteAsync(User user);

    /// <summary>
    /// Remove User Avatar
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    Task DeleteAvatarAsync(int userId);

    /// <summary>
    /// Gets all Users that Watch that topic or the Forum
    /// </summary>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// List of the Users
    /// </returns>
    Task<List<User>> WatchMailListAsync(int topicId, int userId);

    /// <summary>
    /// Gets the number of the users of each group of the board that get a mail to the group (the same users as
    /// <see cref="GroupEmailsAsync"/>: approved, not disabled, with an email).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <returns>The number of the users by the group id.</returns>
    Dictionary<int, int> GroupEmailCounts(int boardId);

    /// <summary>
    /// Gets all Emails from User in Group
    /// </summary>
    /// <param name="groupId">
    /// The group id.
    /// </param>
    /// <returns>
    /// Returns all Users Emails from the Group
    /// </returns>
    Task<List<string>> GroupEmailsAsync(int groupId);

    /// <summary>
    /// Gets the user id from the Provider User Key
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="providerUserKey">
    /// The provider user key.
    /// </param>
    /// <returns>
    /// Returns the User Id
    /// </returns>
    Task<User> GetUserByProviderKeyAsync(int? boardId, string providerUserKey);

    /// <summary>
    /// Returns data about albums: allowed number of images and albums
    /// </summary>
    /// <param name="userId">
    /// The userID
    /// </param>
    /// <param name="boardId">
    /// The boardID
    /// </param>
    /// <returns>
    /// Returns the Stats.
    /// </returns>
    Task<dynamic> MaxAlbumDataAsync(int userId, int boardId);

    /// <summary>
    /// Returns data about allowed signature tags and character limits
    /// </summary>
    /// <param name="userId">
    /// The User Id
    /// </param>
    /// <param name="boardId">
    /// The Board Id
    /// </param>
    /// <returns>
    /// Returns the Stats
    /// </returns>
    Task<dynamic> SignatureDataAsync(int userId, int boardId);

    /// <summary>
    /// To return a rather rarely updated active user data
    /// </summary>
    /// <param name="userId">
    /// The UserID. It is always should have a positive &gt; 0 value.
    /// </param>
    /// <param name="boardId">
    /// The board ID.
    /// </param>
    /// <param name="showPendingBuddies">
    /// The show Pending Buddies.
    /// </param>
    /// <param name="showUnreadPMs">
    /// The show Unread PMs.
    /// </param>
    /// <param name="showUserAlbums">
    /// The show User Albums.
    /// </param>
    /// <returns>
    /// The <see cref="UserLazyData"/>.
    /// </returns>
    Task<UserLazyData> LazyDataAsync(int userId, int boardId, bool showPendingBuddies, bool showUnreadPMs, bool showUserAlbums);

    /// <summary>
    /// Update User
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="flags">
    /// The user flags.
    /// </param>
    /// <param name="timeZone">
    /// The time zone.
    /// </param>
    /// <param name="languageFile">
    /// The language file.
    /// </param>
    /// <param name="culture">
    /// the user culture
    /// </param>
    /// <param name="themeFile">
    /// The theme File.
    /// </param>
    /// <param name="hideUser">
    /// The hide User.
    /// </param>
    /// <param name="activity">
    /// The activity.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    Task SaveAsync(int userId, UserFlags flags, string timeZone, string languageFile, string culture, string themeFile, bool hideUser, bool activity, int pageSize);

    /// <summary>
    /// The update display name.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="displayName">
    /// The display name.
    /// </param>
    Task UpdateDisplayNameAsync(User user, string displayName);

    /// <summary>
    /// Save the User Avatar
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="avatarUrl">
    /// The avatar url.
    /// </param>
    /// <param name="stream">
    /// The stream.
    /// </param>
    /// <param name="avatarImageType">
    /// The avatar image type.
    /// </param>
    Task SaveAvatarAsync(int userId, string avatarUrl, Stream stream, string avatarImageType);

    /// <summary>
    /// Saves the notification type for a user
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="autoWatchTopics">
    /// The auto Watch Topics.
    /// </param>
    /// <param name="notificationType">
    /// The notification type.
    /// </param>
    /// <param name="dailyDigest">
    /// The daily Digest.
    /// </param>
    Task SaveNotificationAsync(int userId, bool autoWatchTopics, int? notificationType, bool dailyDigest);

    /// <summary>
    /// Gets the List of Administrators
    /// </summary>
    /// <param name="boardId">
    /// The board identifier.
    /// </param>
    /// <returns>
    /// Returns List with all Admin. Users
    /// </returns>
    Task<List<User>> ListAdminsAsync(int? boardId = null);

    /// <summary>
    /// Gets all Unapproved Users by Board Id.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <returns>
    /// Returns all Unapproved Users
    /// </returns>
    Task<List<User>> GetUnApprovedUsersAsync(int boardId);

    /// <summary>
    /// Saves the signature.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="signature">The signature.</param>
    Task SaveSignatureAsync(int userId, string signature);

    /// <summary>
    /// Sets the points.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="points">The points.</param>
    Task SetPointsAsync(int userId, int points);

    /// <summary>
    /// Suspends or Un-suspend the User
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="suspend">The suspend date and time.</param>
    /// <param name="suspendReason">The suspend reason.</param>
    /// <param name="suspendBy">Suspend by User Id.</param>
    Task SuspendAsync(int userId, DateTime? suspend = null, string suspendReason = null, int suspendBy = 0);

    /// <summary>
    /// Updates Block Flags for the User.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="flags">
    /// The flags.
    /// </param>
    Task UpdateBlockFlagsAsync(int userId, int flags);

    /// <summary>
    /// Gets the list of recently (last 24 hours) logged-in users.
    /// </summary>
    /// <returns>
    /// The list of users.
    /// </returns>
    Task<List<ActiveUser>> GetRecentUsersAsync();

    /// <summary>
    /// Gets the forum moderators.
    /// </summary>
    /// <returns>
    /// Returns the List of Forum Moderators
    /// </returns>
    Task<List<SimpleModerator>> GetForumModeratorsAsync();

    /// <summary>
    /// Gets the registered users by month.
    /// </summary>
    /// <param name="boardId">The board identifier.</param>
    /// <returns>System.Collections.Generic.List&lt;SpinYaff.Types.Models.User&gt;.</returns>
    Task<List<User>> GetRegisteredUsersByMonthAsync(int boardId);

    /// <summary>
    /// The ids of the approved users of the board that are not guests (the achievements check, 50-09).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <returns>The user ids.</returns>
    Task<List<int>> GetApprovedUserIdsAsync(int boardId);

    /// <summary>
    /// The avatar columns of the users, without the uploaded images (50-09).
    /// </summary>
    /// <param name="userIds">The user ids.</param>
    /// <returns>The avatars.</returns>
    List<UserAvatar> GetAvatars(List<int> userIds);

    /// <summary>
    /// The user of the board with its rank and an access row (50-09).
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="boardId">The board id.</param>
    /// <param name="includeNonApproved">Include a user that is not approved.</param>
    /// <returns>The user, rank and access row, <see langword="null"/> when there is no such user.</returns>
    Task<Tuple<User, Rank, VAccess>> GetBoardUserAsync(int userId, int boardId, bool includeNonApproved);

    /// <summary>
    /// The users of the board for the admin (Admin > Users, 50-09), ordered by name.
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="pageIndex">The zero based page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="name">Part of the name or display name.</param>
    /// <param name="email">Part of the email.</param>
    /// <param name="joinedDate">Only the users that joined after it.</param>
    /// <param name="onlySuspended">Only the suspended users.</param>
    /// <param name="groupId">Only the members of the group.</param>
    /// <param name="rankId">Only the users of the rank.</param>
    /// <param name="includeGuests">Include the guests.</param>
    /// <param name="includeNonApproved">Include the users that are not approved.</param>
    /// <returns>The page of users, each with the total count.</returns>
    List<PagedUser> GetUsersPaged(
        int boardId,
        int pageIndex,
        int pageSize,
        string name,
        string email,
        DateTime? joinedDate,
        bool onlySuspended,
        int? groupId,
        int? rankId,
        bool includeGuests,
        bool includeNonApproved);

    /// <summary>
    /// The members list (50-09).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="groupId">Only the members of the group.</param>
    /// <param name="rankId">Only the users of the rank.</param>
    /// <param name="startLetter">The first letter of the name, <see cref="char.MinValue"/> for any.</param>
    /// <param name="name">Part of the name or display name (without a start letter).</param>
    /// <param name="pageIndex">The zero based page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="sortName">The sort by name (1 ascending, 2 descending).</param>
    /// <param name="sortRank">The sort by rank.</param>
    /// <param name="sortJoined">The sort by join date.</param>
    /// <param name="sortPosts">The sort by posts.</param>
    /// <param name="sortLastVisit">The sort by last visit.</param>
    /// <param name="numPosts">The number of posts to compare with.</param>
    /// <param name="numPostCompare">The comparison (1 equal, 2 less or equal, 3 greater or equal).</param>
    /// <returns>The page of members, each with the total count.</returns>
    List<PagedUser> ListMembersPaged(
        int boardId,
        int? groupId,
        int? rankId,
        char startLetter,
        string name,
        int pageIndex,
        int pageSize,
        int? sortName,
        int? sortRank,
        int? sortJoined,
        int? sortPosts,
        int? sortLastVisit,
        int? numPosts,
        int numPostCompare);
}
