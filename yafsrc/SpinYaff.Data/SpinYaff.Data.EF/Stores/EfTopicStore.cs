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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Types.Constants;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The EF implementation of <see cref="ITopicStore"/> (50-08).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfTopicStore(IRepository<Topic> repository, IYafDbContextFactory factory) : ITopicStore
{
    /// <inheritdoc />
    public async Task<Topic> GetTopicFromMessageAsync(int messageId)
    {
        await using var context = factory.CreateDbContext();

        return await (from m in context.Set<Message>()
                      join t in context.Set<Topic>() on m.TopicID equals t.ID
                      where m.ID == messageId
                      select t).FirstOrDefaultAsync();
    }

    /// <inheritdoc />
    public void AttachPoll(int topicId, int pollId)
    {
        repository.UpdateOnly(() => new Topic { PollID = pollId }, t => t.ID == topicId);
    }

    /// <inheritdoc />
    public Task SetAnswerMessageAsync(int topicId, int messageId)
    {
        return repository.UpdateOnlyAsync(() => new Topic { AnswerMessageId = messageId }, t => t.ID == topicId);
    }

    /// <inheritdoc />
    public Task RemoveAnswerMessageAsync(int topicId)
    {
        return repository.UpdateOnlyAsync(() => new Topic { AnswerMessageId = null }, t => t.ID == topicId);
    }

    /// <inheritdoc />
    public int? GetAnswerMessage(int topicId)
    {
        var topic = repository.GetById(topicId);

        return topic?.AnswerMessageId;
    }

    /// <inheritdoc />
    public void Lock(int topicId, int flags)
    {
        repository.UpdateOnly(() => new Topic { Flags = flags }, t => t.ID == topicId);
    }

    /// <inheritdoc />
    public List<PagedTopic> ListUnansweredPaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead)
    {
        return repository.ListPaged(
            pageUserId,
            pageIndex,
            pageSize,
            findLastRead,
            (t, x, c) => x.UserID == pageUserId && x.ReadAccess && (t.Flags & 8) != 8 && t.TopicMovedID == null &&
                         t.LastPosted != null && t.LastPosted > sinceDate && t.LastPosted < toDate &&
                         t.NumPosts == 1);
    }

    /// <inheritdoc />
    public List<PagedTopic> ListActivePaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead)
    {
        return repository.ListPaged(
            pageUserId,
            pageIndex,
            pageSize,
            findLastRead,
            (t, x, c) => x.UserID == pageUserId && x.ReadAccess &&
                         (t.Flags & 8) != 8 && t.TopicMovedID == null && t.LastPosted != null && t.LastPosted > sinceDate && t.LastPosted < toDate);
    }

    /// <inheritdoc />
    public List<PagedTopic> ListWatchedPaged(int userId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead = false)
    {
        using var context = factory.CreateDbContext();

        // only topics of forums the user (still) can read, the list shows the last post; the user of the row is the
        // starter of the topic (not the user who watches it)
        var watched = from a in context.Set<WatchTopic>()
                      join c in context.Set<Topic>() on a.TopicID equals c.ID
                      join b in context.Set<User>() on c.UserID equals b.ID
                      join d in context.Set<Forum>() on c.ForumID equals d.ID
                      join x in context.Set<ActiveAccess>() on c.ForumID equals x.ForumID
                      where a.UserID == userId && x.UserID == userId && x.ReadAccess && (c.Flags & 8) != 8 &&
                            c.TopicMovedID == null && c.LastPosted != null && c.LastPosted > sinceDate &&
                            c.LastPosted < toDate
                      select new { b, c, d };

        // -- count total (the user's watched topics, same filter as the list)
        var total = from w in context.Set<WatchTopic>()
                    join t in context.Set<Topic>() on w.TopicID equals t.ID
                    join f in context.Set<Forum>() on t.ForumID equals f.ID
                    join x in context.Set<ActiveAccess>() on t.ForumID equals x.ForumID
                    where w.UserID == userId && x.UserID == userId && x.ReadAccess && (t.Flags & 8) != 8 &&
                          t.TopicMovedID == null && t.LastPosted != null && t.LastPosted > sinceDate &&
                          t.LastPosted < toDate
                    select t.ID;

        return
        [
            .. watched.OrderByDescending(q => q.c.LastPosted).OrmLitePage(pageIndex, pageSize).Select(
                q => new PagedTopic
                {
                    ForumID = q.d.ID,
                    ForumName = q.d.Name,
                    TopicID = q.c.ID,
                    Posted = q.c.Posted,
                    LinkTopicID = q.c.TopicMovedID ?? q.c.ID,
                    TopicMovedID = q.c.TopicMovedID,
                    Subject = q.c.TopicName,
                    Description = q.c.Description,
                    Status = q.c.Status,
                    Styles = q.c.Styles,
                    UserID = q.c.UserID,
                    Starter = q.c.UserName ?? q.b.Name,
                    StarterDisplay = q.c.UserDisplayName ?? q.b.DisplayName,
                    Replies = q.c.NumPosts - 1,
                    NumPostsDeleted =
                        context.Set<Message>().Count(
                            mes => mes.TopicID == q.c.ID && (mes.Flags & 8) == 8 && mes.UserID == userId),
                    Views = q.c.Views,
                    LastPosted = q.c.LastPosted,
                    LastUserID = q.c.LastUserID,
                    LastUserName = context.Set<User>().Where(usr => usr.ID == q.c.LastUserID).Select(usr => usr.Name)
                        .FirstOrDefault(),
                    LastUserDisplayName = context.Set<User>().Where(usr => usr.ID == q.c.LastUserID)
                        .Select(usr => usr.DisplayName).FirstOrDefault(),
                    LastUserSuspended = context.Set<User>().Where(usr => usr.ID == q.c.LastUserID)
                        .Select(usr => usr.Suspended).FirstOrDefault(),
                    LastUserStyle = context.Set<User>().Where(usr => usr.ID == q.c.LastUserID)
                        .Select(usr => usr.UserStyle).FirstOrDefault(),
                    LastMessageFlags = q.c.LastMessageFlags,
                    LastMessageID = q.c.LastMessageID,
                    LinkDate = q.c.LinkDate,
                    TopicFlags = q.c.Flags,
                    Priority = q.c.Priority,
                    PollID = q.c.PollID,
                    ForumFlags = q.d.Flags,
                    LastMessage = context.Set<Message>().Where(fm => fm.ID == (q.c.TopicMovedID ?? q.c.LastMessageID))
                        .Select(fm => fm.MessageText).FirstOrDefault(),
                    StarterStyle = q.b.UserStyle,
                    StarterSuspended = q.b.Suspended,
                    LastForumAccess = findLastRead
                                          ? context.Set<ForumReadTracking>()
                                              .Where(y => y.ForumID == q.c.ForumID && y.UserID == userId)
                                              .Select(y => (DateTime?)y.LastAccessDate).FirstOrDefault()
                                          : null,
                    LastTopicAccess = findLastRead
                                          ? context.Set<TopicReadTracking>()
                                              .Where(y => y.TopicID == q.c.ID && y.UserID == userId)
                                              .Select(y => (DateTime?)y.LastAccessDate).FirstOrDefault()
                                          : null,
                    TopicImage = q.c.TopicImage,
                    Version = q.c.Version,
                    ForumVersions = q.d.Versions,
                    TotalRows = total.Count()
                })
        ];
    }

    /// <inheritdoc />
    public List<PagedTopic> ListByUserPaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead = false)
    {
        return repository.ListPaged(
            pageUserId,
            pageIndex,
            pageSize,
            findLastRead,
            (t, x, c) => x.UserID == pageUserId && x.ReadAccess && (t.Flags & 8) != 8 && t.TopicMovedID == null &&
                         t.LastPosted != null && t.LastPosted > sinceDate && t.LastPosted < toDate &&
                         t.UserID == pageUserId);
    }

    /// <inheritdoc />
    public async Task<int> CreateByMessageAsync(int messageId, int forumId, string newTopicSubject)
    {
        var message = await BoardContext.Current.GetRepository<Message>().GetByIdAsync(messageId);

        var topic = new Topic
        {
            ForumID = forumId,
            TopicName = newTopicSubject,
            UserID = message.UserID,
            Posted = message.Posted,
            Views = 0,
            Priority = 0,
            PollID = null,
            UserName = null,
            NumPosts = 0
        };

        return await repository.InsertAsync(topic);
    }

    /// <inheritdoc />
    public List<Tuple<Message, Topic, User>> RssLatest(int boardId, int numOfPostsToRetrieve, int pageUserId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from m in context.Set<Message>()
                join t in context.Set<Topic>() on (int?)m.ID equals t.LastMessageID
                join u in context.Set<User>() on t.LastUserID equals (int?)u.ID
                join d in context.Set<Forum>() on t.ForumID equals d.ID
                join e in context.Set<Category>() on d.CategoryID equals e.ID
                join x in context.Set<ActiveAccess>() on d.ID equals x.ForumID
                where e.BoardID == boardId && (e.Flags & 1) == 1 && t.TopicMovedID == null && x.UserID == pageUserId &&
                      x.ReadAccess && (t.Flags & 8) != 8 && (m.Flags & 8) != 8 && t.LastPosted != null
                orderby m.Posted descending
                select new { m, t, u }).Take(numOfPostsToRetrieve).AsEnumerable().Select(r => Tuple.Create(r.m, r.t, r.u))
        ];
    }

    /// <inheritdoc />
    public List<LatestTopic> RssList(int forumId, int pageUserId, int topicLimit)
    {
        var boardId = repository.BoardID;

        using var context = factory.CreateDbContext();

        return
        [
            .. (from t in context.Set<Topic>()
                join f in context.Set<Forum>() on t.ForumID equals f.ID
                join m in context.Set<Message>() on t.LastMessageID equals (int?)m.ID
                join c in context.Set<Category>() on f.CategoryID equals c.ID
                join x in context.Set<ActiveAccess>() on f.ID equals x.ForumID
                where c.BoardID == boardId && (c.Flags & 1) == 1 && t.TopicMovedID == null && x.UserID == pageUserId &&
                      x.ReadAccess && (t.Flags & 8) != 8 && t.LastPosted != null && t.NumPosts > 0 && f.ID == forumId
                orderby t.LastPosted descending
                select new { t, m, f }).Take(topicLimit).Select(
                q => new LatestTopic
                {
                    Topic = q.t.TopicName,
                    TopicID = q.t.ID,
                    Forum = q.f.Name,
                    LastPosted = q.t.LastPosted ?? q.t.Posted,
                    LastUserID = q.t.LastUserID ?? q.t.UserID,
                    LastMessageID = q.t.LastMessageID,
                    LastMessage = q.m.MessageText,
                    LastMessageFlags = q.m.Flags
                })
        ];
    }

    /// <inheritdoc />
    public List<LatestTopic> Latest(int boardId, int categoryId, int numOfPostsToRetrieve, int pageUserId, bool showNoCountPosts, bool findLastRead, int sortOrder = 0)
    {
        using var context = factory.CreateDbContext();

        var query = from t in context.Set<Topic>()
                    join m in context.Set<Message>() on t.LastMessageID equals (int?)m.ID
                    join f in context.Set<Forum>() on t.ForumID equals f.ID
                    join u in context.Set<User>() on t.UserID equals u.ID
                    join lastUser in context.Set<User>() on t.LastUserID equals (int?)lastUser.ID
                    join c in context.Set<Category>() on f.CategoryID equals c.ID
                    join x in context.Set<VAccess>() on f.ID equals x.ForumID
                    where c.BoardID == boardId && (c.Flags & 1) == 1 && t.TopicMovedID == null &&
                          x.UserID == pageUserId && x.ReadAccess > 0 && (t.Flags & 8) != 8 && t.LastPosted != null
                    select new { t, m, f, u, lastUser, c };

        if (!showNoCountPosts)
        {
            query = query.Where(q => (q.f.Flags & 4) != 4);
        }

        if (categoryId > 0)
        {
            query = query.Where(q => q.c.ID == categoryId);
        }

        query = sortOrder switch
        {
            0 => query.OrderByDescending(q => q.t.LastPosted),
            1 => query.OrderByDescending(q => q.t.Views),
            2 => query.OrderByDescending(q => q.t.NumPosts),
            _ => query
        };

        return
        [
            .. query.Take(numOfPostsToRetrieve).Select(
                q => new LatestTopic
                {
                    LastPosted = q.t.LastPosted,
                    ForumID = q.t.ForumID,
                    Forum = q.f.Name,
                    Topic = q.t.TopicName,
                    Status = q.t.Status,
                    Styles = q.t.Styles,
                    TopicID = q.t.ID,
                    TopicMovedID = q.t.TopicMovedID,
                    UserID = q.t.UserID,
                    UserName = q.t.UserName ?? q.u.Name,
                    UserDisplayName = q.t.UserDisplayName ?? q.u.Name,
                    LastMessageID = q.t.LastMessageID,
                    LastMessageFlags = q.t.LastMessageFlags,
                    LastUserID = q.t.LastUserID,
                    NumPosts = q.t.NumPosts,
                    Views = q.t.Views,
                    Posted = q.t.Posted,
                    LastMessage = q.m.MessageText,
                    LastUserName = q.lastUser.Name,
                    LastUserDisplayName = q.lastUser.DisplayName,
                    LastUserSuspended = q.lastUser.Suspended,
                    LastUserStyle = q.lastUser.UserStyle,
                    LastForumAccess = findLastRead
                                          ? context.Set<ForumReadTracking>()
                                              .Where(y => y.ForumID == q.f.ID && y.UserID == pageUserId)
                                              .Select(y => (DateTime?)y.LastAccessDate).FirstOrDefault()
                                          : null,
                    LastTopicAccess = findLastRead
                                          ? context.Set<TopicReadTracking>()
                                              .Where(y => y.TopicID == q.t.ID && y.UserID == pageUserId)
                                              .Select(y => (DateTime?)y.LastAccessDate).FirstOrDefault()
                                          : null
                })
        ];
    }

    /// <inheritdoc />
    public List<PagedTopic> ListUnreadPaged(int pageUserId, DateTime sinceDate, DateTime toDate, int pageIndex, int pageSize, bool findLastRead)
    {
        return this.ListTopicsPaged(
            pageUserId,
            pageIndex,
            pageSize,
            findLastRead,
            (t, x, c) => x.UserID == pageUserId && x.ReadAccess &&
                         (t.Flags & 8) != 8 && t.TopicMovedID == null && t.LastPosted != null && t.LastPosted > sinceDate && t.LastPosted < toDate,
            true);
    }

    /// <inheritdoc />
    public List<PagedTopic> ListPaged(int forumId, int userId, DateTime? sinceDate, int pageIndex, int pageSize, bool findLastRead)
    {
        return repository.ListPaged(
            userId,
            pageIndex,
            pageSize,
            findLastRead,
            (t, x, c) => t.ForumID == forumId && t.Priority == 0 && t.LastPosted >= sinceDate && (t.Flags & 8) != 8
                         && x.UserID == userId && x.ReadAccess && (t.TopicMovedID != null || t.NumPosts > 0));
    }

    /// <inheritdoc />
    public List<PagedTopic> ListPaged(int userId, int pageIndex, int pageSize, bool findLastRead, Expression<Func<Topic, ActiveAccess, Category, bool>> whereCriteria)
    {
        return this.ListTopicsPaged(userId, pageIndex, pageSize, findLastRead, whereCriteria, false);
    }

    /// <summary>
    /// The topic list of the criteria, optionally only the topics with posts the user has not read yet: the last
    /// post is newer than the read tracking of the topic and of its forum (upstream YAF.NET a43673c6bb).
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="findLastRead">Read the last access dates of the user.</param>
    /// <param name="whereCriteria">The criteria.</param>
    /// <param name="onlyUnread">Only the unread topics of the user.</param>
    /// <returns>The topics.</returns>
    private List<PagedTopic> ListTopicsPaged(
        int userId,
        int pageIndex,
        int pageSize,
        bool findLastRead,
        Expression<Func<Topic, ActiveAccess, Category, bool>> whereCriteria,
        bool onlyUnread)
    {
        using var context = factory.CreateDbContext();

        var topics = (from c in context.Set<Topic>()
                      join b in context.Set<User>() on c.UserID equals b.ID
                      join d in context.Set<Forum>() on c.ForumID equals d.ID
                      join x in context.Set<ActiveAccess>() on d.ID equals x.ForumID
                      join cat in context.Set<Category>() on d.CategoryID equals cat.ID
                      select new { b, c, d, x, cat }).WhereJoined(whereCriteria, q => q.c, q => q.x, q => q.cat);

        // -- count total
        var total = (from t in context.Set<Topic>()
                     join f in context.Set<Forum>() on t.ForumID equals f.ID
                     join x in context.Set<ActiveAccess>() on f.ID equals x.ForumID
                     join cat in context.Set<Category>() on f.CategoryID equals cat.ID
                     select new { t, x, cat }).WhereJoined(whereCriteria, q => q.t, q => q.x, q => q.cat);

        if (onlyUnread)
        {
            topics = topics.Where(
                q => !context.Set<TopicReadTracking>()
                         .Any(r => r.TopicID == q.c.ID && r.UserID == userId && r.LastAccessDate >= q.c.LastPosted)
                     && !context.Set<ForumReadTracking>()
                         .Any(r => r.ForumID == q.c.ForumID && r.UserID == userId && r.LastAccessDate >= q.c.LastPosted));

            total = total.Where(
                q => !context.Set<TopicReadTracking>()
                         .Any(r => r.TopicID == q.t.ID && r.UserID == userId && r.LastAccessDate >= q.t.LastPosted)
                     && !context.Set<ForumReadTracking>()
                         .Any(r => r.ForumID == q.t.ForumID && r.UserID == userId && r.LastAccessDate >= q.t.LastPosted));
        }

        // the OrmLite version also reads the first message of each topic, which PagedTopic has no property for
        return
        [
            .. topics.OrderByDescending(q => q.c.LastPosted).OrmLitePage(pageIndex, pageSize).Select(
                q => new PagedTopic
                {
                    ForumID = q.d.ID,
                    TopicID = q.c.ID,
                    Posted = q.c.Posted,
                    LinkTopicID = q.c.TopicMovedID ?? q.c.ID,
                    TopicMovedID = q.c.TopicMovedID,
                    Subject = q.c.TopicName,
                    Description = q.c.Description,
                    Status = q.c.Status,
                    Styles = q.c.Styles,
                    UserID = q.c.UserID,
                    Starter = q.c.UserName ?? q.b.Name,
                    StarterDisplay = q.c.UserDisplayName ?? q.b.DisplayName,
                    Replies = q.c.NumPosts - 1,
                    NumPostsDeleted =
                        context.Set<Message>().Count(
                            mes => mes.TopicID == q.c.ID && (mes.Flags & 8) == 8 && mes.UserID == userId),
                    Views = q.c.Views,
                    LastPosted = q.c.LastPosted,
                    LastUserID = q.c.LastUserID,
                    LastUserName = context.Set<User>().Where(usr => usr.ID == q.c.LastUserID).Select(usr => usr.Name)
                        .FirstOrDefault(),
                    LastUserDisplayName = context.Set<User>().Where(usr => usr.ID == q.c.LastUserID)
                        .Select(usr => usr.DisplayName).FirstOrDefault(),
                    LastUserSuspended = context.Set<User>().Where(usr => usr.ID == q.c.LastUserID)
                        .Select(usr => usr.Suspended).FirstOrDefault(),
                    LastUserStyle = context.Set<User>().Where(usr => usr.ID == q.c.LastUserID)
                        .Select(usr => usr.UserStyle).FirstOrDefault(),
                    LastMessage = context.Set<Message>().Where(fm => fm.ID == (q.c.TopicMovedID ?? q.c.LastMessageID))
                        .Select(fm => fm.MessageText).FirstOrDefault(),
                    LastMessageFlags = q.c.LastMessageFlags,
                    LastMessageID = q.c.LastMessageID,
                    LinkDate = q.c.LinkDate,
                    TopicFlags = q.c.Flags,
                    Priority = q.c.Priority,
                    PollID = q.c.PollID,
                    ForumFlags = q.d.Flags,
                    ForumName = q.d.Name,
                    StarterStyle = q.b.UserStyle,
                    StarterSuspended = q.b.Suspended,
                    LastForumAccess = findLastRead
                                          ? context.Set<ForumReadTracking>()
                                              .Where(y => y.ForumID == q.c.ForumID && y.UserID == userId)
                                              .Select(y => (DateTime?)y.LastAccessDate).FirstOrDefault()
                                          : null,
                    LastTopicAccess = findLastRead
                                          ? context.Set<TopicReadTracking>()
                                              .Where(y => y.TopicID == q.c.ID && y.UserID == userId)
                                              .Select(y => (DateTime?)y.LastAccessDate).FirstOrDefault()
                                          : null,
                    TopicImage = q.c.TopicImage,
                    Version = q.c.Version,
                    ForumVersions = q.d.Versions,
                    TotalRows = total.Count()
                })
        ];
    }

    /// <inheritdoc />
    public List<PagedTopic> ListAnnouncementsPaged(int forumId, int userId, int pageIndex, int pageSize, bool findLastRead)
    {
        return repository.ListPaged(
            userId,
            pageIndex,
            pageSize,
            findLastRead,
            (t, x, c) => t.ForumID == forumId && t.Priority > 0 && (t.Flags & 8) != 8 &&
                         (t.TopicMovedID != null || t.NumPosts > 0) && x.UserID == userId && x.ReadAccess);
    }

    /// <inheritdoc />
    public async Task<Tuple<Topic, Message>> SaveNewAsync(Forum forum, string subject, string status, string styles, string description, string message, User user, short priority, string userName, string userDisplayName, string ip, DateTime posted, MessageFlags flags)
    {
        var topicFlags = new TopicFlags { IsPersistent = flags.IsPersistent };

        var topic = new Topic
        {
            ForumID = forum.ID,
            TopicName = subject,
            UserID = user.ID,
            Posted = posted,
            Views = 0,
            Priority = priority,
            UserName = userName,
            UserDisplayName = userDisplayName,
            NumPosts = 0,
            Description = description,
            Status = status,
            Styles = styles,
            Flags = topicFlags.BitValue
        };

        var topicId = await repository.InsertAsync(topic);

        topic.ID = topicId.ToType<int>();

        var newMessage = await BoardContext.Current.GetRepository<Message>().SaveNewAsync(
            forum,
            topic,
            user,
            message,
            userName,
            ip,
            posted,
            null,
            flags);

        return new Tuple<Topic, Message>(topic, newMessage);
    }

    /// <inheritdoc />
    public async Task MoveAsync(int topicId, int oldForumId, int newForumId, bool showMoved, int linkDays)
    {
        var topic = await repository.GetByIdAsync(topicId);

        await repository.MoveAsync(topic, oldForumId, newForumId, showMoved, linkDays);
    }

    /// <inheritdoc />
    public async Task MoveAsync(Topic topic, int oldForumId, int newForumId, bool showMoved, int linkDays)
    {
        if (showMoved)
        {
            // -- delete an old link if exists
            await repository.DeleteAsync(t => t.TopicMovedID == topic.ID);

            // the days are sent by the client: at least one day, a huge value would fail
            var linkDate = DateTime.UtcNow.AddDays(Math.Clamp(linkDays, 1, 36500));

            // -- create a moved message
            await repository.InsertAsync(
                new Topic
                {
                    ForumID = topic.ForumID,
                    UserID = topic.UserID,
                    UserName = topic.UserName,
                    UserDisplayName = topic.UserDisplayName,
                    Posted = topic.Posted,
                    TopicName = topic.TopicName,
                    Views = 0,
                    Flags = topic.Flags,
                    Priority = topic.Priority,
                    PollID = topic.PollID,
                    TopicMovedID = topic.ID,
                    LastPosted = topic.LastPosted,
                    NumPosts = 0,
                    LinkDate = linkDate
                });
        }

        // -- move the topic
        await repository.UpdateOnlyAsync(() => new Topic { ForumID = newForumId }, t => t.ID == topic.ID);

        // the search index has the forum of the posts (the read access is checked with it)
        await BoardContext.Current.GetRepository<Message>().UpdateSearchIndexOfTopicAsync(topic.ID);

        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(newForumId));
        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(oldForumId));
    }

    /// <inheritdoc />
    public async Task<int> PruneAsync(int boardId, int forumId, int days, bool permDelete)
    {
        // 0 or a negative number of days would remove all topics
        days = Math.Max(days, 1);

        // more than n whole days since the last post (the PostgreSQL DateDiffFunction: the days of the interval)
        var lastPosted = DateTime.UtcNow.AddDays(-(days + 1));

        List<Topic> topics;

        await using (var context = factory.CreateDbContext())
        {
            var query = from t in context.Set<Topic>()
                        join f in context.Set<Forum>() on t.ForumID equals f.ID
                        join c in context.Set<Category>() on f.CategoryID equals c.ID
                        where c.BoardID == boardId && (c.Flags & 1) == 1 && t.Priority == 0 && (t.Flags & 512) == 0 &&
                              t.LastPosted <= lastPosted
                        select new { t, f };

            if (forumId != 0)
            {
                query = query.Where(q => q.f.ID == forumId);
            }

            if (!permDelete)
            {
                // already soft deleted topics are only removed for good
                query = query.Where(q => (q.t.Flags & 8) != 8);
            }

            topics = await query.Select(q => q.t).ToListAsync();
        }

        foreach (var topic in topics)
        {
            await repository.DeleteAsync(topic.ForumID, topic.ID, permDelete);
        }

        return topics.Count;
    }

    /// <inheritdoc />
    public Task DeleteAsync(int forumId, int topicId)
    {
        return repository.DeleteAsync(forumId, topicId, false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(int forumId, int topicId, bool eraseTopic)
    {
        var topic = await repository.GetByIdAsync(topicId);

        await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
            () => new Forum
            {
                LastPosted = null,
                LastTopicID = null,
                LastMessageID = null,
                LastUserID = null,
                LastUserName = null,
                LastUserDisplayName = null
            },
            x => x.LastTopicID == topicId);

        await BoardContext.Current.GetRepository<Active>().UpdateOnlyAsync(
            () => new Active { TopicID = null },
            t => t.TopicID == topicId);

        List<ExternalLink> links;

        // -- delete messages and topics
        if (eraseTopic)
        {
            // -- the links of extensions to the topic (an extension hears of them by the TopicDeletedEvent)
            links = await BoardContext.Current.GetRepository<ExternalLink>().RemoveTopicAsync(topicId);

            await repository.DeleteAsync(x => x.TopicMovedID == topicId);

            await BoardContext.Current.GetRepository<Message>().UpdateOnlyAsync(
                () => new Message { ReplyTo = null },
                t => t.TopicID == topicId);

            // -- remove all messages
            var messages = await BoardContext.Current.GetRepository<Message>().GetAsync(x => x.TopicID == topicId);

            foreach (var x in messages)
            {
                await BoardContext.Current.GetRepository<Message>().DeleteAsync(
                    forumId,
                    topicId,
                    x,
                    false,
                    string.Empty,
                    true,
                    true,
                    true);
            }

            await BoardContext.Current.GetRepository<TopicTag>().DeleteAsync(x => x.TopicID == topicId);
            await BoardContext.Current.GetRepository<Activity>().DeleteAsync(x => x.TopicID == topicId);
            await BoardContext.Current.GetRepository<Draft>().DeleteAsync(x => x.TopicID == topicId);
            await BoardContext.Current.GetRepository<WatchTopic>().DeleteAsync(x => x.TopicID == topicId);
            await BoardContext.Current.GetRepository<TopicReadTracking>().DeleteAsync(x => x.TopicID == topicId);

            // the event of the topic with its attendees
            var eventIds = (await BoardContext.Current.GetRepository<TopicEvent>().GetAsync(x => x.TopicID == topicId))
                .Select(x => x.ID).ToList();

            if (eventIds.Count > 0)
            {
                await BoardContext.Current.GetRepository<EventAttendee>().DeleteAsync(x => eventIds.Contains(x.TopicEventID));
                await BoardContext.Current.GetRepository<TopicEvent>().DeleteAsync(x => x.TopicID == topicId);
            }

            await BoardContext.Current.GetRepository<Topic>().DeleteAsync(x => x.TopicMovedID == topicId);
            await BoardContext.Current.GetRepository<Topic>().DeleteAsync(x => x.ID == topicId);
        }
        else
        {
            var flags = topic.TopicFlags;

            links = await BoardContext.Current.GetRepository<ExternalLink>().GetAsync(l => l.TopicID == topicId);

            flags.IsDeleted = true;

            await repository.UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, x => x.TopicMovedID == topicId);

            await repository.UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, x => x.ID == topicId);

            await using (var context = factory.CreateDbContext())
            {
                await context.Set<Message>().Where(x => x.TopicID == topicId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Flags, x => x.Flags | 8));
            }

            // the deleted posts are not counted anymore (like when a post is deleted)
            var authors = (await BoardContext.Current.GetRepository<Message>().GetAsync(m => m.TopicID == topicId))
                .Select(m => m.UserID).Distinct().ToList();

            foreach (var authorId in authors)
            {
                await BoardContext.Current.GetRepository<Message>().UpdateUserPostCountAsync(authorId);
            }
        }

        BoardContext.Current.Get<ISearch>().DeleteSearchIndexRecordByTopicId(topicId);

        if (BoardContext.Current.CurrentForumPage != null)
        {
            BoardContext.Current.Get<ILogger<IRepository<Topic>>>().Log(
                BoardContext.Current.PageUserID,
                "YAF",
                BoardContext.Current.Get<ILocalization>().GetTextFormatted("DELETED_TOPIC", topicId),
                EventLogTypes.Information);
        }

        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forumId));

        await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new TopicDeletedEvent(forumId, topicId, eraseTopic, links));
    }

    /// <inheritdoc />
    public bool CheckForDuplicate(string topicSubject, int? topicId = null)
    {
        // the same subject (ignoring the case), not a subject that only contains it; deleted topics and the topics of
        // other boards don't count
        var subject = topicSubject.Trim().ToUpperInvariant();
        var excludedId = topicId ?? 0;
        var boardId = repository.BoardID;

        using var context = factory.CreateDbContext();

        return (from t in context.Set<Topic>()
                join f in context.Set<Forum>() on t.ForumID equals f.ID
                join c in context.Set<Category>() on f.CategoryID equals c.ID
                where c.BoardID == boardId && t.TopicName.ToUpper() == subject && t.TopicMovedID == null &&
                      (t.Flags & 8) != 8 && t.ID != excludedId
                select t.ID).Any();
    }

    /// <inheritdoc />
    public Topic FindNext(Topic currentTopic)
    {
        return repository.Get(
            t => t.LastPosted > currentTopic.LastPosted && t.ForumID == currentTopic.ForumID &&
                 (t.Flags & 8) != 8 && t.TopicMovedID == null).MinBy(t => t.LastPosted);
    }

    /// <inheritdoc />
    public Topic FindPrevious(Topic currentTopic)
    {
        return repository.Get(
            t => t.LastPosted < currentTopic.LastPosted && t.ForumID == currentTopic.ForumID &&
                 (t.Flags & 8) != 8 && t.TopicMovedID == null).MaxBy(t => t.LastPosted);
    }

    /// <inheritdoc />
    public List<Topic> SimpleList(int startId = 0, int limit = 500)
    {
        return [.. repository.Get(t => t.ID >= startId && t.ID < startId + limit).OrderBy(t => t.ID)];
    }

    /// <inheritdoc />
    public void UnEncodeAllTopicsSubjects(Func<string, string> decodeTopicFunc)
    {
        var topics = repository.SimpleList(0, 99999999);

        topics.Where(t => t.TopicName.IsSet()).ForEach(
            topic =>
            {
                try
                {
                    var decodedTopic = decodeTopicFunc(topic.TopicName);

                    if (!decodedTopic.Equals(topic.TopicName))
                    {
                        // un-encode it and update.
                        repository.UpdateOnly(() => new Topic { TopicName = decodedTopic }, t => t.ID == topic.ID);
                    }
                }
                catch
                {
                    // soft-fail...
                }
            });
    }

    /// <inheritdoc />
    public async Task<List<Tuple<Forum, Topic>>> GetDeletedTopicsAsync(int boardId, string filter)
    {
        await using var context = factory.CreateDbContext();

        var query = from forum in context.Set<Forum>()
                    join category in context.Set<Category>() on forum.CategoryID equals category.ID
                    join t in context.Set<Topic>() on forum.ID equals t.ForumID
                    // the links of a deleted moved topic are not listed, they are restored or erased with their topic
                    where category.BoardID == boardId && (category.Flags & 1) == 1 && (t.Flags & 8) == 8 &&
                          (t.TopicMovedID == null ||
                           !context.Set<Topic>().Any(d => d.ID == t.TopicMovedID && (d.Flags & 8) == 8))
                    select new { forum, t };

        if (filter.IsSet())
        {
            query = query.Where(q => q.t.TopicName.Contains(filter));
        }

        return [.. (await query.ToListAsync()).Select(q => Tuple.Create(q.forum, q.t))];
    }

    /// <inheritdoc />
    public List<PagedTopic> GetDeletedTopicsPaged(int boardId, string filter, int pageIndex, int pageSize)
    {
        using var context = factory.CreateDbContext();

        var query = from forum in context.Set<Forum>()
                    join category in context.Set<Category>() on forum.CategoryID equals category.ID
                    join topic in context.Set<Topic>() on forum.ID equals topic.ForumID
                    // the links of a deleted moved topic are not listed, they are restored or erased with their topic
                    where category.BoardID == boardId && (category.Flags & 1) == 1 && (topic.Flags & 8) == 8 &&
                          (topic.TopicMovedID == null ||
                           !context.Set<Topic>().Any(d => d.ID == topic.TopicMovedID && (d.Flags & 8) == 8))
                    select new { forum, topic };

        if (filter.IsSet())
        {
            query = query.Where(q => q.topic.TopicName.Contains(filter));
        }

        // -- count total
        var total = query;

        // unordered, as the OrmLite version
        return
        [
            .. query.OrmLitePage(pageIndex, pageSize).Select(
                q => new PagedTopic
                {
                    ForumID = q.forum.ID,
                    ForumName = q.forum.Name,
                    TopicID = q.topic.ID,
                    Posted = q.topic.Posted,
                    LinkTopicID = q.topic.TopicMovedID ?? q.topic.ID,
                    TopicMovedID = q.topic.TopicMovedID,
                    Subject = q.topic.TopicName,
                    Description = q.topic.Description,
                    Status = q.topic.Status,
                    Styles = q.topic.Styles,
                    UserID = q.topic.UserID,
                    Replies = q.topic.NumPosts - 1,
                    Views = q.topic.Views,
                    LastPosted = q.topic.LastPosted,
                    LastUserID = q.topic.LastUserID,
                    LastMessageFlags = q.topic.LastMessageFlags,
                    LastMessageID = q.topic.LastMessageID,
                    LinkDate = q.topic.LinkDate,
                    TopicFlags = q.topic.Flags,
                    Priority = q.topic.Priority,
                    PollID = q.topic.PollID,
                    ForumFlags = q.forum.Flags,
                    TopicImage = q.topic.TopicImage,
                    Version = q.topic.Version,
                    ForumVersions = q.forum.Versions,
                    NumPosts = q.topic.NumPosts,
                    TotalRows = total.Count()
                })
        ];
    }

    /// <inheritdoc />
    public async Task UpdateLastPostAsync(int topicId)
    {
        Message message;

        await using (var context = factory.CreateDbContext())
        {
            message = await (from m in context.Set<Message>()
                             join t in context.Set<Topic>() on m.TopicID equals t.ID
                             where (m.Flags & 24) == 16 && m.TopicID == topicId
                             orderby m.Posted descending
                             select m).FirstOrDefaultAsync();
        }

        if (message == null)
        {
            // Don't update if there are no more messages
            return;
        }

        await repository.UpdateOnlyAsync(
            () => new Topic
            {
                LastPosted = message.Posted,
                LastMessageID = message.ID,
                LastUserID = message.UserID,
                LastUserName = message.UserName,
                LastUserDisplayName = message.UserDisplayName,
                LastMessageFlags = message.Flags
            },
            t => t.ID == topicId);
    }

    /// <inheritdoc />
    public Topic GetTopic(int topicId)
    {
        // OrmLite's LoadSelect: with the references
        return repository.GetById(topicId, true);
    }
}
