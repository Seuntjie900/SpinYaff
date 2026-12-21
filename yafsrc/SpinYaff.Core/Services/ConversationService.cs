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

using System;
using System.Collections.Generic;
using System.Linq;

using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The conversations of a topic (upstream YAF.NET 97e227c697), see <see cref="ConversationGraph"/>.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ConversationService(IServiceLocator serviceLocator) : IConversationService, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public ConversationIndex GetIndex(Topic topic, bool showDeleted)
    {
        ArgumentNullException.ThrowIfNull(topic);

        return this.Get<IDataCache>().GetOrSet(
            $"Conversations{topic.ID}_{topic.LastMessageID}_{topic.NumPosts}_{showDeleted}",
            () =>
                {
                    var graph = this.Load(topic.ID, showDeleted);

                    return new ConversationIndex(graph, ConversationGraph.GetSizes(graph));
                },
            TimeSpan.FromMinutes(10));
    }

    /// <summary>
    /// Reads the posts of a topic (the approved ones, the first <see cref="ConversationGraph.MaxPosts"/>).
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <param name="showDeleted">Whether the deleted posts are shown.</param>
    /// <returns>The graph.</returns>
    private Dictionary<int, ConversationPost> Load(int topicId, bool showDeleted)
    {
        var messages = showDeleted
                           ? this.GetRepository<Message>().Get(m => m.TopicID == topicId && (m.Flags & 16) == 16)
                           : this.GetRepository<Message>().Get(m => m.TopicID == topicId && (m.Flags & 16) == 16 && (m.Flags & 8) != 8);

        var posts = messages.OrderBy(m => m.Position).Take(ConversationGraph.MaxPosts).ToList();

        // the names of the authors of older posts that don't keep them
        var unnamed = posts.Where(m => m.UserName.IsNotSet()).Select(m => m.UserID).Distinct().ToList();

        var users = unnamed.Count == 0
                        ? []
                        : this.GetRepository<User>().Get(u => unnamed.Contains(u.ID)).ToDictionary(u => u.ID);

        return ConversationGraph.Build(
            posts.Select(
                m => (m.ID, m.Position, m.ReplyTo, m.MessageText, m.UserID,
                      m.UserName.IsSet() ? m.UserName : users.GetValueOrDefault(m.UserID)?.Name,
                      m.UserDisplayName.IsSet() ? m.UserDisplayName : users.GetValueOrDefault(m.UserID)?.DisplayName)));
    }
}
