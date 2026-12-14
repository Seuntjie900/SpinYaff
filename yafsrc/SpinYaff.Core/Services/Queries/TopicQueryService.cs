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

namespace SpinYaff.Core.Services.Queries;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Configuration;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// Reading topics and their posts (moved from the Posts, Post, PrintTopic and Topics pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class TopicQueryService : ITopicQueryService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TopicQueryService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public TopicQueryService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <summary>
    /// Gets the board settings.
    /// </summary>
    private BoardSettings BoardSettings => this.Get<BoardSettings>();

    /// <inheritdoc />
    public async Task<Topic> GetTopicAsync(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        return topic is not null && await this.CanReadForumAsync(actor, topic.ForumID) ? topic : null;
    }

    /// <inheritdoc />
    public async Task<bool> ShowDeletedAsync(IForumActor actor, int forumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return actor.IsAdmin || this.BoardSettings.ShowDeletedMessagesToAll
                             || await this.Get<IForumAccessService>().HasRightAsync(actor, forumId, ForumRight.Moderate);
    }

    /// <inheritdoc />
    public async Task<List<PagedMessage>> GetPostsAsync(
        IForumActor actor,
        int topicId,
        int pageIndex,
        int pageSize,
        int messagePosition = -1,
        bool countView = false,
        bool? showDeleted = null)
    {
        var topic = await this.GetTopicAsync(actor, topicId);

        if (topic is null)
        {
            return [];
        }

        return this.GetRepository<Message>().PostListPaged(
            topic.ID,
            actor.UserId,
            countView,
            showDeleted ?? await this.ShowDeletedAsync(actor, topic.ForumID),
            DateTimeHelper.SqlDbMinTime(),
            DateTime.UtcNow,
            pageIndex,
            pageSize,
            messagePosition);
    }

    /// <inheritdoc />
    public async Task<bool> IsAwaitingApprovalAsync(IForumActor actor, int topicId)
    {
        var topic = await this.GetTopicAsync(actor, topicId);

        if (topic is null)
        {
            return false;
        }

        var messages = this.GetRepository<Message>();

        // not deleted (8), and not approved (16) / approved
        return await messages.ExistsAsync(m => m.TopicID == topic.ID && (m.Flags & 8) != 8 && (m.Flags & 16) != 16)
               && !await messages.ExistsAsync(m => m.TopicID == topic.ID && (m.Flags & 8) != 8 && (m.Flags & 16) == 16);
    }

    /// <inheritdoc />
    public async Task<(int MessagePosition, int MessageID)> FindMessageAsync(
        IForumActor actor,
        int topicId,
        int? messageId,
        DateTime lastRead)
    {
        var topic = await this.GetTopicAsync(actor, topicId);

        if (topic is null)
        {
            return (-1, 0);
        }

        return this.GetRepository<Message>().FindUnread(
            topic.ID,
            messageId,
            lastRead,
            await this.ShowDeletedAsync(actor, topic.ForumID));
    }

    /// <inheritdoc />
    public void MarkTopicNotificationsSeen(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.IsGuest && actor.User.Activity)
        {
            this.GetRepository<Activity>().UpdateTopicNotification(actor.UserId, topicId);
        }
    }

    /// <inheritdoc />
    public void MarkMessageNotificationSeen(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.User.Activity)
        {
            this.GetRepository<Activity>().UpdateNotification(actor.UserId, messageId);
        }
    }

    /// <inheritdoc />
    public async Task<Topic> GetAdjacentTopicAsync(IForumActor actor, int topicId, bool next)
    {
        var topic = await this.GetTopicAsync(actor, topicId);

        if (topic is null)
        {
            return null;
        }

        return next ? this.GetRepository<Topic>().FindNext(topic) : this.GetRepository<Topic>().FindPrevious(topic);
    }

    /// <inheritdoc />
    public async Task<List<PagedTopic>> GetTopicsAsync(
        IForumActor actor,
        int forumId,
        DateTime since,
        int pageIndex,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!await this.CanReadForumAsync(actor, forumId))
        {
            return [];
        }

        this.EnsureActiveAccess(actor);

        return this.GetRepository<Topic>().ListPaged(
            forumId,
            actor.UserId,
            since,
            pageIndex,
            pageSize,
            this.BoardSettings.UseReadTrackingByDatabase);
    }

    /// <inheritdoc />
    public async Task<List<PagedTopic>> GetAnnouncementsAsync(IForumActor actor, int forumId, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!await this.CanReadForumAsync(actor, forumId))
        {
            return [];
        }

        this.EnsureActiveAccess(actor);

        return this.GetRepository<Topic>().ListAnnouncementsPaged(
            forumId,
            actor.UserId,
            pageIndex,
            pageSize,
            this.BoardSettings.UseReadTrackingByDatabase);
    }

    /// <inheritdoc />
    public List<PagedTopic> GetTopicList(IForumActor actor, TopicListMode mode, DateTime since, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // the lists join the access of the actor
        this.EnsureActiveAccess(actor);

        var repository = this.GetRepository<Topic>();
        var readTracking = this.BoardSettings.UseReadTrackingByDatabase;

        return mode switch
            {
                TopicListMode.Active => repository.ListActivePaged(actor.UserId, since, DateTime.UtcNow, pageIndex, pageSize, readTracking),
                TopicListMode.Unanswered => repository.ListUnansweredPaged(actor.UserId, since, DateTime.UtcNow, pageIndex, pageSize, readTracking),
                TopicListMode.Watch => repository.ListWatchedPaged(actor.UserId, since, DateTime.UtcNow, pageIndex, pageSize, readTracking),
                TopicListMode.User => repository.ListByUserPaged(actor.UserId, since, DateTime.UtcNow, pageIndex, pageSize, readTracking),
                TopicListMode.Unread => readTracking
                                            ? repository.ListUnreadPaged(actor.UserId, since, DateTime.UtcNow, pageIndex, pageSize, true)
                                            : this.GetSessionUnreadTopics(actor, since, pageIndex, pageSize),
                _ => []
            };
    }

    /// <summary>
    /// The unread topics with the read tracking of the session (the board does not track in the database): the
    /// active topics whose last post is newer than the read time of the session (upstream YAF.NET a43673c6bb).
    /// </summary>
    /// <param name="actor">The current user.</param>
    /// <param name="since">The topics with a post since.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The unread topics.</returns>
    private List<PagedTopic> GetSessionUnreadTopics(IForumActor actor, DateTime since, int pageIndex, int pageSize)
    {
        var readTracking = this.Get<IReadTrackCurrentUser>();

        var unread = this.GetRepository<Topic>()
            .ListActivePaged(actor.UserId, since, DateTime.UtcNow, 0, 1000, false)
            .Where(t => t.LastPosted > readTracking.GetForumTopicRead(t.ForumID, t.TopicID, null, null)).ToList();

        var page = unread.Skip(pageIndex * pageSize).Take(pageSize).ToList();

        page.ForEach(t => t.TotalRows = unread.Count);

        return page;
    }

    /// <summary>
    /// The topic lists read the ActiveAccess rows of the user, they are created by the page load of the user
    /// (here for any user; nothing happens when they exist).
    /// </summary>
    /// <param name="actor">The reader.</param>
    private void EnsureActiveAccess(IForumActor actor)
    {
        this.GetRepository<ActiveAccess>().InsertPageAccess(actor.BoardId, actor.UserId, actor.IsGuest);
    }

    /// <summary>
    /// Checks the read access of the actor in a forum.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns>Returns if the actor can read the forum.</returns>
    private Task<bool> CanReadForumAsync(IForumActor actor, int forumId)
    {
        return this.Get<IForumAccessService>().HasRightAsync(actor, forumId, ForumRight.Read);
    }

    /// <inheritdoc />
    public bool CanListMoveTargets(IForumActor actor, int forumId)
    {
        // only topics of forums the user is admin or moderator of (checked for the requested forum,
        // not the forum of the current page)
        if (!actor.IsAdmin && !this.GetRepository<ActiveAccess>().Exists(
                x => x.UserID == actor.UserId && x.ForumID == forumId && x.ModeratorAccess))
        {
            return false;
        }

        // admins only of the forums of their board
        var forum = this.GetRepository<Forum>().GetById(forumId);

        return forum is not null && this.GetRepository<Category>().Exists(
                   c => c.ID == forum.CategoryID && c.BoardID == actor.BoardId);
    }

    /// <inheritdoc />
    public List<Topic> GetForumTopicsCached(int forumId)
    {
        return this.Get<IDataCache>().GetOrSet(
            $"TopicsList_{forumId}",
            () => this.GetRepository<Topic>().Get(t => t.ForumID == forumId),
            TimeSpan.FromMinutes(5));
    }

    /// <inheritdoc />
    public List<PagedTopic> GetForumTopicsPaged(IForumActor actor, int forumId, int pageIndex, int pageSize)
    {
        return this.GetRepository<Topic>().ListPaged(
            forumId,
            actor.UserId,
            DateTimeHelper.SqlDbMinTime(),
            pageIndex,
            pageSize,
            false);
    }

    /// <inheritdoc />
    public Task<List<Tag>> GetBoardTagsAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Tag>().GetByBoardIdAsync(actor.BoardId);
    }

    /// <inheritdoc />
    public List<MessageHistoryTopic> GetMessageRevisions(int messageId, int daysToLog)
    {
        return this.GetRepository<MessageHistory>().List(messageId, daysToLog);
    }

    /// <inheritdoc />
    public bool CanReadMessage(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Message>().GetMessageWithAccess(messageId, actor.UserId) is not null;
    }

    /// <inheritdoc />
    public List<Message> GetReplies(int messageId)
    {
        return this.GetRepository<Message>().Replies(messageId);
    }

    /// <inheritdoc />
    public List<Tuple<TopicTag, Tag>> GetTopicTags(int topicId)
    {
        return this.GetRepository<TopicTag>().List(topicId);
    }

    /// <inheritdoc />
    public Message GetMessage(int messageId)
    {
        return this.GetRepository<Message>().GetMessage(messageId);
    }

    /// <inheritdoc />
    public List<Message> GetMessages(IEnumerable<int> messageIds)
    {
        return this.GetRepository<Message>().GetByIds(messageIds);
    }

    /// <inheritdoc />
    public List<Tuple<Message, User>> GetLatestPosts(int topicId)
    {
        return this.GetRepository<Message>().LastPosts(topicId);
    }

    /// <inheritdoc />
    public List<LatestTopic> GetActiveDiscussions(IForumActor actor, int categoryId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var settings = this.Get<BoardSettings>();

        List<LatestTopic> Load() =>
            this.GetRepository<Topic>().Latest(
                actor.BoardId,
                categoryId,
                settings.ActiveDiscussionsCount,
                actor.UserId,
                settings.NoCountForumsInActiveDiscussions,
                settings.UseReadTrackingByDatabase);

        if (!actor.IsGuest)
        {
            return Load();
        }

        // the guests share the lists, one per category (the index of a category shows only its topics), all in one
        // cache entry, so clearing the entry clears all categories
        var guestLists = this.Get<IDataCache>().GetOrSet(
            Constants.Cache.ActiveDiscussions,
            () => new ConcurrentDictionary<int, List<LatestTopic>>(),
            TimeSpan.FromMinutes(settings.ActiveDiscussionsCacheTimeout));

        return guestLists.GetOrAdd(categoryId, _ => Load());
    }
}
