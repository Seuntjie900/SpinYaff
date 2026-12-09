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

/// <summary>
/// The values of the info tab of the user editor.
/// </summary>
/// <param name="IsHostAdmin">The host admin flag (only a host admin changes it).</param>
/// <param name="IsExcludedFromActiveUsers">The user is not shown in the active users.</param>
/// <param name="Moderated">The posts of the user are moderated.</param>
/// <param name="RankId">The rank (a rank of the board, otherwise the rank is kept).</param>
public record UpdateUserInfoCommand(bool IsHostAdmin, bool IsExcludedFromActiveUsers, bool Moderated, int RankId);

/// <summary>
/// How the points of a user are changed.
/// </summary>
public enum PointsOperation
{
    /// <summary>
    /// Adds the points.
    /// </summary>
    Add,

    /// <summary>
    /// Removes the points.
    /// </summary>
    Remove,

    /// <summary>
    /// Sets the points.
    /// </summary>
    Set
}

/// <summary>
/// The unit of a suspension.
/// </summary>
public enum SuspendUnit
{
    /// <summary>
    /// Days.
    /// </summary>
    Days = 1,

    /// <summary>
    /// Hours.
    /// </summary>
    Hours = 2,

    /// <summary>
    /// Minutes.
    /// </summary>
    Minutes = 3
}

/// <summary>
/// What happens to the account of a user deleted as a spammer.
/// </summary>
public enum KillUserAction
{
    /// <summary>
    /// Only the posts are deleted (and the bans).
    /// </summary>
    None,

    /// <summary>
    /// The account is deleted.
    /// </summary>
    Delete,

    /// <summary>
    /// The account is suspended for five years.
    /// </summary>
    Suspend
}

/// <summary>
/// The options of the "kill" tab of the user editor: the posts of the user are deleted.
/// </summary>
/// <param name="BanEmail">Bans the email address.</param>
/// <param name="BanIps">Bans the addresses of the posts (not the own address of the admin).</param>
/// <param name="BanName">Bans the name.</param>
/// <param name="ReportUser">Reports the user to StopForumSpam.com (with the API key of the board).</param>
/// <param name="Action">Deletes or suspends the account.</param>
public record KillUserCommand(bool BanEmail, bool BanIps, bool BanName, bool ReportUser, KillUserAction Action);

/// <summary>
/// The values of the settings tab of the user editor (the options turned off by the board keep the values of the user).
/// </summary>
/// <param name="Email">The email address (changed with the setting of the board).</param>
/// <param name="TimeZone">The time zone.</param>
/// <param name="Theme">The theme.</param>
/// <param name="Language">The culture.</param>
/// <param name="HideMe">The user is hidden in the active users.</param>
/// <param name="Activity">The user gets activity notifications.</param>
/// <param name="AchievementPopup">The user sees the achievement popup.</param>
/// <param name="PageSize">The page size.</param>
public record AdminUserSettingsCommand(
    string Email,
    string TimeZone,
    string Theme,
    string Language,
    bool HideMe,
    bool Activity,
    bool AchievementPopup,
    int PageSize);

/// <summary>
/// The filter of the user list of the admins.
/// </summary>
/// <param name="Name">A part of the name.</param>
/// <param name="Email">A part of the email address.</param>
/// <param name="Since">The "since" option: days back (positive), hours back (negative), 0 for the last visit,
/// 9999 (or a value that is not a number) for all users.</param>
/// <param name="LastVisit">The last visit of the admin (the "since" option 0).</param>
/// <param name="SuspendedOnly">Only suspended users.</param>
/// <param name="GroupId">The role (0 for all).</param>
/// <param name="RankId">The rank (0 for all).</param>
/// <param name="PageIndex">The page index.</param>
/// <param name="PageSize">The page size.</param>
public record UserListQuery(
    string Name,
    string Email,
    string Since,
    DateTime? LastVisit,
    bool SuspendedOnly,
    int GroupId,
    int RankId,
    int PageIndex,
    int PageSize);

/// <summary>
/// The result of a bulk action of the user list.
/// </summary>
/// <param name="Count">The number of changed users.</param>
/// <param name="Skipped">The number of skipped users (the own user, the guest, host admins, users of other boards
/// and, depending on the action, admins and moderators).</param>
/// <param name="RoleName">The name of the role (the role actions).</param>
public record BulkOutcome(int Count, int Skipped, string RoleName = null);
