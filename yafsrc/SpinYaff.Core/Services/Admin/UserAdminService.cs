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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The user management of the admins (moved from the EditUser page and its tabs).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal partial class UserAdminService : IUserAdminService, IHaveServiceLocator
{
    /// <summary>
    /// The source of the event log entries of the suspensions (the one of the old control).
    /// </summary>
    private const string SuspendLogSource = "YAF.Controls.EditUsersSuspend";

    /// <summary>
    /// Initializes a new instance of the <see cref="UserAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public UserAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<ServiceResult<Tuple<User, AspNetUsers, Rank, VAccess>>> OpenUserAsync(IForumActor admin, int userId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (!admin.IsAdmin)
        {
            return ServiceResult<Tuple<User, AspNetUsers, Rank, VAccess>>.From(ServiceResult.AccessDenied());
        }

        var editUser = await this.Get<IAspNetUsersHelper>().GetBoardUserAsync(userId, includeNonApproved: true);

        if (editUser is null)
        {
            return ServiceResult<Tuple<User, AspNetUsers, Rank, VAccess>>.From(ServiceResult.NotFound());
        }

        // only a host admin edits a host admin
        if (!admin.IsHostAdmin && editUser.Item1.UserFlags.IsHostAdmin)
        {
            return ServiceResult<Tuple<User, AspNetUsers, Rank, VAccess>>.From(ServiceResult.AccessDenied());
        }

        // the tabs edit the user of this cache entry: only after the check, and only for this admin
        this.Get<IDataCache>().Set(CacheKey(admin, userId), editUser);

        return ServiceResult.Ok(editUser);
    }

    /// <inheritdoc />
    public Tuple<User, AspNetUsers, Rank, VAccess> GetOpenedUser(IForumActor admin, int userId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return admin.IsAdmin ? this.Get<IDataCache>()[CacheKey(admin, userId)] as Tuple<User, AspNetUsers, Rank, VAccess> : null;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UpdateInfoAsync(IForumActor admin, int userId, UpdateUserInfoCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var opened = this.CheckOpened(admin, userId, out _);

        if (opened is not null)
        {
            return opened;
        }

        // the current flags are taken from the database, the cached user can be outdated (e.g. approved in the meantime)
        var currentUser = await this.GetRepository<User>().GetByIdAsync(userId);

        if (currentUser is null)
        {
            return ServiceResult.NotFound();
        }

        var userFlags = currentUser.UserFlags;

        // only a host admin can see (and change) the host admin setting,
        // the guest setting is read only (disabled checkboxes are not posted)
        if (admin.IsHostAdmin)
        {
            userFlags.IsHostAdmin = command.IsHostAdmin;
        }

        userFlags.IsActiveExcluded = command.IsExcludedFromActiveUsers;
        userFlags.Moderated = command.Moderated;

        // the rank must be a rank of this board
        var rankId = command.RankId;

        if (!await this.GetRepository<Rank>().ExistsAsync(r => r.ID == rankId && r.BoardID == admin.BoardId))
        {
            rankId = currentUser.RankID;
        }

        await this.GetRepository<User>().AdminSaveAsync(admin.BoardId, userId, userFlags.BitValue, rankId);

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> ApproveAsync(IForumActor admin, int userId)
    {
        var opened = this.CheckOpened(admin, userId, out _);

        if (opened is not null)
        {
            return opened;
        }

        await this.Get<IAspNetUsersHelper>().ApproveUserAsync(userId);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UnlockAsync(IForumActor admin, int userId)
    {
        var opened = this.CheckOpened(admin, userId, out var user);

        if (opened is not null)
        {
            return opened;
        }

        if (user.Item2 is null)
        {
            return ServiceResult.NotFound();
        }

        // the cached account can be outdated, the current one is taken from the database
        var aspNetUser = await this.Get<IAspNetUsersHelper>().GetUserAsync(user.Item2.Id);

        if (aspNetUser is not null)
        {
            aspNetUser.AccessFailedCount = 0;
            aspNetUser.LockoutEndDateUtc = null;

            await this.Get<IAspNetUsersHelper>().UpdateUserAsync(aspNetUser);
        }

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public List<GroupMember> GetRoles(IForumActor admin, int userId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (!admin.IsAdmin)
        {
            return [];
        }

        var roles = this.GetRepository<Group>().Member(admin.BoardId, userId);

        foreach (var role in roles.Where(role => role.IsMember))
        {
            role.Selected = true;
        }

        return roles;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SetRolesAsync(
        IForumActor admin,
        int userId,
        IReadOnlyCollection<int> groupIds,
        bool notify)
    {
        ArgumentNullException.ThrowIfNull(groupIds);

        var opened = this.CheckOpened(admin, userId, out var user);

        if (opened is not null)
        {
            return opened;
        }

        // a user keeps at least one role (without a role the user could not read any forum; the bulk
        // action of the users list keeps the last role too)
        if (groupIds.Count == 0)
        {
            return ServiceResult.Fail("ADMIN_USERS", "BULK_LAST_ROLE");
        }

        var addedRoles = new List<string>();
        var removedRoles = new List<string>();

        var isGuest = this.Get<IAspNetUsersHelper>().IsGuestUser(userId);

        // all roles of the board (the ones the page shows)
        foreach (var role in this.GetRepository<Group>().Member(admin.BoardId, userId))
        {
            var roleId = role.GroupID;
            var roleName = role.Name;

            // is user supposed to be in that role?
            var isChecked = groupIds.Contains(roleId);

            // save user in role
            this.GetRepository<UserGroup>().AddOrRemove(userId, roleId, isChecked);

            // update roles if this user isn't the guest
            if (isGuest)
            {
                continue;
            }

            switch (isChecked)
            {
                // add/remove user from roles in membership provider
                case true when !await this.Get<IAspNetUsersHelper>().IsUserInRoleAsync(user.Item2, roleName):
                    this.Get<IAspNetRolesHelper>().AddUserToRole(user.Item2, roleName);

                    addedRoles.Add(roleName);
                    break;
                case false when await this.Get<IAspNetUsersHelper>().IsUserInRoleAsync(user.Item2, roleName):
                    await this.Get<IAspNetUsersHelper>().RemoveUserFromRoleAsync(user.Item2, roleName);

                    removedRoles.Add(roleName);
                    break;
            }
        }

        await this.Get<IRaiseEventAsync>().RaiseAsync(new UpdateUserStyleEvent(userId));

        if (addedRoles.Count != 0 || removedRoles.Count != 0)
        {
            this.Get<IRaiseEvent>().Raise(new UserRolesChangedEvent(userId, addedRoles, removedRoles));
        }

        if (notify)
        {
            // send notification to user
            if (addedRoles.Count != 0)
            {
                await this.Get<ISendNotification>().SendRoleAssignmentNotificationAsync(user.Item1, addedRoles);
            }

            if (removedRoles.Count != 0)
            {
                await this.Get<ISendNotification>().SendRoleUnAssignmentNotificationAsync(user.Item1, removedRoles);
            }
        }

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SetPointsAsync(IForumActor admin, int userId, int points, PointsOperation operation)
    {
        var opened = this.CheckOpened(admin, userId, out _);

        if (opened is not null)
        {
            return opened;
        }

        switch (operation)
        {
            case PointsOperation.Add:
                await this.GetRepository<User>().AddPointsAsync(userId, null, points);
                break;
            case PointsOperation.Remove:
                await this.GetRepository<User>().RemovePointsAsync(userId, null, points);
                break;
            default:
                await this.GetRepository<User>().SetPointsAsync(userId, points);
                break;
        }

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<DateTime>> SuspendAsync(
        IForumActor admin,
        int userId,
        int count,
        SuspendUnit unit,
        string reason)
    {
        var opened = this.CheckOpened(admin, userId, out var user);

        if (opened is not null)
        {
            return ServiceResult<DateTime>.From(opened);
        }

        // is user to be suspended admin?
        if (user.Item4.IsAdmin > 0 || user.Item1.UserFlags.IsHostAdmin)
        {
            return ServiceResult<DateTime>.From(SuspendError("ERROR_ADMINISTRATORS"));
        }

        // is user to be suspended forum moderator, while user suspending him is not admin?
        if (!admin.IsAdmin && user.Item4.IsForumModerator > 0)
        {
            return ServiceResult<DateTime>.From(SuspendError("ERROR_FORUMMODERATORS"));
        }

        // verify the user isn't guest...
        if (user.Item1.UserFlags.IsGuest)
        {
            return ServiceResult<DateTime>.From(SuspendError("ERROR_GUESTACCOUNT"));
        }

        // time until when user is suspended (stored and checked as UTC)
        var suspend = DateTime.UtcNow;

        // number inserted by suspending user (at most 100 years, a huge value would fail)
        count = Math.Clamp(
            count,
            1,
            unit switch
                {
                    SuspendUnit.Hours => 36500 * 24,
                    SuspendUnit.Minutes => 36500 * 24 * 60,
                    _ => 36500
                });

        // what time units are used for suspending
        suspend = unit switch
            {
                SuspendUnit.Days => suspend.AddDays(count),
                SuspendUnit.Hours => suspend.AddHours(count),
                SuspendUnit.Minutes => suspend.AddMinutes(count),
                _ => suspend
            };

        await this.GetRepository<User>().SuspendAsync(userId, suspend, reason, admin.UserId);

        await this.Get<IModerationLog>().AddAsync(
            admin,
            ModerationActionType.Suspend,
            userId,
            reason: reason,
            details: suspend.ToString("o", System.Globalization.CultureInfo.InvariantCulture));

        // like the removal of a suspension only with the setting (it was always logged)
        if (this.Get<BoardSettings>().LogUserSuspendedUnsuspended)
        {
            this.Get<ILogger<UserAdminService>>().Log(
                admin.UserId,
                SuspendLogSource,
                $"User {user.Item1.DisplayOrUserName()} was suspended by {admin.DisplayName} until: {suspend} (UTC)",
                EventLogTypes.UserSuspended);
        }

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        await this.Get<ISendNotification>().SendUserSuspensionNotificationAsync(
            this.Get<IDateTimeService>().GetUserDateTime(suspend, user.Item1.TimeZoneInfo),
            reason,
            user.Item1);

        return ServiceResult.Ok(suspend);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UnsuspendAsync(IForumActor admin, int userId)
    {
        var opened = this.CheckOpened(admin, userId, out var user);

        if (opened is not null)
        {
            return opened;
        }

        // un-suspend user
        await this.GetRepository<User>().SuspendAsync(userId);

        await this.Get<IModerationLog>().AddAsync(admin, ModerationActionType.Unsuspend, userId);

        if (this.Get<BoardSettings>().LogUserSuspendedUnsuspended)
        {
            this.Get<ILogger<UserAdminService>>().Log(
                admin.UserId,
                SuspendLogSource,
                $"User {user.Item1.DisplayOrUserName()} was un-suspended by {admin.DisplayName}.",
                EventLogTypes.UserUnsuspended);
        }

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        await this.Get<ISendNotification>().SendUserSuspensionEndedNotificationAsync(user.Item1);

        return ServiceResult.Ok();
    }

    /// <summary>
    /// The cache key of a user opened by an admin.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The key.</returns>
    private static string CacheKey(IForumActor admin, int userId)
    {
        return string.Format(Constants.Cache.EditUser, $"{userId}-{admin.UserId}");
    }

    /// <summary>
    /// A suspension that is not allowed.
    /// </summary>
    /// <param name="tag">The text of the profile page.</param>
    /// <returns>The result.</returns>
    private static ServiceResult SuspendError(string tag)
    {
        return ServiceResult.Fail(new ServiceError("PROFILE", tag, []), MessageTypes.danger);
    }

    /// <summary>
    /// Checks that the actor is an admin who opened the user.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="userId">The user.</param>
    /// <param name="user">The opened user.</param>
    /// <returns>Null when the user is opened, otherwise the failure (access denied or not found).</returns>
    private ServiceResult CheckOpened(IForumActor admin, int userId, out Tuple<User, AspNetUsers, Rank, VAccess> user)
    {
        ArgumentNullException.ThrowIfNull(admin);

        user = null;

        if (!admin.IsAdmin)
        {
            return ServiceResult.AccessDenied();
        }

        user = this.GetOpenedUser(admin, userId);

        return user is null ? ServiceResult.NotFound() : null;
    }
}
