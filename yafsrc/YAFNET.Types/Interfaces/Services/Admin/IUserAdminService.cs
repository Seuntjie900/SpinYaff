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

namespace YAF.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Types.InputModels;
using YAF.Types.Models;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;
using YAF.Types.Objects.Commands.Admin;
using YAF.Types.Objects.Commands.Profiles;

/// <summary>
/// The user management of the admins (the user editor and its tabs).
/// </summary>
/// <remarks>
/// The user editor opens a user (<see cref="OpenUserAsync"/>), the tabs change only an opened user of the
/// admin: a user that is not opened is not found. Every method needs an admin.
/// </remarks>
public interface IUserAdminService
{
    /// <summary>
    /// Opens a user in the user editor of the admin.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The user with the account, the rank and the access; not found for an unknown user, access denied
    /// for a host admin when the admin is not a host admin.</returns>
    Task<ServiceResult<Tuple<User, AspNetUsers, Rank, VAccess>>> OpenUserAsync(IForumActor admin, int userId);

    /// <summary>
    /// Gets a user the admin opened in the user editor.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The user (as it was opened), or null when the admin did not open it.</returns>
    Tuple<User, AspNetUsers, Rank, VAccess> GetOpenedUser(IForumActor admin, int userId);

    /// <summary>
    /// Saves the info tab: the flags and the rank.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="command">The values.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> UpdateInfoAsync(IForumActor admin, int userId, UpdateUserInfoCommand command);

    /// <summary>
    /// Approves an opened user.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> ApproveAsync(IForumActor admin, int userId);

    /// <summary>
    /// Unlocks the account of an opened user (after too many failed sign ins).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <returns>The result, not found for a user without an account.</returns>
    Task<ServiceResult> UnlockAsync(IForumActor admin, int userId);

    /// <summary>
    /// Gets the roles (groups) of the board with the membership of a user.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The roles, the ones of the user are selected.</returns>
    List<GroupMember> GetRoles(IForumActor admin, int userId);

    /// <summary>
    /// Sets the roles of an opened user. Raises <c>UserRolesChangedEvent</c> when roles of the account changed.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="groupIds">The roles of the user, the other roles of the board are removed.</param>
    /// <param name="notify">Sends the user an email about the added and removed roles.</param>
    /// <returns>The result; a user keeps at least one role.</returns>
    Task<ServiceResult> SetRolesAsync(IForumActor admin, int userId, IReadOnlyCollection<int> groupIds, bool notify);

    /// <summary>
    /// Changes the points of an opened user.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="points">The points.</param>
    /// <param name="operation">Adds, removes or sets the points.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> SetPointsAsync(IForumActor admin, int userId, int points, PointsOperation operation);

    /// <summary>
    /// Suspends an opened user, the user gets an email.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="count">The number of units (at most 100 years).</param>
    /// <param name="unit">The unit.</param>
    /// <param name="reason">The reason.</param>
    /// <returns>The end of the suspension (UTC); admins, forum moderators (by a user who is not an admin) and the
    /// guest cannot be suspended.</returns>
    Task<ServiceResult<DateTime>> SuspendAsync(IForumActor admin, int userId, int count, SuspendUnit unit, string reason);

    /// <summary>
    /// Ends the suspension of an opened user, the user gets an email.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> UnsuspendAsync(IForumActor admin, int userId);

    /// <summary>
    /// Gets a page of the attachments of a user.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The attachments.</returns>
    List<Attachment> GetAttachments(IForumActor admin, int userId, int pageIndex, int pageSize);

    /// <summary>
    /// Deletes attachments of an opened user with their files.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="attachmentIds">The attachments, only the ones of the user are deleted.</param>
    /// <returns>The number of deleted attachments.</returns>
    Task<ServiceResult<int>> DeleteAttachmentsAsync(IForumActor admin, int userId, IEnumerable<int> attachmentIds);

    /// <summary>
    /// Gets the posts and the addresses of a user (the addresses of the posts, otherwise the address of the user).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The number of posts and the addresses.</returns>
    (int PostCount, List<string> IpAddresses) GetPostsAndAddresses(IForumActor admin, int userId);

    /// <summary>
    /// Deletes all posts of an opened user (a spammer), with bans and the deletion or the suspension of the account.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="command">The options.</param>
    /// <returns>True when the account was deleted; the admin, the guest and admins cannot be deleted (nothing is
    /// changed); a failed report fails after the bans and the deleted posts.</returns>
    Task<ServiceResult<bool>> KillAsync(IForumActor admin, int userId, KillUserCommand command);

    /// <summary>
    /// Checks a signature for an opened user (the bb codes and the length of the rules of the user).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="signature">The signature.</param>
    /// <returns>The prepared signature (no html, bad words replaced), or the failure (texts of the user editor).</returns>
    Task<ServiceResult<string>> ValidateSignatureAsync(IForumActor admin, int userId, string signature);

    /// <summary>
    /// Saves the signature of an opened user, an empty signature removes it.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="signature">The signature.</param>
    /// <returns>The result, an invalid signature is not saved.</returns>
    Task<ServiceResult> UpdateSignatureAsync(IForumActor admin, int userId, string signature);

    /// <summary>
    /// Saves the settings tab of an opened user.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="command">The values.</param>
    /// <returns>The result; an invalid or used email address is not saved (nothing is saved).</returns>
    Task<ServiceResult> UpdateSettingsAsync(IForumActor admin, int userId, AdminUserSettingsCommand command);

    /// <summary>
    /// Saves the profile tab of an opened user (the checks of the own profile, without the spam check and the
    /// required custom fields).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The opened user.</param>
    /// <param name="input">The profile.</param>
    /// <returns>The result (texts of the user editor for the lengths of the name and the fields).</returns>
    Task<ServiceResult<ProfileSaveState>> UpdateProfileAsync(IForumActor admin, int userId, EditProfileInputModel input);
}
