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

namespace SpinYaff.Core.Security.Authorization;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Models;

/// <summary>
/// What a <see cref="IForumRequirement"/> checks: the user of the forum, the resource and the services.
/// </summary>
/// <param name="actor">The user of the forum.</param>
/// <param name="resource">The resource (e.g. the id of a forum, a topic, an item with an owner), may be null.</param>
/// <param name="serviceLocator">The service locator.</param>
public sealed class ForumRequirementContext(IForumActor actor, object resource, IServiceLocator serviceLocator)
    : IHaveServiceLocator
{
    /// <summary>
    /// The names of the groups of the user, read once.
    /// </summary>
    private HashSet<string> groups;

    /// <summary>
    /// Gets the user of the forum.
    /// </summary>
    public IForumActor Actor { get; } = actor;

    /// <summary>
    /// Gets the resource, may be null.
    /// </summary>
    public object Resource { get; } = resource;

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <summary>
    /// Checks if the user is in one of the groups of the forum (the names are compared without case). A guest is in
    /// none.
    /// </summary>
    /// <param name="groupNames">The names of the groups.</param>
    /// <returns>True if the user is in one of the groups.</returns>
    public bool IsInAnyGroup(IEnumerable<string> groupNames)
    {
        if (this.Actor is null || this.Actor.IsGuest || groupNames is null)
        {
            return false;
        }

        this.groups ??= this.GetRepository<UserGroup>().List(this.Actor.UserId).Select(g => g.Name)
            .ToHashSet(System.StringComparer.OrdinalIgnoreCase);

        return groupNames.Any(this.groups.Contains);
    }

    /// <summary>
    /// The forum of the resource: the id of a forum (<see cref="int"/>), a <see cref="Forum"/>, a <see cref="Topic"/>
    /// or a <see cref="Message"/>; without a resource the forum of the current page (when the user is the user of
    /// the request).
    /// </summary>
    /// <returns>The id of the forum, 0 if none.</returns>
    public async Task<int> GetForumIdAsync()
    {
        switch (this.Resource)
        {
            case int forumId:
                return forumId;
            case Forum forum:
                return forum.ID;
            case Topic topic:
                return topic.ForumID;
            case Message message:
                var topicOfMessage = await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);
                return topicOfMessage?.ForumID ?? 0;
            case null or HttpContext when this.Actor is ICurrentForumUser current:
                return current.PageForumId;
            default:
                return 0;
        }
    }
}
