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
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The user list of the admins: the filter, the deletion of a user, the bulk actions, the locking of inactive
/// accounts and the export (moved from the Users page).
/// </summary>
/// <remarks>
/// The access to the page can be given to users that are not admins (the page checks it), so these methods do not
/// need an admin: the bulk actions skip moderators when the actor is not an admin.
/// </remarks>
internal partial class UserAdminService
{
    /// <summary>
    /// The source of the event log entries (the page wrote them before).
    /// </summary>
    private const string UsersLogSource = "YAF.Pages.Admin.UsersModel";

    /// <inheritdoc />
    public List<Group> GetListRoles(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return [.. this.GetRepository<Group>().List(boardId: admin.BoardId)];
    }

    /// <inheritdoc />
    public List<Rank> GetListRanks(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return [.. this.GetRepository<Rank>().GetByBoardId(admin.BoardId).OrderBy(r => r.SortOrder)];
    }

    /// <inheritdoc />
    public List<PagedUser> GetUsersPaged(IForumActor admin, UserListQuery query)
    {
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(query);

        DateTime? sinceDate = null;

        // default since option is "since last visit"
        var sinceValue = 0;

        // is any "since" option selected
        if (query.Since.IsSet())
        {
            // get selected value (sent by the client, a value that is not a number shows all users)
            sinceValue = int.TryParse(query.Since, NumberStyles.Integer, CultureInfo.InvariantCulture, out var since)
                             ? since
                             : 9999;

            sinceDate = sinceValue switch
            {
                > 0 => DateTime.UtcNow.AddDays(-Math.Min(sinceValue, 36500)),
                < 0 => DateTime.UtcNow.AddHours(Math.Max(sinceValue, -876000)),
                _ => null
            };
        }

        // we want to filter users since last visit
        if (sinceValue == 0)
        {
            sinceDate = query.LastVisit ?? DateTime.UtcNow;
        }

        // get users, eventually filter by groups or ranks
        return this.Get<IAspNetUsersHelper>().GetUsersPaged(
            admin.BoardId,
            query.PageIndex,
            query.PageSize,
            query.Name,
            query.Email,
            sinceDate,
            query.SuspendedOnly,
            query.GroupId == 0 ? null : query.GroupId,
            query.RankId == 0 ? null : query.RankId,
            includeNonApproved: true);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> DeleteUserAsync(IForumActor admin, int userId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // deleting yourself isn't an option
        if (admin.UserId == userId)
        {
            return DeleteError("MSG_SELF_DELETE");
        }

        var user = await this.Get<IAspNetUsersHelper>().GetBoardUserAsync(userId, admin.BoardId, true);

        // a user of another board or a user that was deleted already (the page was sent again)
        if (user is null)
        {
            return ServiceResult<string>.From(ServiceResult.NotFound());
        }

        if (user.Item1.UserFlags.IsGuest)
        {
            return DeleteError("MSG_DELETE_GUEST");
        }

        // admins are not deletable either
        if (user.Item4.IsAdmin > 0 || user.Item1.UserFlags.IsHostAdmin)
        {
            return DeleteError("MSG_DELETE_ADMIN");
        }

        await this.Get<IAspNetUsersHelper>().DeleteUserAsync(userId);

        return ServiceResult.Ok(user.Item1.DisplayOrUserName());
    }

    /// <inheritdoc />
    public async Task<BulkOutcome> BulkApproveAsync(IForumActor admin, IEnumerable<int> userIds)
    {
        var (users, skipped) = await this.GetSelectedUsersAsync(admin, userIds, false);
        var count = 0;

        foreach (var user in users.Where(u => !u.Item1.UserFlags.IsApproved))
        {
            if (await this.Get<IAspNetUsersHelper>().ApproveUserAsync(user.Item1.ID))
            {
                count++;
            }
        }

        return new BulkOutcome(count, skipped);
    }

    /// <inheritdoc />
    public async Task<BulkOutcome> BulkSuspendAsync(
        IForumActor admin,
        IEnumerable<int> userIds,
        int count,
        SuspendUnit unit,
        string reason)
    {
        var (users, skipped) = await this.GetSelectedUsersAsync(admin, userIds, true);

        // at most 100 years like the suspension of a user, a huge value would fail
        if (!Enum.IsDefined(unit))
        {
            unit = SuspendUnit.Days;
        }

        count = Math.Clamp(
            count,
            1,
            unit switch
            {
                SuspendUnit.Hours => 36500 * 24,
                SuspendUnit.Minutes => 36500 * 24 * 60,
                _ => 36500
            });

        var suspend = unit switch
        {
            SuspendUnit.Hours => DateTime.UtcNow.AddHours(count),
            SuspendUnit.Minutes => DateTime.UtcNow.AddMinutes(count),
            _ => DateTime.UtcNow.AddDays(count)
        };

        reason = reason?.Trim();

        foreach (var user in users.Select(u => u.Item1))
        {
            await this.GetRepository<User>().SuspendAsync(user.ID, suspend, reason, admin.UserId);

            await this.Get<IModerationLog>().AddAsync(
                admin,
                ModerationActionType.Suspend,
                user.ID,
                reason: reason,
                details: suspend.ToString("o", System.Globalization.CultureInfo.InvariantCulture));

            if (this.Get<BoardSettings>().LogUserSuspendedUnsuspended)
            {
                this.Get<ILogger<UserAdminService>>().Log(
                    admin.UserId,
                    UsersLogSource,
                    $"User {user.DisplayOrUserName()} was suspended by {admin.DisplayName} until: {suspend} (UTC)",
                    EventLogTypes.UserSuspended);
            }

            this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(user.ID));

            await this.Get<ISendNotification>().SendUserSuspensionNotificationAsync(
                this.Get<IDateTimeService>().GetUserDateTime(suspend, user.TimeZoneInfo),
                reason,
                user);
        }

        return new BulkOutcome(users.Count, skipped);
    }

