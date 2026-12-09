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

namespace SpinYaff.Core.Model;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Data;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The links of the entities of extensions to topics and attachments.
/// </summary>
public static class ExternalLinkRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<ExternalLink> repository)
    {
        /// <summary>
        /// Adds a link of an entity to a topic or an attachment, when it does not exist.
        /// </summary>
        /// <param name="boardId">The board.</param>
        /// <param name="entity">The entity.</param>
        /// <param name="topicId">The topic.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task AddAsync(int boardId, ExternalLinkRef entity, int? topicId, int? attachmentId)
        {
            return repository.Stores.Get<IExternalLinkStore>().AddAsync(boardId, entity, topicId, attachmentId);
        }

        /// <summary>
        /// The links of an entity.
        /// </summary>
        /// <param name="entity">The entity.</param>
        /// <returns>The links, the oldest first.</returns>
        public Task<List<ExternalLink>> ListAsync(ExternalLinkRef entity)
        {
            return repository.Stores.Get<IExternalLinkStore>().ListAsync(entity);
        }

        /// <summary>
        /// Removes the links to an erased topic: a link to the topic only is deleted, a link that also has an
        /// attachment keeps the attachment.
        /// </summary>
        /// <param name="topicId">The topic.</param>
        /// <returns>The links the topic had.</returns>
        public Task<List<ExternalLink>> RemoveTopicAsync(int topicId)
        {
            return repository.Stores.Get<IExternalLinkStore>().RemoveTopicAsync(topicId);
        }
    }
}