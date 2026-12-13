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
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
///     The EF implementation of <see cref="IPageLoadStore"/> (50-08).
/// </summary>
internal class EfPageLoadStore : IPageLoadStore, IHaveServiceLocator
{
    /// <summary>
    /// The context factory.
    /// </summary>
    private readonly IYafDbContextFactory factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfPageLoadStore"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    /// <param name="boardSettings">
    /// The board settings.
    /// </param>
    /// <param name="dataCache">
    /// The data cache.
    /// </param>
    /// <param name="factory">
    /// The context factory.
    /// </param>
    public EfPageLoadStore(
        IServiceLocator serviceLocator,
        BoardSettings boardSettings,
        IDataCache dataCache,
        IYafDbContextFactory factory)
    {
        this.factory = factory;
        this.ServiceLocator = serviceLocator;
        this.BoardSettings = boardSettings;
        this.DataCache = dataCache;
    }

    /// <summary>
    /// Gets or sets the board settings.
    /// </summary>
    /// <value>
    /// The board settings.
    /// </value>
    public BoardSettings BoardSettings { get; set; }

    /// <summary>
    ///     Gets or sets DataCache.
    /// </summary>
    public IDataCache DataCache { get; set; }

    /// <summary>
    ///     Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    ///     The user lazy data.
    /// </summary>
    /// <param name="userId"> The user ID. </param>
    /// <returns> Returns the Active User </returns>
    public Task<UserLazyData> ActiveUserLazyDataAsync(int userId)
    {
        // get a row with user lazy data...
        return this.DataCache.GetOrSetAsync(
            string.Format(Constants.Cache.ActiveUserLazyData, userId),
            () =>
                this.GetRepository<User>().LazyDataAsync(
                    userId,
                    BoardContext.Current.PageBoardID,
                    this.BoardSettings.EnableBuddyList,
                    this.BoardSettings.AllowPrivateMessages,
                    this.BoardSettings.EnableAlbum),
            TimeSpan.FromMinutes(this.BoardSettings.ActiveUserLazyDataCacheTimeout));
    }

    /// <summary>
    /// Returns the layout of the board
    /// </summary>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="pageIndex">
    /// The Current Page Index
    /// </param>
    /// <param name="pageSize">
    /// The Number of items to retrieve.
    /// </param>
    /// <param name="categoryId">
    /// The category Id.
    /// </param>
    /// <param name="parentId">
    /// The parent Id.
    /// </param>
    /// <returns>
    /// The <see cref="Tuple"/>.
    /// </returns>
    public async Task<List<ForumRead>> BoardLayoutAsync(
        int boardId,
        int userId,
        int pageIndex,
        int pageSize,
        int? categoryId,
        int? parentId)
    {
        try
        {
            if (categoryId is 0)
            {
                categoryId = null;
            }

            return await this.GetRepository<Forum>().ListReadAsync(
                boardId,
                userId,
                categoryId,
                parentId,
                this.BoardSettings.UseReadTrackingByDatabase,
                pageIndex,
                pageSize);
        }
        catch (Exception ex)
        {
            // the page shows no forums, the reason is in the event log
            BoardContext.Current.Get<ILogger<EfPageLoadStore>>().Error(ex, "Loading the forums of the board failed");

            return [];
        }
    }

