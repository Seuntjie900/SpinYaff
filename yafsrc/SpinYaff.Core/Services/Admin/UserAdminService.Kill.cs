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
using SpinYaff.Core.Services.CheckForSpam;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The attachments of a user and the deletion of a spammer (moved from the UsersAttachments and UsersKill tabs).
/// </summary>
internal partial class UserAdminService
{
    /// <summary>
    /// The encoder of the names in the ban reasons (like the html encoding of the pages).
    /// </summary>
    private readonly UnicodeEncoder unicodeEncoder = new();

    /// <inheritdoc />
    public List<Attachment> GetAttachments(IForumActor admin, int userId, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // without the file data (attachments stored in the database: the files of the whole page were loaded)
        return admin.IsAdmin ? this.GetRepository<Attachment>().GetByUserPaged(userId, pageIndex, pageSize) : [];
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> DeleteAttachmentsAsync(
        IForumActor admin,
        int userId,
        IEnumerable<int> attachmentIds)
    {
        ArgumentNullException.ThrowIfNull(attachmentIds);

        var opened = this.CheckOpened(admin, userId, out _);

        if (opened is not null)
        {
            return ServiceResult<int>.From(opened);
        }

        var ids = attachmentIds.ToList();

        // only attachments of the edited user (the ids are sent by the client), the files are deleted too
        var userAttachments = await this.GetRepository<Attachment>().GetAsync(a => ids.Contains(a.ID) && a.UserID == userId);

        userAttachments.ForEach(a => this.GetRepository<Attachment>().Delete(a.ID));

        return ServiceResult.Ok(userAttachments.Count);
    }

    /// <inheritdoc />
    public (int PostCount, List<string> IpAddresses) GetPostsAndAddresses(IForumActor admin, int userId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (!admin.IsAdmin)
        {
            return (0, []);
        }

        var user = this.GetRepository<User>().GetById(userId);
        var posts = this.GetRepository<Message>().GetAllUserMessages(userId).ToList();

        return (posts.Count, IpAddresses(posts, user));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> KillAsync(IForumActor admin, int userId, KillUserCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var opened = this.CheckOpened(admin, userId, out var user);

        if (opened is not null)
        {
            return ServiceResult<bool>.From(opened);
        }

        // the checks come first, the bans and the deleted posts can not be undone
        string notAllowed = null;

        if (admin.UserId == user.Item1.ID)
        {
            // deleting or suspending yourself isn't an option
            notAllowed = "MSG_SELF_DELETE";
        }
        else if (user.Item1.UserFlags.IsGuest)
        {
            notAllowed = "MSG_DELETE_GUEST";
        }
        else if (user.Item1.UserFlags.IsHostAdmin || user.Item4.IsAdmin > 0)
        {
            // admins are not deletable either
            notAllowed = "MSG_DELETE_ADMIN";
        }

        if (notAllowed != null)
        {
            return ServiceResult<bool>.From(
                ServiceResult.Fail(new ServiceError("ADMIN_USERS", notAllowed, []), MessageTypes.danger));
        }

        var posts = this.GetRepository<Message>().GetAllUserMessages(userId).ToList();
        var ipAddresses = IpAddresses(posts, user.Item1);

        // Ban User Email? (the mask only matches this address, a ban mask is a regular expression)
        if (command.BanEmail && ValidationHelper.ExactBanMask(user.Item1.Email) is { } emailMask)
        {
            this.GetRepository<BannedEmail>().Save(null, emailMask, $"Email was reported by: {admin.DisplayName}");
        }

        // Ban User IP?
        if (command.BanIps && ipAddresses.Count != 0)
        {
            this.BanUserIps(admin, user.Item1, ipAddresses);
        }

        // Ban User Name? (the mask only matches this name, not every name that contains it)
        if (command.BanName && ValidationHelper.ExactBanMask(user.Item1.Name) is { } nameMask)
        {
            this.GetRepository<BannedName>().Save(null, nameMask, $"Name was reported by: {admin.DisplayName}");
        }

        // delete posts...
        foreach (var x in posts.Distinct())
        {
            await this.GetRepository<Message>().DeleteAsync(x.Topic.ForumID, x.Topic.ID, x, true, string.Empty, true, true);
        }

        // if the report fails the user is suspended or deleted anyway, the posts are already deleted
        var reportFailed = command.ReportUser && this.Get<BoardSettings>().StopForumSpamApiKey.IsSet() && ipAddresses.Count != 0
                           && !await this.ReportUserAsync(admin, user.Item1, ipAddresses.FirstOrDefault());

        var deleted = false;

        switch (command.Action)
        {
            case KillUserAction.Delete:
                if (user.Item1.ID > 0)
                {
                    // all is good, user can be deleted
                    await this.Get<IAspNetUsersHelper>().DeleteUserAsync(userId);

                    deleted = true;
                }

                break;
            case KillUserAction.Suspend:
                if (userId > 0)
                {
                    await this.GetRepository<User>().SuspendAsync(
                        userId,
                        DateTime.UtcNow.AddYears(5),
                        suspendBy: admin.UserId);

                    // the cached data of the user (otherwise the suspension works only after the cache expires)
                    this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
                }

                break;
        }

        return reportFailed
                   ? ServiceResult<bool>.From(
                       ServiceResult.Fail(new ServiceError("ADMIN_EDITUSER", "BOT_REPORTED_FAILED", []), MessageTypes.danger))
                   : ServiceResult.Ok(deleted);
    }

    /// <summary>
    /// The addresses of the posts of a user, otherwise the address of the user.
    /// </summary>
    /// <param name="posts">The posts.</param>
    /// <param name="user">The user.</param>
    /// <returns>The addresses.</returns>
    private static List<string> IpAddresses(List<Message> posts, User user)
    {
        // a post can have no address (e.g. an imported post)
        var list = posts.Select(m => m.IP).Where(ip => ip.IsSet()).OrderBy(x => x).Distinct().ToList();

        if (list.Count.Equals(0) && user is not null && user.IP.IsSet())
        {
            list.Add(user.IP);
        }

        return list;
    }

    /// <summary>
    /// Reports a user to StopForumSpam.com.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="user">The user.</param>
    /// <param name="ip">The address of the user.</param>
    /// <returns>False when the report failed (the API key is refused or the service can't be reached).</returns>
    private async Task<bool> ReportUserAsync(IForumActor admin, User user, string ip)
    {
        try
        {
            var stopForumSpam = new StopForumSpam();

            if (await stopForumSpam.ReportUserAsBotAsync(ip, user.Email, user.Name).ConfigureAwait(false))
            {
                this.GetRepository<Registry>().IncrementReportedSpammers();

                this.Get<ILogger<UserAdminService>>().Log(
                    admin.UserId,
                    "User Reported to StopForumSpam.com",
                    $"User (Name:{user.Name}/ID:{user.ID}/IP:{ip}/Email:{user.Email}) Reported to StopForumSpam.com by {admin.DisplayName}",
                    EventLogTypes.SpamBotReported);

                return true;
            }

            // the reason why the report is refused is logged by the service
            return false;
        }
        catch (Exception exception)
        {
            this.Get<ILogger<UserAdminService>>().Log(
                admin.UserId,
                $"User (Name:{user.Name}/ID:{user.ID}) Report to StopForumSpam.com Failed",
                exception);

            return false;
        }
    }

    /// <summary>
    /// Bans the addresses of a user (not the ones that are banned and not the own address of the admin).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="user">The user.</param>
    /// <param name="ipAddresses">The addresses.</param>
    private void BanUserIps(IForumActor admin, User user, List<string> ipAddresses)
    {
        var allIps = this.GetRepository<BannedIP>().Get(x => x.BoardID == admin.BoardId).Select(x => x.Mask).ToList();

        // ban user ips...
        var name = user.DisplayOrUserName();

        // not the own address of the admin (e.g. a user of the same network), the admin would lock himself out
        var ownIp = admin.IpAddress;

        ipAddresses.Except(allIps).Where(i => i.IsSet() && i != ownIp).ForEach(
            ip =>
            {
                // the text of the page ADMIN_EDITUSER (the reason was the text of the tag ADMIN_EDITUSER), it is a
                // text without the link (the list shows the reason encoded, the user is deleted) that fits into the column
                var linkUserBan = System.Net.WebUtility.HtmlDecode(
                    HtmlTagHelper.StripHtml(
                        string.Format(
                            this.Get<ILocalization>().GetText("ADMIN_EDITUSER", "LINK_USER_BAN"),
                            user.ID,
                            this.Get<ILinkBuilder>().GetUserProfileLink(user.ID, name),
                            this.unicodeEncoder.XSSEncode(name)))).Truncate(128);

                this.GetRepository<BannedIP>().Save(null, ip, linkUserBan, admin.UserId);
            });
    }

    /// <inheritdoc />
    public async Task<int> CountAttachmentsAsync(IForumActor admin, int userId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return admin.IsAdmin
                   ? (await this.GetRepository<Attachment>().CountAsync(a => a.UserID == userId)).ToType<int>()
                   : 0;
    }
}
