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

namespace SpinYaff.Core.Notifications;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The members of a group (<see cref="RecipientSpec.Role"/>).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class RoleRecipientResolver(IServiceLocator serviceLocator) : IRecipientResolver, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public string Key => nameof(RecipientSpec.RoleSpec);

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<int>> ResolveAsync(RecipientSpec spec, CancellationToken ct)
    {
        var role = (RecipientSpec.RoleSpec)spec;
        var boardId = role.BoardId ?? this.Get<IHaveBoardID>().BoardID;

        var groupIds = (await this.GetRepository<Group>().GetAsync(g => g.BoardID == boardId && g.Name == role.GroupName, ct))
            .ConvertAll(g => g.ID);

        return await RecipientQueries.GroupMembersAsync(this, groupIds, false, ct);
    }
}

/// <summary>
/// The approved members of the administrator groups (<see cref="RecipientSpec.Admins"/>), the users the forum sends
/// the mails to the administrators to.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class AdminsRecipientResolver(IServiceLocator serviceLocator) : IRecipientResolver, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public string Key => nameof(RecipientSpec.AdminsSpec);

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<int>> ResolveAsync(RecipientSpec spec, CancellationToken ct)
    {
        var boardId = ((RecipientSpec.AdminsSpec)spec).BoardId ?? this.Get<IHaveBoardID>().BoardID;

        // the admin groups by the admin flag (the name can be changed)
        var groupIds = (await this.GetRepository<Group>().GetAsync(g => g.BoardID == boardId, ct))
            .Where(g => g.GroupFlags.IsAdmin).Select(g => g.ID).ToList();

        return await RecipientQueries.GroupMembersAsync(this, groupIds, true, ct);
    }
}

/// <summary>
/// The moderators of a forum (<see cref="RecipientSpec.ForumModerators"/>).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ForumModeratorsRecipientResolver(IServiceLocator serviceLocator) : IRecipientResolver, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public string Key => nameof(RecipientSpec.ForumModeratorsSpec);

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<int>> ResolveAsync(RecipientSpec spec, CancellationToken ct)
    {
        var forumId = ((RecipientSpec.ForumModeratorsSpec)spec).ForumId;

        // by id: the names are only unique per board
        var moderators = await this.Get<IForumAccessService>().GetUsersWithRightAsync(forumId, ForumRight.Moderate);

        return [.. moderators.Select(u => u.ID)];
    }
}

/// <summary>
/// The watchers of a topic (<see cref="RecipientSpec.TopicWatchers"/>).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class TopicWatchersRecipientResolver(IServiceLocator serviceLocator) : IRecipientResolver, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public string Key => nameof(RecipientSpec.TopicWatchersSpec);

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<int>> ResolveAsync(RecipientSpec spec, CancellationToken ct)
    {
        var topicId = ((RecipientSpec.TopicWatchersSpec)spec).TopicId;

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null)
        {
            return [];
        }

        var userIds = (await this.GetRepository<WatchTopic>().GetAsync(w => w.TopicID == topicId, ct)).ConvertAll(w => w.UserID);

        return await RecipientQueries.WatchersAsync(this, userIds, topic.ForumID, ct);
    }
}

/// <summary>
/// The watchers of a forum (<see cref="RecipientSpec.ForumWatchers"/>).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ForumWatchersRecipientResolver(IServiceLocator serviceLocator) : IRecipientResolver, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public string Key => nameof(RecipientSpec.ForumWatchersSpec);

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<int>> ResolveAsync(RecipientSpec spec, CancellationToken ct)
    {
        var forumId = ((RecipientSpec.ForumWatchersSpec)spec).ForumId;

        var userIds = (await this.GetRepository<WatchForum>().GetAsync(w => w.ForumID == forumId, ct)).ConvertAll(w => w.UserID);

        return await RecipientQueries.WatchersAsync(this, userIds, forumId, ct);
    }
}

/// <summary>
/// The queries of the resolvers.
/// </summary>
internal static class RecipientQueries
{
    /// <summary>
    /// The members of groups.
    /// </summary>
    /// <param name="locator">The service locator.</param>
    /// <param name="groupIds">The groups.</param>
    /// <param name="approvedOnly">Only approved users that are not deleted (the rule of the mails to a group).</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The user ids.</returns>
    public static async Task<IReadOnlyCollection<int>> GroupMembersAsync(
        IHaveServiceLocator locator,
        List<int> groupIds,
        bool approvedOnly,
        CancellationToken ct)
    {
        if (groupIds.Count == 0)
        {
            return [];
        }

        var userIds = (await locator.GetRepository<UserGroup>().GetAsync(g => groupIds.Contains(g.GroupID), ct))
            .Select(g => g.UserID).Distinct().ToList();

        if (!approvedOnly || userIds.Count == 0)
        {
            return userIds;
        }

        var users = await locator.GetRepository<User>().GetAsync(u => userIds.Contains(u.ID), ct);

        return [.. users.Where(u => u.UserFlags.IsApproved && !u.UserFlags.IsDeleted).Select(u => u.ID)];
    }

    /// <summary>
    /// The watchers as the forum sends the mails of the watched topics to them: approved, no guest, not deleted, not
    /// "no notifications", and they can read the forum.
    /// </summary>
    /// <param name="locator">The service locator.</param>
    /// <param name="userIds">The users who watch.</param>
    /// <param name="forumId">The forum (of the topic).</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The user ids.</returns>
    public static async Task<IReadOnlyCollection<int>> WatchersAsync(
        IHaveServiceLocator locator,
        List<int> userIds,
        int forumId,
        CancellationToken ct)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var users = await locator.GetRepository<User>().GetAsync(
                        u => userIds.Contains(u.ID) && u.NotificationType != (int)UserNotificationSetting.NoNotification,
                        ct);

        // the mails contain the posts: only watchers who (still) can read the forum
        var readers = await locator.Get<IForumAccessService>().GetUserIdsWithRightAsync(forumId, ForumRight.Read);

        return
        [
            .. users.Where(
                    u => u.UserFlags.IsApproved && !u.UserFlags.IsGuest && !u.UserFlags.IsDeleted && readers.Contains(u.ID))
                .Select(u => u.ID).Distinct()
        ];
    }
}