    /// <summary>
    /// The Page Load as Data Row
    /// </summary>
    /// <param name="sessionId">
    /// The session id.
    /// </param>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="userKey">
    /// The user key.
    /// </param>
    /// <param name="ip">
    /// The IP Address.
    /// </param>
    /// <param name="path">
    ///  The portion of the request path that identifies the requested resource.
    /// </param>
    /// <param name="referer">
    /// The referer.
    /// </param>
    /// <param name="country">
    /// The country.
    /// </param>
    /// <param name="forumPage">
    /// The forum page name.
    /// </param>
    /// <param name="browser">
    /// The browser.
    /// </param>
    /// <param name="platform">
    /// The platform.
    /// </param>
    /// <param name="userAgent">
    /// The user agent string.
    /// </param>
    /// <param name="categoryId">
    /// The category Id.
    /// </param>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="messageId">
    /// The message Id.
    /// </param>
    /// <param name="isCrawler">
    /// The is Crawler.
    /// </param>
    /// <param name="doNotTrack">
    /// The do Not Track.
    /// </param>
    /// <param name="keepLocation">
    /// Whether the request is no visit of a page: only the last activity is updated.
    /// </param>
    /// <returns>
    /// The <see cref="PageLoad"/>.
    /// </returns>
    public Tuple<PageLoad, User, Category, Forum, Topic, Message> GetPageLoad(
        string sessionId,
        int boardId,
        string userKey,
        string ip,
        string path,
        string referer,
        string country,
        string forumPage,
        string browser,
        string platform,
        string userAgent,
        int? categoryId,
        int? forumId,
        int? topicId,
        int? messageId,
        bool isCrawler,
        bool doNotTrack,
        bool keepLocation = false)
    {
        int userId;
        bool isGuest;
        DateTime? previousVisit = null;
        User currentUser;
        var activeUpdate = false;

        // -- set IsActiveNow ActiveFlag - it's a default
        var activeFlags = new ActiveFlags { IsActiveNow = true };

        // -- find a guest id should do it every time to be sure that guest access rights are in ActiveAccess table
        var guestUser = this.Get<IAspNetUsersHelper>().GuestUser(boardId);

        if (userKey == null)
        {
            currentUser = guestUser;

            // -- this is a guest
            userId = guestUser.ID;
            previousVisit = guestUser.LastVisit;
            isGuest = true;

            // -- set IsGuest ActiveFlag  1 | 2
            activeFlags.IsGuest = true;

            // -- crawlers are always guests
            if (isCrawler)
            {
                // -- set IsCrawler ActiveFlag
                activeFlags.IsCrawler = true;
            }
        }
        else
        {
            currentUser = this.GetRepository<User>()
                .GetSingle(u => u.BoardID == boardId && u.ProviderUserKey == userKey);

            if (currentUser != null)
            {
                userId = currentUser.ID;

                isGuest = false;

                // make sure that registered users are not crawlers
                isCrawler = false;

                // -- set IsRegistered ActiveFlag
                activeFlags.IsRegistered = true;
            }
            else
            {
                currentUser = guestUser;

                // -- this is a guest
                userId = guestUser.ID;
                previousVisit = guestUser.LastVisit;
                isGuest = true;

                // -- set IsGuest ActiveFlag  1 | 2
                activeFlags = 3;

                // -- crawlers are always guests
                if (isCrawler)
                {
                    // -- set IsCrawler ActiveFlag
                    activeFlags.IsCrawler = true;
                }
            }
        }

        // -- Check valid ForumID
        var forum = forumId is > 0 ? this.GetRepository<Forum>().GetById(forumId.Value) : null;

        if (forum == null)
        {
            forumId = null;
        }

        // -- Check valid CategoryID
        var category = categoryId is > 0 ? this.GetRepository<Category>().GetById(categoryId.Value) : null;

        if (category == null)
        {
            categoryId = null;
        }

        // -- Check valid MessageID
        if (messageId is 0)
        {
            messageId = null;
        }

        // -- Check valid TopicID
        if (topicId is 0)
        {
            topicId = null;
        }

        Topic topic = null;
        Message message = null;

        // -- update active access
        // -- ensure that access right are in place
        this.GetRepository<ActiveAccess>().InsertPageAccess(boardId, userId, isGuest);

        if (userId != guestUser.ID)
        {
            // -- ensure that guest access right are in place
            this.GetRepository<ActiveAccess>().InsertPageAccess(boardId, guestUser.ID, true);
        }

        // -- find the ForumID/TopicID of the message (also when the request sends others: the access is
        // -- checked for the forum, a forum id of another forum must not give access to the message/topic)
        if (messageId.HasValue)
        {
            var id = messageId.Value;

            using var context = this.factory.CreateDbContext();

            var result = (from m in context.Set<Message>()
                          join t in context.Set<Topic>() on m.TopicID equals t.ID
                          join f in context.Set<Forum>() on t.ForumID equals f.ID
                          join c in context.Set<Category>() on f.CategoryID equals c.ID
                          where m.ID == id && c.BoardID == boardId && (c.Flags & 1) == 1
                          select new { Item1 = m, Item2 = t, Item3 = f, Item4 = c }).FirstOrDefault();


            if (result != null)
            {
                message = result.Item1;

                categoryId = result.Item3.CategoryID;
                category = result.Item4;

                forumId = result.Item3.ID;
                forum = result.Item3;

                topicId = result.Item1.TopicID;
                topic = result.Item2;
            }
        }

        if (topicId.HasValue && topic is null)
        {
            var id = topicId.Value;

            using var context = this.factory.CreateDbContext();

            var result = (from t in context.Set<Topic>()
                          join f in context.Set<Forum>() on t.ForumID equals f.ID
                          join c in context.Set<Category>() on f.CategoryID equals c.ID
                          where t.ID == id && c.BoardID == boardId && (c.Flags & 1) == 1
                          select new { Item1 = t, Item2 = f, Item3 = c }).FirstOrDefault();


            if (result != null)
            {
                categoryId = result.Item2.CategoryID;
                category = result.Item3;

                forumId = result.Item1.ForumID;
                forum = result.Item2;

                topic = result.Item1;
            }
            else
            {
                topicId = null;
            }
        }

        if (forumId.HasValue && !categoryId.HasValue)
        {
            var id = forumId.Value;

            using var context = this.factory.CreateDbContext();

            var result = (from f in context.Set<Forum>()
                          join c in context.Set<Category>() on f.CategoryID equals c.ID
                          where f.ID == id && c.BoardID == boardId
                          select c).FirstOrDefault();


            if (result != null)
            {
                category = result;
            }
            else
            {
                forumId = null;
            }
        }

        // -- get previous visit
        if (!isGuest)
        {
            previousVisit = currentUser.LastVisit;

            if (forumId is null or 0)
            {
                // -- update last visit
                this.GetRepository<User>().UpdateOnly(
                    () => new User { LastVisit = DateTime.UtcNow, IP = ip },
                    u => u.ID == userId);
            }
        }

        if (!doNotTrack)
        {
            void UpdateSession()
            {
                // a request that is no visit of a page (e.g. the hover card of a user name) keeps the location of the
                // last page (the user stays in "users browsing this topic")
                if (keepLocation)
                {
                    this.GetRepository<Active>().UpdateOnly(
                        () => new Active {
                            UserID = userId,
                            IP = ip,
                            LastActive = DateTime.UtcNow,
                            Browser = browser,
                            Platform = platform,
                            UserAgent = userAgent,
                            Flags = activeFlags.BitValue
                        },
                        a => a.SessionID == sessionId && a.BoardID == boardId);

                    return;
                }

                this.GetRepository<Active>().UpdateOnly(
                    () => new Active {
                        UserID = userId,
                        IP = ip,
                        LastActive = DateTime.UtcNow,
                        Referer = referer,
                        Path = path,
                        Country = country,
                        ForumID = forumId,
                        TopicID = topicId,
                        Browser = browser,
                        Platform = platform,
                        UserAgent = userAgent,
                        ForumPage = forumPage,
                        Flags = activeFlags.BitValue
                    },
                    a => a.SessionID == sessionId && a.BoardID == boardId);
            }

            // -- crawlers send a new session id with every request, they are found by browser and ip
            var exists = isCrawler
                ? this.GetRepository<Active>().Exists(
                    x => x.BoardID == boardId && x.Browser == browser && x.IP == ip && (x.Flags & 8) == 8)
                : this.GetRepository<Active>().Exists(x => x.BoardID == boardId && x.SessionID == sessionId);

            if (exists)
            {
                if (!isCrawler)
                {
                    // -- user is not a crawler - use his session id
                    UpdateSession();
                }
                else
                {
                    // -- search crawler by other parameters then session id
                    this.GetRepository<Active>().UpdateOnly(
                        () => new Active {
                            UserID = userId,
                            IP = ip,
                            LastActive = DateTime.UtcNow,
                            Referer = referer,
                            Path = path,
                            Country = country,
                            ForumID = forumId,
                            TopicID = topicId,
                            Browser = browser,
                            Platform = platform,
                            UserAgent = userAgent,
                            ForumPage = forumPage,
                            Flags = activeFlags.BitValue
                        },
                        a => a.Browser == browser && a.IP == ip && a.BoardID == boardId && (a.Flags & 8) == 8);
                }
            }
            else
            {
                try
                {
                    // -- we set @ActiveFlags ready flags
                    this.GetRepository<Active>().Insert(
                        new Active {
                            UserID = userId,
                            SessionID = sessionId,
                            BoardID = boardId,
                            IP = ip,
                            Login = DateTime.UtcNow,
                            LastActive = DateTime.UtcNow,
                            Referer = referer,
                            Path = path,
                            Country = country,
                            ForumID = forumId,
                            TopicID = topicId,
                            Browser = browser,
                            Platform = platform,
                            UserAgent = userAgent,
                            ForumPage = forumPage,
                            Flags = activeFlags.BitValue
                        });
                }
                catch (Exception exception) when (exception is DbException or DbUpdateException
                                                  && !isCrawler && this.GetRepository<Active>().Exists(
                                                      x => x.BoardID == boardId && x.SessionID == sessionId))
                {
                    // EF reports the unique key of the session as a DbUpdateException (the DbException is inside it)
                    // -- a parallel request of the same session (e.g. the first page and its requests)
                    // -- inserted the row after the check above
                    UpdateSession();
                }

                // -- update max user stats
                this.GetRepository<Registry>().UpdateMaxStats(boardId);

                // -- parameter to update active users cache if this is a new user
                if (!isGuest)
                {
                    activeUpdate = true;
                }
            }

            // -- remove duplicate users
            if (!isGuest)
            {
                this.GetRepository<Active>().Delete(
                    x => x.UserID == userId && x.BoardID == boardId && x.SessionID != sessionId);
            }
        }

        // -- return information
        var pageLoad = this.SelectPageLoad(userId, forumId, activeUpdate, previousVisit, isCrawler, guestUser.ID);

        if (pageLoad is null)
        {
            // -- the access rows were cleared (by a change of the groups/access masks) after they were checked
            this.GetRepository<ActiveAccess>().InsertPageAccess(boardId, userId, isGuest);

            pageLoad = this.SelectPageLoad(userId, forumId, activeUpdate, previousVisit, isCrawler, guestUser.ID);
        }

        return Tuple.Create(pageLoad, currentUser, category, forum, topic, message);
    }

