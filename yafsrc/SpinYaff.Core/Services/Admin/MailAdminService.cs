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

using MimeKit;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The mails of the admins to the members of a role (moved from the Mail page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class MailAdminService : IMailAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MailAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public MailAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public List<(int Id, string Name, int Recipients)> GetRoles(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var groups = this.GetRepository<Group>().List(boardId: admin.BoardId).Where(g => !g.GroupFlags.IsGuest).ToList();

        var counts = this.GetRepository<User>().GroupEmailCounts(admin.BoardId);

        return [.. groups.Select(g => (g.ID, g.Name, counts.GetValueOrDefault(g.ID)))];
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> SendToRoleAsync(IForumActor admin, int groupId, string subject, string body)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only groups of the board
        if (!await this.GetRepository<Group>().ExistsAsync(g => g.ID == groupId && g.BoardID == admin.BoardId))
        {
            return ServiceResult<int>.From(ServiceResult.AccessDenied());
        }

        var emails = await this.GetRepository<User>().GroupEmailsAsync(groupId);

        var settings = this.Get<BoardSettings>();

        var from = new MailboxAddress(settings.Name, settings.ForumEmail);

        var mails = emails.Select(
            email =>
            {
                var mail = new MimeMessage();

                mail.Populate(from, new MailboxAddress(email, email), from, subject, body, null);

                return mail;
            }).ToList();

        // nobody to send to (it was reported as "Mails queued.")
        if (mails.Count == 0)
        {
            return ServiceResult<int>.From(ServiceResult.Fail("ADMIN_MAIL", "MSG_NO_RECIPIENTS"));
        }

        // all mails in one connection: a refused mail does not stop the other mails
        try
        {
            await this.Get<IMailService>().SendAllAsync(mails);
        }
        catch (Exception x)
        {
            this.Get<ILogger<MailAdminService>>().Error(x, x.Message);

            return ServiceResult<int>.From(ServiceResult.FailText(x.Message));
        }

        return ServiceResult.Ok(mails.Count);
    }
}
