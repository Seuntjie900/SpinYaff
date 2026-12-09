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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The EF implementation of <see cref="IMessageReportedStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfMessageReportedStore(IRepository<MessageReported> repository, IYafDbContextFactory factory) : IMessageReportedStore
{
    /// <inheritdoc />
    public async Task<List<ReportedMessage>> ListReportedAsync(int forumId)
    {
        await using var context = factory.CreateDbContext();

        return await (from a in context.Set<MessageReported>()
                      join m in context.Set<Message>() on a.ID equals m.ID
                      join t in context.Set<Topic>() on m.TopicID equals t.ID
                      join u in context.Set<User>() on m.UserID equals u.ID
                      where t.ForumID == forumId && (m.Flags & 8) != 8 && (t.Flags & 8) != 8 && (m.Flags & 128) == 128
                      select new ReportedMessage
                      {
                          MessageID = a.ID,
                          Message = a.Message,
                          ResolvedBy = a.ResolvedBy,
                          ResolvedDate = a.ResolvedDate,
                          Resolved = a.Resolved,
                          OriginalMessage = m.MessageText,
                          Flags = m.Flags,
                          IsModeratorChanged = m.IsModeratorChanged,
                          UserName = m.UserName ?? u.Name,
                          UserDisplayName = m.UserDisplayName ?? u.DisplayName,
                          UserID = m.UserID,
                          Suspended = u.Suspended,
                          UserStyle = u.UserStyle,
                          Posted = m.Posted,
                          TopicID = m.TopicID,
                          TopicName = t.TopicName,
                          NumberOfReports = context.Set<MessageReportedAudit>().Count(x => x.MessageID == a.ID)
                      }).ToListAsync();
    }

    /// <inheritdoc />
    public async Task ReportAsync(Message message, int userId, DateTime reportedDateTime, string reportText)
    {
        reportText ??= string.Empty;

        if (!await repository.ExistsAsync(m => m.ID == message.ID))
        {
            try
            {
                await repository.InsertAsync(new MessageReported { ID = message.ID, Message = message.MessageText });
            }
            catch (Exception)
            {
                // Only swallow this if a concurrent report of the same (previously un-reported)
                // message already inserted the row between the check above and this insert --
                // otherwise this is a genuine failure and must propagate.
                if (!await repository.ExistsAsync(m => m.ID == message.ID))
                {
                    throw;
                }
            }
        }

        var reportAudit = await BoardContext.Current.GetRepository<MessageReportedAudit>()
            .GetSingleAsync(m => m.MessageID == message.ID && m.UserID == userId);

        if (reportAudit == null)
        {
            await BoardContext.Current.GetRepository<MessageReportedAudit>().InsertAsync(
                new MessageReportedAudit
                {
                    MessageID = message.ID,
                    UserID = userId,
                    ReportedNumber = 1,
                    Reported = reportedDateTime,
                    ReportText = $"{DateTime.UtcNow.ToString(CultureInfo.InvariantCulture)}??{reportText}"
                });
        }
        else
        {
            await BoardContext.Current.GetRepository<MessageReportedAudit>().UpdateOnlyAsync(
                () => new MessageReportedAudit
                {
                    ReportedNumber = reportAudit.ReportedNumber < 2147483647 ? reportAudit.ReportedNumber + 1 : reportAudit.ReportedNumber,
                    Reported = reportedDateTime,
                    ReportText = $"{reportAudit.ReportText}|{DateTime.UtcNow.ToString(CultureInfo.InvariantCulture)}??{reportText}"
                },
                m => m.MessageID == message.ID && m.UserID == userId);
        }

        var flags = message.MessageFlags;

        flags.IsReported = true;

        await BoardContext.Current.GetRepository<Message>().UpdateFlagsAsync(message.ID, flags.BitValue);
    }

    /// <inheritdoc />
    public Task ReportCopyOverAsync(Message message)
    {
        return repository.UpdateOnlyAsync(() => new MessageReported { Message = message.MessageText }, m => m.ID == message.ID);
    }
}
