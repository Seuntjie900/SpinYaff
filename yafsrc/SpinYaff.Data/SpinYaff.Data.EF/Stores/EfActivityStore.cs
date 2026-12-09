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
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Core.Notifications;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The EF implementation of <see cref="IActivityStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfActivityStore(IRepository<Activity> repository, IYafDbContextFactory factory) : IActivityStore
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

    /// <inheritdoc />
    public List<Tuple<Activity, User, Topic>> Notifications(int userId)
    {
        List<Tuple<Activity, User, Topic>> notifications;

        using (var context = factory.CreateDbContext())
        {
            // the notifications of another user (the user is shown) and of the unlocked achievements (no other user)
            // and the notifications of the notification types without activity flags (e.g. of extensions)
            notifications =
            [
                .. (from a in context.Set<Activity>()
                    join u in context.Set<User>() on a.FromUserID equals u.ID into users
                    from u in users.DefaultIfEmpty()
                    join t in context.Set<Topic>() on a.TopicID equals t.ID into topics
                    from t in topics.DefaultIfEmpty()
                    where a.UserID == userId && (a.FromUserID.HasValue || (a.Flags & 65536) == 65536 || (a.Flags == 0 && a.TypeKey != null))
                    orderby a.Created descending
                    select new { Activity = a, User = u, Topic = t }).AsEnumerable()
                    .Select(x => Tuple.Create(x.Activity, context.OrEmptyRow(x.User), context.OrEmptyRow(x.Topic)))
            ];
        }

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
        using var context = factory.CreateDbContext();

        return
        [
            .. (from a in context.Set<Activity>()
                join t in context.Set<Topic>() on a.TopicID equals t.ID into topics
                from t in topics.DefaultIfEmpty()
                where a.UserID == userId && (a.Flags & 1024) != 1024 && (a.Flags & 4096) != 4096
                      && (a.Flags & 8192) != 8192 && (a.Flags & 16384) != 16384 && (a.Flags & 65536) != 65536 && a.Flags != 0
                orderby a.Created descending
                select new { Activity = a, Topic = t }).AsEnumerable()
                .Select(x => Tuple.Create(x.Activity, context.OrEmptyRow(x.Topic)))
        ];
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
        using var context = factory.CreateDbContext();

        // -- count Watch Topics
        return context.Set<Activity>().Count(
            a => a.UserID == userId && a.Notification && ((a.Flags & 8192) == 8192 || (a.Flags & 16384) == 16384));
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
        await using var context = factory.CreateDbContext();

        // the unread notifications are few: they are counted after the query
        var rows = await context.Set<Activity>().Where(a => a.UserID == userId && a.Notification)
                       .Select(a => new Activity { TypeKey = a.TypeKey, Flags = a.Flags }).ToListAsync();

        return CountByType(rows);
    }

    /// <inheritdoc />
    public Dictionary<string, int> CountUnreadByType(int userId)
    {
        using var context = factory.CreateDbContext();

        return CountByType(
        [
            .. context.Set<Activity>().Where(a => a.UserID == userId && a.Notification)
                .Select(a => new Activity { TypeKey = a.TypeKey, Flags = a.Flags })
        ]);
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
