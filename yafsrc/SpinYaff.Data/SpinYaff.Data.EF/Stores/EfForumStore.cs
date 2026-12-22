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
using System.Threading.Tasks;
using System.Web;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Types.Constants;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The EF implementation of <see cref="IForumStore"/> (50-08).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfForumStore(IRepository<Forum> repository, IYafDbContextFactory factory) : IForumStore
{

    /// <summary>
    /// Orders the forums (sorted by category and sort order) as a tree: each forum is followed by its sub forums
    /// (at any depth), the forums of a level keep their order. A forum whose parent is not in the list (no access,
    /// another category) is shown as a forum without parent.
    /// </summary>
    /// <param name="forums">The forums with their category and access.</param>
    /// <returns>The forums in the order of the tree with their depth.</returns>
    private static List<(Tuple<Forum, Category, ActiveAccess> Item, int Depth)> OrderAsTree(
        IList<Tuple<Forum, Category, ActiveAccess>> forums)
    {
        var ordered = new List<(Tuple<Forum, Category, ActiveAccess> Item, int Depth)>(forums.Count);
        var added = new HashSet<int>();

        foreach (var categoryForums in forums.GroupBy(x => x.Item2.ID))
        {
            var items = categoryForums.ToList();
            var ids = items.Select(x => x.Item1.ID).ToHashSet();
            var children = items.Where(x => x.Item1.ParentID.HasValue).ToLookup(x => x.Item1.ParentID.Value);

            void Add(Tuple<Forum, Category, ActiveAccess> item, int depth)
            {
                // a broken hierarchy (a forum below its own sub forum) is listed only once
                if (!added.Add(item.Item1.ID))
                {
                    return;
                }

                ordered.Add((item, depth));

                foreach (var child in children[item.Item1.ID])
                {
                    Add(child, depth + 1);
                }
            }

            foreach (var item in items.Where(x => !x.Item1.ParentID.HasValue || !ids.Contains(x.Item1.ParentID.Value)))
            {
                Add(item, 0);
            }

            // forums of a broken hierarchy that were not reached
            foreach (var item in items.Where(x => !added.Contains(x.Item1.ID)))
            {
                Add(item, 0);
            }
        }

        return ordered;
    }

    /// <inheritdoc />
    public int Save(int? forumId, int categoryId, int? parentId, string name, string description, int sortOrder, bool locked, bool hidden, bool isTest, bool moderated, int? moderatedPostCount, bool isModeratedNewTopicOnly, string remoteUrl, string themeUrl, string imageUrl, string styles)
    {
        if (parentId is 0)
        {
            parentId = null;
        }

        if (remoteUrl.IsNotSet())
        {
            remoteUrl = null;
        }

        var flags = new ForumFlags
        {
            IsLocked = locked, IsHidden = hidden, IsTest = isTest, IsModerated = moderated
        };

        if (!forumId.HasValue)
        {
            var newForumId = repository.Insert(
                new Forum
                {
                    ParentID = parentId,
                    Name = name,
                    Description = description,
                    SortOrder = sortOrder,
                    CategoryID = categoryId,
                    RemoteURL = remoteUrl,
                    ThemeURL = themeUrl,
                    ImageURL = imageUrl,
                    Styles = styles,
                    Flags = flags.BitValue,
                    ModeratedPostCount = moderatedPostCount,
                    IsModeratedNewTopicOnly = isModeratedNewTopicOnly
                });

            return newForumId;
        }

        var oldCategoryId = repository.GetById(forumId.Value)?.CategoryID;

        repository.UpdateOnly(
            () => new Forum
            {
                ParentID = parentId,
                Name = name,
                Description = description,
                SortOrder = sortOrder,
                CategoryID = categoryId,
                RemoteURL = remoteUrl,
                ThemeURL = themeUrl,
                ImageURL = imageUrl,
                Styles = styles,
                Flags = flags.BitValue,
                ModeratedPostCount = moderatedPostCount,
                IsModeratedNewTopicOnly = isModeratedNewTopicOnly
            },
            f => f.ID == forumId);

        // the sub forums are moved with the forum to the other category (they are shown below the forum)
        if (oldCategoryId.HasValue && oldCategoryId != categoryId)
        {
            var forums = repository.Get(f => f.CategoryID == oldCategoryId.Value);

            var moved = new HashSet<int> { forumId.Value };
            var parents = new List<int> { forumId.Value };

            while (parents.Count > 0)
            {
                parents = [.. forums.Where(f => f.ParentID.HasValue && parents.Contains(f.ParentID.Value) && moved.Add(f.ID))
                              .Select(f => f.ID)];

                foreach (var subForumId in parents)
                {
                    repository.UpdateOnly(() => new Forum { CategoryID = categoryId }, f => f.ID == subForumId);
                }
            }
        }

        return forumId.Value;
    }

    /// <inheritdoc />
    public bool IsParentsChecker(int forumId)
    {
        return repository.Exists(f => f.ParentID == forumId);
    }

    /// <inheritdoc />
    public bool IsOwnSubForum(int forumId, int parentId)
    {
        var visited = new HashSet<int>();
        int? current = parentId;

        // up the parents of the new parent (an existing loop ends the search)
        while (current.HasValue && visited.Add(current.Value))
        {
            if (current.Value == forumId)
            {
                return true;
            }

            current = repository.GetById(current.Value)?.ParentID;
        }

        return false;
    }

    /// <inheritdoc />
    public List<Tuple<Category,Forum>> ListAll(int boardId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from category in context.Set<Category>()
                join f in context.Set<Forum>() on category.ID equals f.CategoryID into forums
                from forum in forums.DefaultIfEmpty()
                where category.BoardID == boardId
                orderby category.SortOrder, forum.SortOrder, category.ID, forum.ID
                select new { Category = category, Forum = forum }).AsEnumerable()
                .Select(x => Tuple.Create(x.Category, context.OrEmptyRow(x.Forum)))
        ];
    }

    /// <inheritdoc />
    public List<Tuple<Forum, Category, ActiveAccess>> ListAllWithAccess(int boardId, int userId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from forum in context.Set<Forum>()
                join category in context.Set<Category>() on forum.CategoryID equals category.ID
                join active in context.Set<ActiveAccess>() on forum.ID equals active.ForumID
                where active.UserID == userId && category.BoardID == boardId && active.ReadAccess && forum.RemoteURL == null &&
                      (category.Flags & 1) == 1
                orderby category.SortOrder, forum.SortOrder, category.ID, forum.ID
                select new { Forum = forum, Category = category, Active = active }).AsEnumerable()
                .Select(x => Tuple.Create(x.Forum, x.Category, x.Active))
        ];
    }

    /// <inheritdoc />
    public List<ForumSorted> ListParentForums(int categoryId, int? forumId)
    {
        List<Forum> forums;

        using (var context = factory.CreateDbContext())
        {
            forums =
            [
                .. from forum in context.Set<Forum>()
                   join category in context.Set<Category>() on forum.CategoryID equals category.ID
                   where category.BoardID == repository.BoardID && category.ID == categoryId
                   orderby forum.SortOrder, forum.ID
                   select forum
            ];
        }

        var ids = forums.Select(f => f.ID).ToHashSet();
        var children = forums.Where(f => f.ParentID.HasValue).ToLookup(f => f.ParentID.Value);
        var added = new HashSet<int>();
        var sortedList = new List<ForumSorted>();

        void Add(Forum forum, int depth)
        {
            // the forum itself and its sub forums can't be its parent, a broken hierarchy is listed once
            if (forum.ID == forumId || !added.Add(forum.ID))
            {
                return;
            }

            sortedList.Add(
                new ForumSorted
                {
                    ForumID = forum.ID,
                    Forum = depth > 0
                        ? $"{string.Concat(Enumerable.Repeat("   ", depth - 1))} - {forum.Name}"
                        : forum.Name,
                    Icon = "layer-group"
                });

            foreach (var child in children[forum.ID])
            {
                Add(child, depth + 1);
            }
        }

        foreach (var forum in forums.Where(f => !f.ParentID.HasValue || !ids.Contains(f.ParentID.Value)))
        {
            Add(forum, 0);
        }

        return sortedList;
    }

    /// <inheritdoc />
    public List<ForumSorted> ListAllFromCategory(int categoryId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. from forum in context.Set<Forum>()
               join category in context.Set<Category>() on forum.CategoryID equals category.ID
               where category.BoardID == repository.BoardID && category.ID == categoryId && (category.Flags & 1) == 1 &&
                     forum.ParentID == null
               orderby forum.SortOrder, forum.ID
               select new ForumSorted { ForumID = forum.ID, Forum = forum.Name, Icon = "layer-group" }
        ];
    }

    /// <inheritdoc />
    public List<SelectGroup> ListAllSorted(int boardId, int userId, string searchTerm)
    {
        var list = BoardContext.Current.Get<IDataCache>().GetOrSet(
            string.Format(Constants.Cache.ForumJump, BoardContext.Current.PageUserID.ToString()),
            () => repository.ListAllWithAccess(boardId, userId),
            TimeSpan.FromMinutes(5));

        return this.SortList(OrderAsTree(list).Where(x =>
            x.Item.Item1.Name.Contains(searchTerm, StringComparison.InvariantCultureIgnoreCase)));
    }

    /// <inheritdoc />
    public List<SelectGroup> ListAllSorted(int boardId, int userId, int forumId)
    {
        var list = BoardContext.Current.Get<IDataCache>().GetOrSet(
            string.Format(Constants.Cache.ForumJump, BoardContext.Current.PageUserID.ToString()),
            () => repository.ListAllWithAccess(boardId, userId),
            TimeSpan.FromMinutes(5));

        return this.SortList(OrderAsTree(list).Where(x => x.Item.Item1.ID == forumId));
    }

    /// <inheritdoc />
    public List<SelectGroup> ListAllSorted(int boardId, int userId, int pageIndex, int pageSize, out Paging pager)
    {
        pager = new Paging { CurrentPageIndex = pageIndex, PageSize = pageSize };

        var forums = BoardContext.Current.Get<IDataCache>().GetOrSet(
            string.Format(Constants.Cache.ForumJump, BoardContext.Current.PageUserID.ToString()),
            () => repository.ListAllWithAccess(boardId, userId),
            TimeSpan.FromMinutes(5));

        // the pages of the tree (a sub forum follows its parent)
        var list = OrderAsTree(forums).GetPaged(pager);

        return this.SortList(list);
    }

    /// <inheritdoc />
    public async Task<List<ForumRead>> ListReadAsync(int boardId, int userId, int? categoryId, int? parentId, bool findLastRead, int pageIndex, int pageSize)
    {
        await using var context = factory.CreateDbContext();

        var query = from a in context.Set<Category>()
                    join b in context.Set<Forum>() on a.ID equals b.CategoryID
                    join x in context.Set<ActiveAccess>() on b.ID equals x.ForumID
                    join topic in context.Set<Topic>() on b.LastTopicID equals topic.ID into topics
                    from t in topics.DefaultIfEmpty()
                    join user in context.Set<User>() on t.LastUserID equals user.ID into users
                    from lastUser in users.DefaultIfEmpty()
                    where a.BoardID == boardId && (a.Flags & 1) == 1 && x.UserID == userId

                          // a forum without read access is listed (with "no access") unless it is hidden
                          && (x.ReadAccess || (b.Flags & 2) != 2)
                    select new { a, b, x, t, lastUser };

        if (categoryId.HasValue)
        {
            query = query.Where(q => q.a.ID == categoryId.Value);
        }

        if (parentId.HasValue)
        {
            query = query.Where(q => q.b.ParentID == parentId.Value);
        }

        // one query, as the OrmLite version: the total, the views, the last access dates and the sub forums are
        // sub queries
        var total = query;

        // the IDs break ties of the sort order, so that the pages do not overlap or skip forums
        return await query.OrderBy(q => q.a.SortOrder).ThenBy(q => q.a.ID).ThenBy(q => q.b.SortOrder).ThenBy(q => q.b.ID)
                   .OrmLitePage(pageIndex, pageSize).Select(
                   q => new ForumRead
                   {
                       CategoryID = q.a.ID,
                       Category = q.a.Name,
                       CategoryImage = q.a.CategoryImage,
                       ForumID = q.b.ID,
                       Forum = q.b.Name,
                       Description = q.b.Description,
                       ImageURL = q.b.ImageURL,
                       Styles = q.b.Styles,
                       ParentID = q.b.ParentID,
                       Topics = q.b.NumTopics,
                       Posts = q.b.NumPosts,
                       LastPosted = q.t.LastPosted,
                       LastMessageID = q.t.LastMessageID,
                       LastMessageFlags = q.t.LastMessageFlags,
                       LastUserID = q.t.LastUserID,
                       LastUser = q.lastUser.Name,
                       LastUserDisplayName = q.lastUser.DisplayName,
                       LastUserSuspended = q.lastUser.Suspended,
                       LastTopicID = (int?)q.t.ID ?? 0,
                       TopicMovedID = q.t.TopicMovedID,
                       LastTopicName = q.t.TopicName,
                       LastTopicStyles = q.t.Styles,
                       Flags = q.b.Flags,
                       Viewing = context.Set<Active>().Count(v => v.ForumID == q.b.ID),
                       RemoteURL = q.b.RemoteURL,
                       ReadAccess = q.x.ReadAccess,
                       Style = q.lastUser.UserStyle,
                       LastForumAccess = findLastRead
                                             ? context.Set<ForumReadTracking>()
                                                 .Where(y => y.ForumID == q.t.ForumID && y.UserID == userId)
                                                 .Select(y => (DateTime?)y.LastAccessDate).FirstOrDefault()
                                             : null,
                       LastTopicAccess = findLastRead
                                             ? context.Set<TopicReadTracking>()
                                                 .Where(y => y.TopicID == q.t.ID && y.UserID == userId)
                                                 .Select(y => (DateTime?)y.LastAccessDate).FirstOrDefault()
                                             : null,
                       SubForums = context.Set<Forum>().Count(sub => sub.ParentID == q.b.ID),
                       Total = total.Count()
                   }).ToListAsync();
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int forumId)
    {
        if (await repository.ExistsAsync(f => f.ParentID == forumId))
        {
            await repository.UpdateOnlyAsync(() => new Forum { ParentID = null }, f => f.ParentID == forumId);
        }

        await repository.UpdateOnlyAsync(() => new Forum { LastMessageID = null, LastTopicID = null }, f => f.ID == forumId);

        await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic { LastMessageID = null },
            t => t.ForumID == forumId);

        await BoardContext.Current.GetRepository<Active>().DeleteAsync(x => x.ForumID == forumId);

        await BoardContext.Current.GetRepository<WatchForum>().DeleteAsync(x => x.ForumID == forumId);
        await BoardContext.Current.GetRepository<Draft>().DeleteAsync(x => x.ForumID == forumId);
        await BoardContext.Current.GetRepository<ScheduledTopic>().DeleteAsync(x => x.ForumID == forumId);
        await BoardContext.Current.GetRepository<ForumReadTracking>().DeleteAsync(x => x.ForumID == forumId);

        // --- Delete topics, messages and attachments
        var topics = await BoardContext.Current.GetRepository<Topic>().GetAsync(g => g.ForumID == forumId);

        foreach (var topicId in topics.Select(t => t.ID))
        {
            await BoardContext.Current.GetRepository<WatchTopic>().DeleteAsync(x => x.TopicID == topicId);

            await BoardContext.Current.GetRepository<Topic>().DeleteAsync(forumId, topicId, true);
        }

        await BoardContext.Current.GetRepository<ForumAccess>().DeleteAsync(x => x.ForumID == forumId);
        await BoardContext.Current.GetRepository<UserForum>().DeleteAsync(x => x.ForumID == forumId);
        await BoardContext.Current.GetRepository<Forum>().DeleteByIdAsync(forumId);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> MoveAsync(int oldForumId, int newForumId)
    {
        if (await repository.ExistsAsync(f => f.ParentID == oldForumId))
        {
            await repository.UpdateOnlyAsync(() => new Forum { ParentID = null }, f => f.ParentID == oldForumId);
        }

        await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
            () => new Forum { LastMessageID = null, LastTopicID = null },
            f => f.ID == oldForumId);
        await BoardContext.Current.GetRepository<Active>().UpdateOnlyAsync(
            () => new Active { ForumID = newForumId },
            f => f.ForumID == oldForumId);

        await BoardContext.Current.GetRepository<WatchForum>().DeleteAsync(x => x.ForumID == oldForumId);

        // the drafts of new topics in the old forum are drafts of the new forum
        await BoardContext.Current.GetRepository<Draft>().UpdateOnlyAsync(
            () => new Draft { ForumID = newForumId },
            x => x.ForumID == oldForumId);

        // the scheduled topics of the old forum are published in the new forum
        await BoardContext.Current.GetRepository<ScheduledTopic>().UpdateOnlyAsync(
            () => new ScheduledTopic { ForumID = newForumId },
            x => x.ForumID == oldForumId);
        await BoardContext.Current.GetRepository<ForumReadTracking>().DeleteAsync(x => x.ForumID == oldForumId);

        // -- the links of moved topics to topics of the new forum are removed (they were shown next to the topic)
        var newForumTopics = (await BoardContext.Current.GetRepository<Topic>().GetAsync(
                t => t.ForumID == newForumId && t.TopicMovedID == null)).Select(t => t.ID).ToHashSet();

        var links = (await BoardContext.Current.GetRepository<Topic>().GetAsync(
                t => t.ForumID == oldForumId && t.TopicMovedID != null))
            .Where(t => newForumTopics.Contains(t.TopicMovedID!.Value)).Select(t => t.ID).ToList();

        if (links.Count != 0)
        {
            await BoardContext.Current.GetRepository<Topic>().DeleteAsync(t => links.Contains(t.ID));
        }

        // -- Move topics, messages and attachments
        var topics = await BoardContext.Current.GetRepository<Topic>().GetAsync(t => t.ForumID == oldForumId);

        foreach (var topic in topics)
        {
            await BoardContext.Current.GetRepository<Topic>().MoveAsync(topic, oldForumId, newForumId, false, 0);
        }

        await BoardContext.Current.GetRepository<ForumAccess>().DeleteAsync(x => x.ForumID == oldForumId);

        // a user with an own access mask in both forums keeps the one of the new forum
        // (one access mask per user and forum, the update would fail)
        var usersOfNewForum = (await BoardContext.Current.GetRepository<UserForum>().GetAsync(x => x.ForumID == newForumId))
            .Select(x => x.UserID).ToList();

        if (usersOfNewForum.Count != 0)
        {
            await BoardContext.Current.GetRepository<UserForum>().DeleteAsync(
                x => x.ForumID == oldForumId && usersOfNewForum.Contains(x.UserID));
        }

        await BoardContext.Current.GetRepository<UserForum>().UpdateOnlyAsync(
            () => new UserForum { ForumID = newForumId },
            f => f.ForumID == oldForumId);

        await BoardContext.Current.GetRepository<Forum>().DeleteAsync(x => x.ID == oldForumId);

        return true;
    }

    /// <inheritdoc />
    public List<ModerateForum> ModerateList(int userId, int boardId)
    {
        List<ModerateForum> forums;

        using (var context = factory.CreateDbContext())
        {
            forums =
            [
                .. from c in context.Set<Category>()
                   join f in context.Set<Forum>() on c.ID equals f.CategoryID
                   join x in context.Set<ActiveAccess>() on f.ID equals x.ForumID
                   where c.BoardID == boardId && x.ModeratorAccess && x.UserID == userId
                   orderby c.SortOrder, f.SortOrder
                   select new ModerateForum
                   {
                       Category = c.Name,
                       CategoryID = f.CategoryID,
                       Name = f.Name,
                       ParentID = f.ParentID,
                       ForumID = f.ID,

                       // -- count reported posts
                       ReportedCount = (from m in context.Set<Message>()
                                        join t in context.Set<Topic>() on m.TopicID equals t.ID
                                        where (m.Flags & 128) == 128 && (m.Flags & 8) != 8 && (t.Flags & 8) != 8 && t.ForumID == f.ID
                                        select m.ID).Count(),

                       // -- count unapproved posts
                       MessageCount = (from m in context.Set<Message>()
                                       join t in context.Set<Topic>() on m.TopicID equals t.ID
                                       where (m.Flags & 16) != 16 && (m.Flags & 8) != 8 && (t.Flags & 8) != 8 && t.ForumID == f.ID
                                       select m.ID).Count()
                   }
            ];
        }

        // Remove all forums with no reports. Would be better to do it in query...
        forums.RemoveAll(f => f.MessageCount == 0 && f.ReportedCount == 0);

        return forums;
    }

    /// <inheritdoc />
    public void UpdateStats(int forumId)
    {
        int postsCount;
        int topicsCount;

        using (var context = factory.CreateDbContext())
        {
            var topics = from t in context.Set<Topic>()
                         join f in context.Set<Forum>() on t.ForumID equals f.ID
                         where (f.ID == forumId || f.ParentID == forumId) && (t.Flags & 8) != 8 && t.NumPosts > 0
                         select t;

            postsCount = topics.Sum(t => (int?)t.NumPosts) ?? 0;
            topicsCount = topics.Count();
        }

        repository.UpdateOnly(
            () => new Forum { NumPosts = postsCount, NumTopics = topicsCount },
            f => f.ID == forumId);
    }

    /// <inheritdoc />
    public void UpdateLastPost(int forumId)
    {
        Message message;

        using (var context = factory.CreateDbContext())
        {
            message = (from t in context.Set<Topic>()
                       join m in context.Set<Message>() on t.ID equals m.TopicID
                       where t.ForumID == forumId && (t.Flags & 8) != 8 && (m.Flags & 24) == 16
                       orderby m.Posted descending
                       select m).FirstOrDefault();
        }

        if (message != null)
        {
            repository.UpdateOnly(
                () => new Forum
                {
                    LastPosted = message.Posted,
                    LastTopicID = message.TopicID,
                    LastMessageID = message.ID,
                    LastUserID = message.UserID,
                    LastUserName = message.UserName,
                    LastUserDisplayName = message.UserDisplayName
                },
                f => f.ID == forumId);
        }
        else
        {
            repository.UpdateOnly(
                () => new Forum
                {
                    LastPosted = null,
                    LastTopicID = null,
                    LastMessageID = null,
                    LastUserID = null,
                    LastUserName = null,
                    LastUserDisplayName = null
                },
                f => f.ID == forumId);
        }
    }

    /// <inheritdoc />
    public void ReOrderAllAscending(List<Forum> forums)
    {
        short sortOrder = 0;

        forums.OrderBy(x => x.Name).ForEach(
            forum =>
            {
                repository.UpdateOnly(
                    () => new Forum
                    {
                        SortOrder = sortOrder
                    },
                    f => f.ID == forum.ID);

                sortOrder++;
            });
    }

    /// <inheritdoc />
    public void ReOrderAllDescending(List<Forum> forums)
    {
        short sortOrder = 0;

        forums.OrderByDescending(x => x.Name).ForEach(
            forum =>
            {
                repository.UpdateOnly(
                    () => new Forum
                    {
                        SortOrder = sortOrder
                    },
                    f => f.ID == forum.ID);

                sortOrder++;
            });
    }

    /// <inheritdoc />
    public List<ForumSorted> SortModeratorList(IEnumerable<ModeratorsForums> listSource)
    {
        return [.. listSource.Select(
            forum => new ForumSorted
            {
                Category = forum.CategoryName,
                // text, the select encodes it
                Forum = forum.ParentID.HasValue ? $" - {forum.ForumName}" : forum.ForumName,
                ForumID = forum.ForumID,
                Icon = "layer-group",
                ForumLink = BoardContext.Current.Get<ILinkBuilder>().GetForumLink(forum.ForumID, forum.ForumName)
            })];
    }

    /// <summary>
    /// The SortList.
    /// </summary>
    /// <param name="listSource">
    /// The list source.
    /// </param>
    /// <returns>
    /// Returns the Sorted List
    /// </returns>
    private List<SelectGroup> SortList(IEnumerable<(Tuple<Forum, Category, ActiveAccess> Item, int Depth)> listSource)
    {
        var enumerable = listSource.ToList();
        var categories = enumerable.Select(x => x.Item.Item2).DistinctBy(x => x.ID);

        var listDestination = new List<SelectGroup>();

        categories.ForEach(
            category =>
            {
                var forumsByCategory = enumerable.Where(x => x.Item.Item1.CategoryID == category.ID);

                var selectGroup = new SelectGroup
                {
                    id = -category.ID,

                    // the select shows the texts as html (like the names of the forums)
                    text = HttpUtility.HtmlEncode(category.Name),
                    children = [.. forumsByCategory.Select(
                        x => new SelectOptions
                        {
                            id = x.Item.Item1.ID.ToString(),

                            // a sub forum is indented below its parent (per level)
                            text = x.Depth > 0
                                ? $"{string.Concat(Enumerable.Repeat("&nbsp;&nbsp;&nbsp;", x.Depth - 1))} - {HttpUtility.HtmlEncode(x.Item.Item1.Name)}"
                                : HttpUtility.HtmlEncode(x.Item.Item1.Name),
                            url = BoardContext.Current.Get<ILinkBuilder>().GetForumLink(x.Item.Item1)
                        })]
                };

                listDestination.Add(selectGroup);
            });

        return listDestination;
    }
}
