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

namespace SpinYaff.Core.Services.Moderation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The canned replies of the moderators (upstream YAF.NET 067b7de12a).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class CannedReplyService : ICannedReplyService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CannedReplyService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public CannedReplyService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public bool CanUse(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return !actor.IsGuest && (actor.IsAdmin || actor.IsModeratorInAnyForum);
    }

    /// <inheritdoc />
    public async Task<List<CannedReply>> GetRepliesAsync(IForumActor actor)
    {
        if (!this.CanUse(actor))
        {
            return [];
        }

        var boardId = actor.BoardId;

        var list = await this.GetRepository<CannedReply>().GetAsync(c => c.BoardID == boardId);

        return [.. list.OrderBy(c => c.Title, StringComparer.CurrentCultureIgnoreCase).ThenBy(c => c.ID)];
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SaveAsync(IForumActor actor, int? id, string title, string text)
    {
        if (!this.CanUse(actor))
        {
            return ServiceResult.AccessDenied();
        }

        title = title?.Trim();
        text = text?.Trim();

        if (title.IsNotSet() || text.IsNotSet())
        {
            return ServiceResult.Fail("CANNED_REPLIES", "MISSING");
        }

        title = title.Length > 100 ? title[..100] : title;
        text = text.Length > 4000 ? text[..4000] : text;

        var boardId = actor.BoardId;
        var repository = this.GetRepository<CannedReply>();

        if (id is { } replyId)
        {
            var reply = await repository.GetByIdAsync(replyId);

            if (reply is null || reply.BoardID != boardId)
            {
                return ServiceResult.NotFound();
            }

            await repository.UpdateOnlyAsync(() => new CannedReply { Title = title, Text = text }, c => c.ID == replyId);

            return ServiceResult.Ok();
        }

        if (await repository.CountAsync(c => c.BoardID == boardId) >= ICannedReplyService.MaxCount)
        {
            return ServiceResult.Fail("CANNED_REPLIES", "TOO_MANY", ICannedReplyService.MaxCount);
        }

        await repository.InsertAsync(new CannedReply { BoardID = boardId, Title = title, Text = text });

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAsync(IForumActor actor, int id)
    {
        if (!this.CanUse(actor))
        {
            return ServiceResult.AccessDenied();
        }

        var boardId = actor.BoardId;

        return await this.GetRepository<CannedReply>().DeleteAsync(c => c.ID == id && c.BoardID == boardId) > 0
                   ? ServiceResult.Ok()
                   : ServiceResult.NotFound();
    }
}
