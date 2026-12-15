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

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The mail queue of all boards for the host admins (moved from the Mail Queue page of upstream YAF.NET 0701c78899).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class MailQueueAdminService : IMailQueueAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MailQueueAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public MailQueueAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<MailQueueOverview> GetOverviewAsync(IForumActor admin, int status, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (!admin.IsHostAdmin)
        {
            return null;
        }

        var repository = this.GetRepository<MailQueue>();

        var counts = new Dictionary<MailQueueStatus, int>();

        foreach (var state in Enum.GetValues<MailQueueStatus>())
        {
            var value = (int)state;
            counts[state] = (int)await repository.CountAsync(m => m.Status == value);
        }

        if (!Enum.IsDefined(typeof(MailQueueStatus), status))
        {
            status = -1;
        }

        var shown = status;

        var total = shown == -1 ? counts.Values.Sum() : counts[(MailQueueStatus)shown];

        var mails = shown == -1
                        ? await repository.GetPagedAsync(_ => true, pageIndex, pageSize)
                        : await repository.GetPagedAsync(m => m.Status == shown, pageIndex, pageSize);

        var maxMailsPerHour = this.Get<MailConfiguration>().MaxMailsPerHour;

        var sentLastHour = maxMailsPerHour > 0
                               ? (int)await repository.CountSentSinceAsync(DateTime.UtcNow.AddHours(-1))
                               : 0;

        return new MailQueueOverview(
            status,
            mails,
            total,
            counts,
            this.Get<IMailSender>().PausedUntil?.UtcDateTime,
            maxMailsPerHour,
            sentLastHour);
    }

    /// <inheritdoc />
    public async Task<int> RetryAsync(IForumActor admin, int? id)
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (!admin.IsHostAdmin)
        {
            return 0;
        }

        var count = await this.GetRepository<MailQueue>().RetryNowAsync(id.HasValue ? [id.Value] : null, DateTime.UtcNow);

        if (count > 0)
        {
            this.Get<IMailQueueProcessor>().Wake();
        }

        return count;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(IForumActor admin, int id)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return admin.IsHostAdmin && await this.GetRepository<MailQueue>().DeleteByIdAsync(id);
    }

    /// <inheritdoc />
    public Task<int> DeleteFailedAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return admin.IsHostAdmin
                   ? this.GetRepository<MailQueue>().DeleteAsync(m => m.Status == (int)MailQueueStatus.Failed)
                   : Task.FromResult(0);
    }

    /// <inheritdoc />
    public async Task<(int FailedMails, DateTime? PausedUntil)> GetWarningsAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // the mail queue (the mails of all boards) is a host page
        if (!admin.IsHostAdmin)
        {
            return (0, null);
        }

        var failed = (int)await this.GetRepository<MailQueue>().CountAsync(m => m.Status == (int)MailQueueStatus.Failed);

        return (failed, this.Get<IMailSender>().PausedUntil?.UtcDateTime);
    }
}
