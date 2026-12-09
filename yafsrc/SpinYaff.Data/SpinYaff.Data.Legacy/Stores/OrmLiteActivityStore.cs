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

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Core.Notifications;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The OrmLite implementation of <see cref="IActivityStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteActivityStore : IActivityStore
{

    /// <summary>
    /// Counts notifications by type key.
    /// </summary>
    /// <param name="rows">The notifications (type key and flags).</param>
    /// <returns>The number of notifications by type key.</returns>
    private static Dictionary<string, int> CountByType(List<Activity> rows)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            var key = row.TypeKey ?? ActivityTypeResolver.MapFromFlags(row.Flags);

            if (key is not null)
            {
                counts[key] = counts.GetValueOrDefault(key) + 1;
            }
        }

        return counts;
    }

    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<Activity> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteActivityStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteActivityStore(IRepository<Activity> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public List<Tuple<Activity, User, Topic>> Notifications(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

        // the notifications of another user (the user is shown) and of the unlocked achievements (no other user)
        // and the notifications of the notification types without activity flags (e.g. of extensions)
        expression.LeftJoin<User>((a, u) => u.ID == a.FromUserID).LeftJoin<Topic>((a, t) => t.ID == a.TopicID.Value)
            .Where<Activity>(a => a.UserID == userId && (a.FromUserID.HasValue || (a.Flags & 65536) == 65536 || (a.Flags == 0 && a.TypeKey != null)))
            .OrderByDescending(a => a.Created);

        var notifications = repository.DbAccess.Execute(db => db.Connection.SelectMulti<Activity, User, Topic>(expression));

        // the topic name is shown: only topics the user can (still) read, the topic could have been
        // moved to another forum or deleted
        var readableForums = BoardContext.Current.GetRepository<VAccess>()
            .Get(v => v.UserID == userId && v.ReadAccess > 0).Select(v => v.ForumID).ToHashSet();

        notifications.RemoveAll(
            n => n.Item1.TopicID.HasValue && (n.Item3 is null || n.Item3.ID == 0 || n.Item3.TopicFlags.IsDeleted
                                              || !readableForums.Contains(n.Item3.ForumID)));

        // the achievement is shown: only achievements that (still) exist
        if (notifications.Exists(n => n.Item1.ActivityFlags.UnlockedAchievement))
        {
            var achievements = BoardContext.Current.GetRepository<Achievement>()
                .Get(a => a.BoardID == BoardContext.Current.PageBoardID).Select(a => a.ID).ToHashSet();

            notifications.RemoveAll(
                n => n.Item1.ActivityFlags.UnlockedAchievement
                     && (!n.Item1.AchievementID.HasValue || !achievements.Contains(n.Item1.AchievementID.Value)));
        }

        return notifications;
    }

    /// <inheritdoc />
    public List<Tuple<Activity, Topic>> Timeline(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

        expression.LeftJoin<Topic>((a, t) => t.ID == a.TopicID).Where<Activity>(
            a => a.UserID == userId && (a.Flags & 1024) != 1024 && (a.Flags & 4096) != 4096
                 && (a.Flags & 8192) != 8192 && (a.Flags & 16384) != 16384 && (a.Flags & 65536) != 65536 && a.Flags != 0)
        .OrderByDescending(a => a.Created);

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Activity, Topic>(expression));
    }

    /// <inheritdoc />
    public void UpdateNotification(int userId, int messageId)
    {
        repository.UpdateOnly(
            () => new Activity { Notification = false },
            a => a.UserID == userId && a.MessageID == messageId && a.Notification);

        // clear the cached unread counts after the update
        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
    }

    /// <inheritdoc />
    public void UpdateAchievementNotification(int userId, int achievementId)
    {
        repository.UpdateOnly(
            () => new Activity { Notification = false },
            a => a.UserID == userId && a.AchievementID == achievementId && a.Notification);

        // clear the cached unread counts after the update
        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
    }

    /// <inheritdoc />
    public void UpdateTopicNotification(int userId, int topicId)
    {
        repository.UpdateOnly(
            () => new Activity { Notification = false },
            a => a.UserID == userId && a.TopicID == topicId && a.Notification);

        // clear the cached unread counts after the update
        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
    }

    /// <inheritdoc />
    public void MarkAllAsRead(int userId)
    {
        repository.UpdateOnly(
            () => new Activity { Notification = false },
            a => a.UserID == userId && a.Notification);
    }

    /// <inheritdoc />
    public int GetUnreadWatchTopics(int userId)
    {
        // -- count Watch Topics
        var countWatchTopicsExpression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

        countWatchTopicsExpression.Where(a => a.UserID == userId && a.Notification &&
                                              ((a.Flags & 8192) == 8192 || (a.Flags & 16384) == 16384)).Select(Sql.Count("1"));

        return repository.DbAccess
            .Execute(db => db.Connection.Single<int>(countWatchTopicsExpression));
    }

    /// <inheritdoc />
    public Task<int> InsertNotificationAsync(int userId, string typeKey, bool unread, int? fromUserId = null, EntityRef entity = null, string url = null, string data = null, int? topicId = null, int? messageId = null, int? achievementId = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(typeKey);

        return repository.InsertAsync(
            new Activity
                {
                    UserID = userId,
                    TypeKey = typeKey,

                    // the types of the forum keep their flags: the queries of the counts and the timeline use them
                    Flags = ActivityTypeResolver.GetFlags(typeKey),
                    FromUserID = fromUserId,
                    EntityType = entity?.EntityType,
                    EntityKey = entity?.EntityKey,
                    Url = url,
                    Data = data,
                    TopicID = topicId,
                    MessageID = messageId,
                    AchievementID = achievementId,
                    Notification = unread,
                    Created = DateTime.UtcNow
                });
    }

    /// <inheritdoc />
    public Task<List<Tuple<Activity, User, Topic>>> GetInboxAsync(int userId, ICollection<string> filterTypeKeys, int pageIndex, int pageSize)
    {
        // the topics the user can't read (anymore) are removed after the query: the page is taken after them
        var notifications = repository.Notifications(userId);

        if (filterTypeKeys is not null)
        {
            var keys = new HashSet<string>(filterTypeKeys, StringComparer.OrdinalIgnoreCase);

            notifications.RemoveAll(n => !keys.Contains(ActivityTypeResolver.GetTypeKey(n.Item1) ?? string.Empty));
        }

        return Task.FromResult<List<Tuple<Activity, User, Topic>>>(
            [.. notifications.Skip(Math.Max(pageIndex, 0) * pageSize).Take(pageSize)]);
    }

    /// <inheritdoc />
    public async Task<Dictionary<string, int>> CountUnreadByTypeAsync(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

        // the unread notifications are few: they are counted after the query
        expression.Where(a => a.UserID == userId && a.Notification).Select(a => new { a.TypeKey, a.Flags });

        var rows = await repository.DbAccess.ExecuteAsync(
                       db => db.SelectAsync(expression));

        return CountByType(rows);
    }

    /// <inheritdoc />
    public Dictionary<string, int> CountUnreadByType(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

        expression.Where(a => a.UserID == userId && a.Notification).Select(a => new { a.TypeKey, a.Flags });

        return CountByType(repository.DbAccess.Execute(db => db.Connection.Select(expression)));
    }

    /// <inheritdoc />
    public async Task<int> MarkReadAsync(int userId, int id)
    {
        var count = await repository.UpdateOnlyAsync(
                        () => new Activity { Notification = false },
                        a => a.ID == id && a.UserID == userId && a.Notification);

        if (count > 0)
        {
            // clear the cached unread counts after the update
            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
        }

        return count;
    }

    /// <inheritdoc />
    public async Task<int> MarkReadByEntityAsync(int userId, EntityRef entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var count = await repository.UpdateOnlyAsync(
                        () => new Activity { Notification = false },
                        a => a.UserID == userId && a.EntityType == entity.EntityType && a.EntityKey == entity.EntityKey
                             && a.Notification);

        if (count > 0)
        {
            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
        }

        return count;
    }
}
