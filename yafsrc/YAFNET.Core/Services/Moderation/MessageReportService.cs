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

namespace YAF.Core.Services.Moderation;

using System;
using System.Threading.Tasks;

using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// Reporting posts to the moderators.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
public class MessageReportService : IMessageReportService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MessageReportService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public MessageReportService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<ServiceResult> ReportAsync(IForumActor actor, int messageId, string reportText)
    {
        ArgumentNullException.ThrowIfNull(actor);

        reportText ??= string.Empty;

        var boardSettings = this.Get<BoardSettings>();

        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);

        if (message is null)
        {
            return ServiceResult.NotFound();
        }

        var topic = await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);

        if (topic is null)
        {
            return ServiceResult.NotFound();
        }

        // the forum must be readable, deleted and not approved posts (of others) only for moderators
        // (the same rights the page load reads from ActiveAccess, part 20-02 moves this into IForumAccessService)
        var access = await this.GetRepository<VAccess>()
                         .GetAsync(v => v.UserID == actor.UserId && v.ForumID == topic.ForumID);

        var readAccess = access.Exists(v => v.ReadAccess > 0);
        var moderatorAccess = access.Exists(v => v.ModeratorAccess > 0);

        if (!readAccess || !MessageAccessHelper.CanViewMessage(message, actor.UserId, moderatorAccess))
        {
            return ServiceResult.NotFound();
        }

        if (!actor.HasViewPermission((ViewPermissions)boardSettings.ReportPostPermissions))
        {
            return ServiceResult.AccessDenied();
        }

        if (reportText.Length > boardSettings.MaxReportPostChars)
        {
            return ServiceResult.Fail(
                new ServiceError("REPORTPOST", "REPORTTEXT_TOOLONG", [boardSettings.MaxReportPostChars], "Report"),
                MessageTypes.danger);
        }

        // the moderators are notified once per user and post (reporting again only counts the report)
        var reportedBefore = await this.GetRepository<MessageReportedAudit>().ExistsAsync(
                                 a => a.MessageID == message.ID && a.UserID == actor.UserId);

        // Save the reported message
        await this.GetRepository<MessageReported>().ReportAsync(message, actor.UserId, DateTime.UtcNow, reportText);

        // Send Notification to Mods about the Reported Post.
        if (boardSettings.EmailModeratorsOnReportedPost && !reportedBefore)
        {
            await this.Get<ISendNotification>().ToModeratorsThatMessageWasReportedAsync(
                topic.ForumID,
                message.ID,
                actor.UserId,
                reportText);
        }

        return ServiceResult.Ok();
    }
}
