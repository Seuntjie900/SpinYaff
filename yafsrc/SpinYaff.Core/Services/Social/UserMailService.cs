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

namespace SpinYaff.Core.Services.Social;

using System;
using System.Threading.Tasks;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

using MimeKit;

using SpinYaff.Configuration;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Emails from one user to another (moved from the email page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class UserMailService : IUserMailService, IHaveServiceLocator
{
    private const string EmailTopicPage = "EMAILTOPIC";

    private const int MaxEmailsPerWindow = 5;

    private static readonly TimeSpan EmailWindow = TimeSpan.FromHours(1);

    /// <summary>
    /// Initializes a new instance of the <see cref="UserMailService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public UserMailService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    private BoardSettings BoardSettings => this.Get<BoardSettings>();

    /// <inheritdoc />
    public async Task<User> GetRecipientAsync(IForumActor actor, int userId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest || !this.BoardSettings.AllowEmailSending)
        {
            return null;
        }

        var user = await this.GetRepository<User>().GetByIdAsync(userId);

        if (user is null || user.ID == actor.UserId || user.BoardID != actor.BoardId || user.UserFlags.IsGuest
            || !user.UserFlags.IsApproved || user.UserFlags.IsDeleted)
        {
            return null;
        }

        if (actor.IsAdmin)
        {
            return user;
        }

        if (await this.GetRepository<IgnoreUser>().ExistsAsync(i => i.UserID == user.ID && i.IgnoredUserID == actor.UserId))
        {
            return null;
        }

        return !user.Block.BlockEmails || await this.GetRepository<Buddy>().ExistsAsync(
                   b => b.FromUserID == user.ID && b.ToUserID == actor.UserId && b.Approved)
                   ? user
                   : null;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SendToUserAsync(IForumActor actor, int userId, string subject, string body)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // the same checks as for the page, the user id is sent by the client
        if (await this.GetRecipientAsync(actor, userId) is null)
        {
            return ServiceResult.NotFound();
        }

        if (subject.IsNotSet())
        {
            return ServiceResult.Fail(EmailTopicPage, "NEED_SUBJECT");
        }

        if (body.IsNotSet())
        {
            return ServiceResult.Fail(EmailTopicPage, "NEED_MESSAGE");
        }

        // the forum must not be used to send many emails (spam)
        if (!SendLimitHelper.TryCount(
                this.Get<IMemoryCache>(),
                $"Email_{actor.UserId}",
                MaxEmailsPerWindow,
                EmailWindow))
        {
            return ServiceResult.Fail(EmailTopicPage, "TOO_MANY");
        }

        try
        {
            var users = this.Get<IAspNetUsersHelper>();

            var fromUser = await users.GetMembershipUserByIdAsync(actor.UserId);

            // get "to" user...
            var toUser = await users.GetMembershipUserByIdAsync(userId);

            // send it...
            await this.Get<IMailService>().SendAsync(
                new MailboxAddress(fromUser.UserName, fromUser.Email),
                new MailboxAddress(toUser.UserName.Trim(), toUser.Email.Trim()),
                new MailboxAddress(this.BoardSettings.Name, this.BoardSettings.ForumEmail),
                subject.Trim(),
                body.Trim());

            return ServiceResult.Ok();
        }
        catch (Exception x)
        {
            // the source of the entry is the page the code came from
            this.Get<ILogger<UserMailService>>().Log(actor.UserId, "YAF.Pages.EmailModel", x);

            return actor.IsAdmin
                       ? ServiceResult.FailText(x.Message)
                       : ServiceResult.Fail(new ServiceError("IM_EMAIL", "ERROR", []), MessageTypes.danger);
        }
    }
}