    /// <inheritdoc />
    public async Task<BulkOutcome> BulkUnsuspendAsync(IForumActor admin, IEnumerable<int> userIds)
    {
        var (users, skipped) = await this.GetSelectedUsersAsync(admin, userIds, false);
        var count = 0;

        foreach (var user in users.Select(u => u.Item1).Where(u => u.Suspended.HasValue))
        {
            await this.GetRepository<User>().SuspendAsync(user.ID);

            await this.Get<IModerationLog>().AddAsync(admin, ModerationActionType.Unsuspend, user.ID);

            if (this.Get<BoardSettings>().LogUserSuspendedUnsuspended)
            {
                this.Get<ILogger<UserAdminService>>().Log(
                    admin.UserId,
                    UsersLogSource,
                    $"User {user.DisplayOrUserName()} was un-suspended by {admin.DisplayName}.",
                    EventLogTypes.UserUnsuspended);
            }

            this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(user.ID));

            await this.Get<ISendNotification>().SendUserSuspensionEndedNotificationAsync(user);

            count++;
        }

        return new BulkOutcome(count, skipped);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<BulkOutcome>> BulkSetRoleAsync(
        IForumActor admin,
        IEnumerable<int> userIds,
        int roleId,
        bool add)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only a role of the board (the id is sent by the client)
        var role = roleId > 0 ? await this.GetRepository<Group>().GetByIdAsync(roleId) : null;

        if (role is null || role.BoardID != admin.BoardId)
        {
            return ServiceResult<BulkOutcome>.From(ServiceResult.Fail("ADMIN_USERS", "BULK_NO_ROLE"));
        }

        var (users, skipped) = await this.GetSelectedUsersAsync(admin, userIds, false);
        var count = 0;