    /// <summary>
    /// Selects the page load data (the access rights) of the user.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="activeUpdate">if set to <c>true</c> the active users cache needs to be updated.</param>
    /// <param name="previousVisit">The previous visit.</param>
    /// <param name="isCrawler">if set to <c>true</c> the user is a crawler.</param>
    /// <param name="guestUserId">The guest user identifier.</param>
    /// <returns>Returns the page load data, or null if the user has no access rows.</returns>
    private PageLoad SelectPageLoad(
        int userId,
        int? forumId,
        bool activeUpdate,
        DateTime? previousVisit,
        bool isCrawler,
        int guestUserId)
    {
        using var context = this.factory.CreateDbContext();

        var forum = forumId ?? 0;

        // one query, as the OrmLite version: the other values are sub queries
        return context.Set<ActiveAccess>().Where(x => x.UserID == userId && x.ForumID == forum).Select(
            x => new PageLoad
            {
                ActiveUpdate = activeUpdate,
                PreviousVisit = previousVisit,
                DeleteAccess = x.DeleteAccess,
                EditAccess = x.EditAccess,
                IsAdmin = x.IsAdmin,
                IsForumModerator = x.IsForumModerator,
                IsGuestX = x.IsGuestX,
                LastActive = x.LastActive,
                ModeratorAccess = x.ModeratorAccess,
                PollAccess = x.PollAccess,
                PostAccess = x.PostAccess,
                PriorityAccess = x.PriorityAccess,
                ReadAccess = x.ReadAccess,
                ReplyAccess = x.ReplyAccess,
                UserID = x.UserID,
                VoteAccess = x.VoteAccess,
                IsModeratorAny = context.Set<ActiveAccess>().Any(a => a.UserID == userId && a.ModeratorAccess),
                IsCrawler = isCrawler,
                GuestUserID = guestUserId,
                UploadAccess = (from a in context.Set<UserGroup>()
                                join b in context.Set<Group>() on a.GroupID equals b.ID
                                where (b.Flags & 64) == 64 && a.UserID == userId
                                select a).Any(),
                DownloadAccess = (from a in context.Set<UserGroup>()
                                  join b in context.Set<Group>() on a.GroupID equals b.ID
                                  where (b.Flags & 128) == 128 && a.UserID == userId
                                  select a).Any(),
                LastPosted = context.Set<Message>().Where(a => a.UserID == userId).OrderByDescending(a => a.Posted)
                    .Select(a => (DateTime?)a.Posted).FirstOrDefault()
            }).FirstOrDefault();
    }

