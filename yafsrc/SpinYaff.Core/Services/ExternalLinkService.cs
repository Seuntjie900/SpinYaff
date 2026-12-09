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

namespace SpinYaff.Core.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The links of the entities of extensions to the topics and attachments of the current board.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ExternalLinkService(IServiceLocator serviceLocator) : IExternalLinkService, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    private int BoardId => this.Get<IHaveBoardID>().BoardID;

    /// <inheritdoc />
    public Task LinkTopicAsync(ExternalLinkRef entity, int topicId)
    {
        return this.GetRepository<ExternalLink>().AddAsync(this.BoardId, entity, topicId, null);
    }

    /// <inheritdoc />
    public async Task<int?> GetTopicIdAsync(ExternalLinkRef entity)
    {
        var links = await this.GetRepository<ExternalLink>().ListAsync(entity);

        return links.Where(l => l.BoardID == this.BoardId).Select(l => l.TopicID).FirstOrDefault(t => t.HasValue);
    }

    /// <inheritdoc />
    public async Task<ExternalLink> GetByTopicAsync(int topicId)
    {
        var links = await this.GetRepository<ExternalLink>().GetAsync(l => l.TopicID == topicId);

        return links.OrderBy(l => l.ID).FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<ExternalBacklink> GetBacklinkAsync(int topicId)
    {
        var links = await this.GetRepository<ExternalLink>().GetAsync(l => l.TopicID == topicId);

        if (links.Count == 0)
        {
            return null;
        }

        var renderers = this.Get<IEnumerable<IExternalLinkRenderer>>().ToList();

        foreach (var link in links.OrderBy(l => l.ID))
        {
            var renderer = renderers.Find(r => r.CanRender(link));

            if (renderer is null)
            {
                continue;
            }

            var backlink = await renderer.GetBacklinkAsync(link);

            if (backlink is not null)
            {
                return backlink;
            }
        }

        return null;
    }

    /// <inheritdoc />
    public Task LinkAttachmentAsync(ExternalLinkRef entity, int attachmentId)
    {
        return this.GetRepository<ExternalLink>().AddAsync(this.BoardId, entity, null, attachmentId);
    }

    /// <inheritdoc />
    public async Task<List<int>> GetAttachmentIdsAsync(ExternalLinkRef entity)
    {
        var links = await this.GetRepository<ExternalLink>().ListAsync(entity);

        return [.. links.Where(l => l.BoardID == this.BoardId && l.AttachmentID.HasValue).Select(l => l.AttachmentID.Value)];
    }

    /// <inheritdoc />
    public async Task<int> UnlinkAsync(ExternalLinkRef entity, int? topicId = null)
    {
        var links = await this.GetRepository<ExternalLink>().ListAsync(entity);
        var ids = links.Where(l => l.BoardID == this.BoardId && (topicId is null || l.TopicID == topicId)).Select(l => l.ID)
            .ToList();

        if (ids.Count == 0)
        {
            return 0;
        }

        await this.GetRepository<ExternalLink>().DeleteByIdsAsync(ids);

        return ids.Count;
    }
}
