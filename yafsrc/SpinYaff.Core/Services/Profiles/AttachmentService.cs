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

namespace SpinYaff.Core.Services.Profiles;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The attachments (moved from the attachments page of the profile).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class AttachmentService : IAttachmentService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AttachmentService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public AttachmentService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<(List<Attachment> Attachments, int Count, Dictionary<int, List<(int MessageId, int TopicId, string TopicName)>> Usages)>
        GetUserAttachmentsAsync(IForumActor actor, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var repository = this.GetRepository<Attachment>();

        var list = await repository.GetPagedAsync(a => a.UserID == actor.UserId, pageIndex, pageSize);

        var count = (int)await repository.CountAsync(a => a.UserID == actor.UserId);

        // the posts that show the attachments (a deleted attachment is missing in these posts)
        var usages = repository.GetUsages([.. list.Select(x => x.ID)]);

        return (list, count, usages);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> DeleteOwnAsync(IForumActor actor, IEnumerable<int> attachmentIds)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(attachmentIds);

        var ids = attachmentIds.ToList();

        // only own attachments (the ids are sent by the client), the files are deleted too
        var ownAttachments = await this.GetRepository<Attachment>().GetAsync(a => ids.Contains(a.ID) && a.UserID == actor.UserId);

        ownAttachments.ForEach(a => this.GetRepository<Attachment>().Delete(a.ID));

        return ServiceResult.Ok(ownAttachments.Count);
    }

    /// <inheritdoc />
    public (List<Tuple<User, Attachment>> Attachments, int Count, Dictionary<int, List<(int MessageId, int TopicId, string TopicName)>> Usages)
        GetBoardAttachments(IForumActor admin, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var list = this.GetRepository<Attachment>().GetByBoardPaged(out var count, admin.BoardId, pageIndex, pageSize);

        // the posts with the attachments (the search index found the number in any post, and only after an update)
        return (list, count, this.GetRepository<Attachment>().GetUsages([.. list.Select(x => x.Item2.ID)]));
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(IForumActor admin, int attachmentId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only attachments of users of the board
        var attachment = await this.GetRepository<Attachment>().GetByIdAsync(attachmentId);

        if (attachment is null
            || !await this.GetRepository<User>().ExistsAsync(u => u.ID == attachment.UserID && u.BoardID == admin.BoardId))
        {
            return false;
        }

        // the file is deleted too
        this.GetRepository<Attachment>().Delete(attachmentId);

        return true;
    }

    /// <inheritdoc />
    public int Save(IForumActor actor, string fileName, int bytes, string contentType, byte[] fileData = null)
    {
        return this.GetRepository<Attachment>().Save(actor.UserId, fileName, bytes, contentType, fileData);
    }

    /// <inheritdoc />
    public List<Attachment> GetOwnPaged(IForumActor actor, int pageIndex, int pageSize)
    {
        var userId = actor.UserId;

        // without the file data (attachments stored in the database: the files of the whole page were loaded)
        return this.GetRepository<Attachment>().GetByUserPaged(userId, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public int CountOwn(IForumActor actor)
    {
        var userId = actor.UserId;

        return this.GetRepository<Attachment>().Count(a => a.UserID == userId).ToType<int>();
    }

    /// <inheritdoc />
    public List<Attachment> GetOwn(IForumActor actor, List<int> attachmentIds)
    {
        var userId = actor.UserId;

        return [.. this.GetRepository<Attachment>().Get(a => attachmentIds.Contains(a.ID) && a.UserID == userId)];
    }

    /// <inheritdoc />
    public Task<Attachment> GetAsync(int attachmentId)
    {
        return this.GetRepository<Attachment>().GetByIdAsync(attachmentId);
    }

    /// <inheritdoc />
    public Task IncrementDownloadAsync(int attachmentId)
    {
        return this.GetRepository<Attachment>().IncrementDownloadCounterAsync(attachmentId);
    }
}