    /// <summary>
    /// Get topics for digest mail
    /// </summary>
    /// <param name="boardId"> The board Id. </param>
    /// <param name="userId"> The user Id. </param>
    /// <param name="timeFrame"> The time Frame. </param>
    /// <param name="maxCount"> The max Count. </param>
    /// <returns> The get simple forum topic. </returns>
    public List<PagedTopic> GetDigestTopics(int boardId, int userId, DateTime timeFrame, int maxCount)
    {
        // If the user is not logged in (Active Access Table is empty), we need to make sure the Active Access Tables are set
        this.GetRepository<ActiveAccess>().InsertPageAccess(boardId, userId, false);

        var forums = this.GetRepository<Forum>().ListAllWithAccess(boardId, userId);

        var topics = new List<PagedTopic>();

        // get topics for all forums...
        forums.ForEach(
            forum =>
                {
                    var forum1 = forum.Item1;

                    // add topics
                    var forumTopics = this.GetRepository<Topic>().ListPaged(
                        forum1.ID,
                        userId,
                        timeFrame,
                        0,
                        maxCount,
                        false);

                    // filter first...
                    topics.AddRange([.. forumTopics.Where(x => x.LastPosted >= timeFrame)]);
                });

        return topics;
    }

    /// <summary>
    ///     Get all moderators by Groups and User
    /// </summary>
    /// <returns> Returns the Moderator List </returns>
    public Task<List<SimpleModerator>> GetModeratorsAsync()
    {
        return this.DataCache.GetOrSetAsync(
            Constants.Cache.ForumModerators,
            () => this.GetRepository<User>().GetForumModeratorsAsync(),
            TimeSpan.FromMinutes(this.Get<BoardSettings>().BoardModeratorsCacheTimeout));
    }
}