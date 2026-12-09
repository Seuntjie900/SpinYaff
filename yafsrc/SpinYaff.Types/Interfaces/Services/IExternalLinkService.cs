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

namespace SpinYaff.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The links of the entities of extensions to the topics and attachments of the forum (of the current board).
/// </summary>
public interface IExternalLinkService
{
    /// <summary>
    /// Links an entity to a topic (nothing happens when the link exists).
    /// </summary>
    /// <param name="entity">The entity.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task LinkTopicAsync(ExternalLinkRef entity, int topicId);

    /// <summary>
    /// Gets the topic of an entity (the first linked topic).
    /// </summary>
    /// <param name="entity">The entity.</param>
    /// <returns>The topic id, or null.</returns>
    Task<int?> GetTopicIdAsync(ExternalLinkRef entity);

    /// <summary>
    /// Gets the link of a topic (the first one), for the backlink of the topic.
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>The link, or null.</returns>
    Task<ExternalLink> GetByTopicAsync(int topicId);

    /// <summary>
    /// Gets the backlink of a topic: the text and the url of a renderer (<see cref="IExternalLinkRenderer"/>) that
    /// accepts the link of the topic.
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>The backlink, or null when the topic has no link or no renderer accepts it.</returns>
    Task<ExternalBacklink> GetBacklinkAsync(int topicId);

    /// <summary>
    /// Links an entity to an attachment (an attachment that belongs to the entity, not to a message). The
    /// attachment keeps <c>MessageID = 0</c>.
    /// </summary>
    /// <param name="entity">The entity.</param>
    /// <param name="attachmentId">The attachment.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task LinkAttachmentAsync(ExternalLinkRef entity, int attachmentId);

    /// <summary>
    /// Gets the attachments of an entity.
    /// </summary>
    /// <param name="entity">The entity.</param>
    /// <returns>The attachment ids.</returns>
    Task<List<int>> GetAttachmentIdsAsync(ExternalLinkRef entity);

    /// <summary>
    /// Removes the links of an entity (the topics and attachments stay).
    /// </summary>
    /// <param name="entity">The entity.</param>
    /// <param name="topicId">Only the link to this topic, all links when null.</param>
    /// <returns>The number of removed links.</returns>
    Task<int> UnlinkAsync(ExternalLinkRef entity, int? topicId = null);
}
