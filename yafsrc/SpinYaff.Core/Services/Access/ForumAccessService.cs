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

namespace SpinYaff.Core.Services.Access;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The rights of any user in any forum, read from the access view (<c>vaccess</c>).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ForumAccessService : IForumAccessService, IHaveServiceLocator
{
    /// <summary>
    /// The access view rows per user (scope cache).
    /// </summary>
    private readonly Dictionary<int, List<VAccess>> accessByUser = [];

    /// <summary>
    /// The board-wide upload / download rights per user (scope cache).
    /// </summary>
    private readonly Dictionary<int, (bool Upload, bool Download)> groupRightsByUser = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="ForumAccessService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ForumAccessService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<ForumRights> GetRightsAsync(IForumActor actor, int forumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // the current page: the values the page load read
        if (forumId > 0 && actor is ICurrentForumUser current && current.PageForumId == forumId
            && current.PageForumRights is { } pageRights)
        {
            return pageRights;
        }

        var access = (await this.GetAccessAsync(actor.UserId)).Find(v => v.ForumID == forumId);

        if (access is null)
        {
            return ForumRights.None(forumId);
        }

        var (upload, download) = this.GetGroupRights(actor.UserId);

        return new ForumRights(
            forumId,
            access.ReadAccess > 0,
            access.PostAccess > 0,
            access.ReplyAccess > 0,
            access.PriorityAccess > 0,
            access.PollAccess > 0,
            access.VoteAccess > 0,
            access.ModeratorAccess > 0,
            access.EditAccess > 0,
            access.DeleteAccess > 0,
            upload,
            download,
            access.IsForumModerator > 0);
    }

    /// <inheritdoc />
    public async Task<bool> HasRightAsync(IForumActor actor, int forumId, ForumRight right)
    {
        return (await this.GetRightsAsync(actor, forumId)).Has(right);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> GetForumIdsWithRightAsync(IForumActor actor, ForumRight right)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var predicate = ToPredicate(right);

        return [.. (await this.GetAccessAsync(actor.UserId)).Where(predicate).Select(v => v.ForumID).Distinct()];
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<int>> GetUserIdsWithRightAsync(int forumId, ForumRight right)
    {
        var predicate = ToPredicate(right);

        return (await this.GetRepository<VAccess>().GetAsync(v => v.ForumID == forumId)).Where(predicate)
            .Select(v => v.UserID).ToHashSet();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> GetUsersWithRightAsync(int forumId, ForumRight right)
    {
        IEnumerable<int> userIds;

        if (right == ForumRight.Moderate)
        {
            // the moderators by id (the names are only unique per board), the list the forum shows
            userIds = (await this.Get<DataBroker>().GetModeratorsAsync()).Where(m => m.ForumID == forumId)
                .Select(m => m.ModeratorID).Distinct();
        }
        else
        {
            userIds = await this.GetUserIdsWithRightAsync(forumId, right);
        }

        var users = new List<User>();

        foreach (var userId in userIds)
        {
            var user = await this.GetRepository<User>().GetByIdAsync(userId);

            if (user is not null)
            {
                users.Add(user);
            }
        }

        return users;
    }

    /// <inheritdoc />
    public async Task<bool> CanModerateAsync(IForumActor actor, int forumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return (await this.GetAccessAsync(actor.UserId)).Exists(
            v => v.ForumID == forumId && (v.ModeratorAccess > 0 || v.IsAdmin > 0));
    }

    /// <inheritdoc />
    public async Task<bool> CanReadTopicAsync(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null)
        {
            return false;
        }

        var rights = await this.GetRightsAsync(actor, topic.ForumID);

        return rights.Read && (!topic.TopicFlags.IsDeleted || rights.Moderate);
    }

    /// <inheritdoc />
    public async Task<bool> CanReadMessageAsync(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);

        if (message is null)
        {
            return false;
        }

        var topic = await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);

        return topic is not null && await this.CanReadMessageAsync(actor, message, topic.ForumID);
    }

    /// <inheritdoc />
    public async Task<bool> CanReadMessageAsync(IForumActor actor, Message message, int forumId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(message);

        var rights = await this.GetRightsAsync(actor, forumId);

        // deleted and not approved posts (of others) only for moderators
        return rights.Read && MessageAccessHelper.CanViewMessage(message, actor.UserId, rights.Moderate);
    }

    /// <summary>
    /// The check of a forum right on an access view row.
    /// </summary>
    /// <param name="right">The right.</param>
    /// <returns>The check.</returns>
    private static Func<VAccess, bool> ToPredicate(ForumRight right)
    {
        return right switch
            {
                ForumRight.Read => v => v.ReadAccess > 0,
                ForumRight.Post => v => v.PostAccess > 0,
                ForumRight.Reply => v => v.ReplyAccess > 0,
                ForumRight.Priority => v => v.PriorityAccess > 0,
                ForumRight.Poll => v => v.PollAccess > 0,
                ForumRight.Vote => v => v.VoteAccess > 0,
                ForumRight.Moderate => v => v.ModeratorAccess > 0,
                ForumRight.Edit => v => v.EditAccess > 0,
                ForumRight.Delete => v => v.DeleteAccess > 0,
                _ => throw new ArgumentOutOfRangeException(
                         nameof(right),
                         right,
                         "Upload and download are board-wide group rights, not forum rights.")
            };
    }

    /// <summary>
    /// Gets the access view rows of a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The rows.</returns>
    private async Task<List<VAccess>> GetAccessAsync(int userId)
    {
        if (!this.accessByUser.TryGetValue(userId, out var access))
        {
            access = await this.GetRepository<VAccess>().GetAsync(v => v.UserID == userId);
            this.accessByUser[userId] = access;
        }

        return access;
    }

    /// <summary>
    /// Gets the upload / download rights of the groups of a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The rights.</returns>
    private (bool Upload, bool Download) GetGroupRights(int userId)
    {
        if (!this.groupRightsByUser.TryGetValue(userId, out var rights))
        {
            var groups = this.GetRepository<UserGroup>().List(userId);

            rights = (groups.Exists(g => g.GroupFlags.AllowUpload), groups.Exists(g => g.GroupFlags.AllowDownload));
            this.groupRightsByUser[userId] = rights;
        }

        return rights;
    }
}
