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

namespace SpinYaff.Types.EventProxies;

using System.Collections.Generic;

using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Models;

/// <summary>
/// A topic was deleted: marked as deleted, or erased with its posts. An extension can react to it, e.g. clear the
/// discussion of its entity (<see cref="Links"/>).
/// </summary>
/// <param name="forumId">The forum of the topic.</param>
/// <param name="topicId">The topic.</param>
/// <param name="erased">The topic was erased (not only marked as deleted).</param>
/// <param name="links">The links of entities of extensions to the topic; an erased topic's links were removed.</param>
public class TopicDeletedEvent(int forumId, int topicId, bool erased, IReadOnlyList<ExternalLink> links) : IAmEventAsync
{
    /// <summary>
    /// Gets the forum id.
    /// </summary>
    public int ForumId { get; } = forumId;

    /// <summary>
    /// Gets the topic id.
    /// </summary>
    public int TopicId { get; } = topicId;

    /// <summary>
    /// Gets a value indicating whether the topic was erased.
    /// </summary>
    public bool Erased { get; } = erased;

    /// <summary>
    /// Gets the links of entities of extensions to the topic.
    /// </summary>
    public IReadOnlyList<ExternalLink> Links { get; } = links ?? [];
}