        foreach (var user in users)
        {
            var memberships = this.GetRepository<Group>().Member(admin.BoardId, user.Item1.ID)
                .Where(g => g.IsMember).ToList();
            var isMember = memberships.Exists(g => g.GroupID == role.ID);

            if (isMember == add)
            {
                // nothing to change
                continue;
            }

            if (!add && memberships.Count <= 1)
            {
                // a user keeps at least one role
                skipped++;
                continue;
            }

            this.GetRepository<UserGroup>().AddOrRemove(user.Item1.ID, role.ID, add);

            if (add)
            {
                if (!await this.Get<IAspNetUsersHelper>().IsUserInRoleAsync(user.Item2, role.Name))
                {
                    this.Get<IAspNetRolesHelper>().AddUserToRole(user.Item2, role.Name);
                }
            }
            else if (await this.Get<IAspNetUsersHelper>().IsUserInRoleAsync(user.Item2, role.Name))
            {
                await this.Get<IAspNetUsersHelper>().RemoveUserFromRoleAsync(user.Item2, role.Name);
            }

            await this.Get<IRaiseEventAsync>().RaiseAsync(new UpdateUserStyleEvent(user.Item1.ID));
            this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(user.Item1.ID));

            count++;
        }

        return ServiceResult.Ok(new BulkOutcome(count, skipped, role.Name));
    }

    /// <inheritdoc />
    public async Task<BulkOutcome> BulkDeleteAsync(IForumActor admin, IEnumerable<int> userIds)
    {
        var (users, skipped) = await this.GetSelectedUsersAsync(admin, userIds, true);
        var count = 0;

        foreach (var user in users)
        {
            if (await this.Get<IAspNetUsersHelper>().DeleteUserAsync(user.Item1.ID))
            {
                count++;
            }
        }

        return new BulkOutcome(count, skipped);
    }

    /// <inheritdoc />
    public async Task<int> LockInactiveAccountsAsync(IForumActor admin, int years)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // at least one year, 0 or a negative value would lock (almost) all users
        years = Math.Clamp(years, 1, 100);

        var lockedCount = await this.Get<IAspNetUsersHelper>().LockInactiveAccountsAsync(DateTime.UtcNow.AddYears(-years));

        this.Get<ILogger<UserAdminService>>().Log(
            admin.UserId,
            UsersLogSource,
            $"{lockedCount} inactive account(s) (no visit for more than {years} year(s)) were locked by {admin.DisplayName}",
            EventLogTypes.UserSuspended);

        return lockedCount;
    }

    /// <inheritdoc />
    public List<User> GetUsersForExport(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return [.. this.GetRepository<User>().GetByBoardId(admin.BoardId)];
    }

    /// <summary>
    /// A user that can not be deleted.
    /// </summary>
    /// <param name="tag">The text.</param>
    /// <returns>The failure.</returns>
    private static ServiceResult<string> DeleteError(string tag)
    {
        return ServiceResult<string>.From(ServiceResult.Fail(new ServiceError("ADMIN_USERS", tag, []), MessageTypes.danger));
    }

    /// <summary>
    /// Gets the selected users of the board without the own user, the guest and host admins.
    /// </summary>
    /// <param name="admin">The actor.</param>
    /// <param name="userIds">The selected users (sent by the client).</param>
    /// <param name="skipAdmins">Skip admins (and moderators when the actor is not an admin).</param>
    /// <returns>The users and the number of skipped users.</returns>
    private async Task<(List<Tuple<User, AspNetUsers, Rank, VAccess>> Users, int Skipped)> GetSelectedUsersAsync(
        IForumActor admin,
        IEnumerable<int> userIds,
        bool skipAdmins)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var users = new List<Tuple<User, AspNetUsers, Rank, VAccess>>();
        var skipped = 0;

        foreach (var id in (userIds ?? []).Distinct())
        {
            var user = id == admin.UserId
                           ? null
                           : await this.Get<IAspNetUsersHelper>().GetBoardUserAsync(id, admin.BoardId, true);

            if (user is null || user.Item1.UserFlags.IsGuest || user.Item1.UserFlags.IsHostAdmin
                || skipAdmins && (user.Item4.IsAdmin > 0 || !admin.IsAdmin && user.Item4.IsForumModerator > 0))
            {
                skipped++;
                continue;
            }

            users.Add(user);
        }

        return (users, skipped);
    }
}
