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

namespace YAF.Core.Data.OrmLite;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Core.Model;
using YAF.Types.Interfaces.Data.Stores;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The OrmLite implementation of <see cref="IExternalLinkStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteExternalLinkStore : IExternalLinkStore
{

    private static void Validate(ExternalLinkRef entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentException.ThrowIfNullOrWhiteSpace(entity.Extension);
        ArgumentException.ThrowIfNullOrWhiteSpace(entity.EntityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(entity.EntityKey);
    }

    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<ExternalLink> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteExternalLinkStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteExternalLinkStore(IRepository<ExternalLink> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public async Task AddAsync(int boardId, ExternalLinkRef entity, int? topicId, int? attachmentId)
    {
        Validate(entity);

        if (await repository.ExistsAsync(
                l => l.ExtensionName == entity.Extension && l.EntityType == entity.EntityType
                                                         && l.EntityKey == entity.EntityKey && l.TopicID == topicId
                                                         && l.AttachmentID == attachmentId))
        {
            return;
        }

        await repository.InsertAsync(
            new ExternalLink
                {
                    BoardID = boardId,
                    ExtensionName = entity.Extension,
                    EntityType = entity.EntityType,
                    EntityKey = entity.EntityKey,
                    TopicID = topicId,
                    AttachmentID = attachmentId,
                    Created = DateTime.UtcNow
                });
    }

    /// <inheritdoc />
    public async Task<List<ExternalLink>> ListAsync(ExternalLinkRef entity)
    {
        Validate(entity);

        var links = await repository.GetAsync(
                        l => l.ExtensionName == entity.Extension && l.EntityType == entity.EntityType
                                                                 && l.EntityKey == entity.EntityKey);

        return [.. links.OrderBy(l => l.ID)];
    }

    /// <inheritdoc />
    public async Task<List<ExternalLink>> RemoveTopicAsync(int topicId)
    {
        var links = await repository.GetAsync(l => l.TopicID == topicId);

        if (links.Count == 0)
        {
            return links;
        }

        await repository.DeleteAsync(l => l.TopicID == topicId && l.AttachmentID == null);
        await repository.UpdateOnlyAsync(() => new ExternalLink { TopicID = null }, l => l.TopicID == topicId);

        return links;
    }
}
