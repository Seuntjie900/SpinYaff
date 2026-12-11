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

namespace SpinYaff.Core.Services.Profiles;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Configuration;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The read side of the members (moved from the user profile, account, team, active users and members pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class MemberQueryService : IMemberQueryService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MemberQueryService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public MemberQueryService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public List<Group> GetGroups(int userId)
    {
        return this.GetRepository<UserGroup>().List(userId);
    }

    /// <inheritdoc />
    public (int Posts, string ThanksReceived) GetThanksReceived(int userId)
    {
        return this.GetRepository<Thanks>().ThanksToUser(userId);
    }

    /// <inheritdoc />
    public List<Tuple<Message, Topic, User>> GetLastPosts(IForumActor viewer, int userId, int count)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        // the list joins the access of the viewer (filled for the current user by the page load)
        this.GetRepository<ActiveAccess>().InsertPageAccess(viewer.BoardId, viewer.UserId, viewer.IsGuest);

        return this.GetRepository<Message>().GetAllUserMessagesWithAccess(viewer.BoardId, userId, viewer.UserId, count);
    }

    /// <inheritdoc />
    public List<UserAlbum> GetAlbums(int userId, int pageIndex, int pageSize)
    {
        return this.GetRepository<UserAlbum>().ListByUserPaged(userId, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public List<BuddyUser> GetFriends(int userId)
    {
        return this.GetRepository<Buddy>().GetAllFriends(userId);
    }

    /// <inheritdoc />
    public bool HasFriend(int userId, int friendId)
    {
        return this.GetRepository<Buddy>().Exists(b => b.FromUserID == userId && b.ToUserID == friendId && b.Approved);
    }

    /// <inheritdoc />
    public List<Tuple<ProfileCustom, ProfileDefinition>> GetCustomProfile(int userId)
    {
        return this.Get<IDataCache>().GetOrSet(
            string.Format(Constants.Cache.UserCustomProfileData, userId),
            () => this.GetRepository<ProfileCustom>().ListByUser(userId));
    }

    /// <inheritdoc />
    public List<Tuple<Activity, Topic>> GetTimeline(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Activity>().Timeline(actor.UserId);
    }

    /// <inheritdoc />
    public async Task<List<User>> GetTeamAdminsAsync()
    {
        var adminList = await this.Get<IDataCache>().GetOrSetAsync(
            Constants.Cache.BoardAdmins,
            () => this.GetRepository<User>().ListAdminsAsync(),
            TimeSpan.FromMinutes(this.Get<BoardSettings>().BoardModeratorsCacheTimeout));

        // disabled or not approved accounts are not shown in the team
        return [.. adminList.Where(u => u.UserFlags.IsApproved && !u.UserFlags.IsDeleted)];
    }

    /// <inheritdoc />
    public async Task<List<SimpleModerator>> GetTeamModeratorsAsync(IForumActor viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        var moderators = await this.Get<DataBroker>().GetModeratorsAsync();

        // only the forums the user can read (the names of hidden forums are not shown)
        var readableForums = (await this.GetRepository<VAccess>().GetAsync(v => v.UserID == viewer.UserId && v.ReadAccess > 0))
            .Select(v => v.ForumID).ToHashSet();

        var modsSorted = new List<SimpleModerator>();

        moderators.ForEach(
            mod =>
            {
                // Check if Mod is already in modsSorted
                if (modsSorted.Find(s => s.Name.Equals(mod.Name) && s.ModeratorID.Equals(mod.ModeratorID)) != null)
                {
                    return;
                }

                // Get All Items from that MOD
                var modList = moderators.Where(m => m.Name.Equals(mod.Name) && readableForums.Contains(m.ForumID)).ToList();
                var forumsCount = modList.Count;

                if (forumsCount == 0)
                {
                    return;
                }

                // a copy, the moderators list is cached for all users
                var sortedMod = new SimpleModerator
                                {
                                    ForumID = mod.ForumID,
                                    ParentID = mod.ParentID,
                                    ForumName = mod.ForumName,
                                    CategoryID = mod.CategoryID,
                                    CategoryName = mod.CategoryName,
                                    ModeratorID = mod.ModeratorID,
                                    Name = mod.Name,
                                    Email = mod.Email,
                                    ModeratorBlockFlags = mod.ModeratorBlockFlags,
                                    UserBlockFlags = mod.UserBlockFlags,
                                    Avatar = mod.Avatar,
                                    AvatarImage = mod.AvatarImage,
                                    DisplayName = mod.DisplayName,
                                    Style = mod.Style,
                                    Suspended = mod.Suspended,
                                    ForumIDs = new ModeratorsForums[forumsCount]
                                };

                for (var i = 0; i < forumsCount; i++)
                {
                    sortedMod.ForumIDs[i] = new ModeratorsForums
                                            {
                                                CategoryID = modList[i].CategoryID,
                                                CategoryName = modList[i].CategoryName,
                                                ParentID = modList[i].ParentID,
                                                ForumID = modList[i].ForumID,
                                                ForumName = modList[i].ForumName
                                            };
                }

                modsSorted.Add(sortedMod);
            });

        return modsSorted;
    }

    /// <inheritdoc />
    public async Task<Forum> GetReadableForumAsync(IForumActor viewer, int forumId)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        if (!await this.GetRepository<VAccess>().ExistsAsync(
                v => v.UserID == viewer.UserId && v.ForumID == forumId && v.ReadAccess > 0))
        {
            return null;
        }

        return await this.GetRepository<Forum>().GetByIdAsync(forumId);
    }

    /// <inheritdoc />
    public List<ActiveUser> GetActiveUsers(
        IForumActor viewer,
        bool showGuests,
        bool showCrawlers,
        int pageIndex,
        int pageSize,
        bool guestsOnly = false,
        bool hiddenOnly = false,
        bool hideHidden = false)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        // the list takes the page number
        return this.GetRepository<Active>().ListUsersPaged(
            viewer.UserId,
            showGuests,
            showCrawlers,
            pageIndex + 1,
            pageSize,
            guestsOnly,
            hiddenOnly,
            hideHidden);
    }

    /// <inheritdoc />
    public IList<Rank> GetRanks()
    {
        return this.GetRepository<Rank>().GetByBoardId();
    }

    /// <inheritdoc />
    public IList<Group> GetBoardGroups()
    {
        return this.GetRepository<Group>().GetByBoardId();
    }

    /// <inheritdoc />
    public User GetUser(int userId)
    {
        return this.GetRepository<User>().GetById(userId);
    }

    /// <inheritdoc />
    public Task<List<User>> FindUsersAsync(IForumActor actor, string prefix)
    {
        var boardId = actor.BoardId;

        return this.Get<BoardSettings>().EnableDisplayName
                   ? this.GetRepository<User>().GetAsync(
                       user => user.BoardID == boardId && user.DisplayName.StartsWith(prefix))
                   : this.GetRepository<User>().GetAsync(user => user.BoardID == boardId && user.Name.StartsWith(prefix));
    }

    /// <inheritdoc />
    public List<ActiveUser> GetOnlineUsers()
    {
        return this.Get<IDataCache>().GetOrSet(
            Constants.Cache.UsersOnlineStatus,
            () => this.GetRepository<Active>().List(
                this.Get<BoardSettings>().ShowCrawlersInActiveList,
                this.Get<BoardSettings>().ActiveListTime),
            TimeSpan.FromMilliseconds(this.Get<BoardSettings>().OnlineStatusCacheTimeout));
    }

    /// <inheritdoc />
    public Task<List<Active>> GetBoardActiveAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var boardId = actor.BoardId;

        return this.GetRepository<Active>().GetAsync(a => a.BoardID == boardId);
    }

    /// <inheritdoc />
    public Task<List<User>> GetRecentRegistrationsAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.Get<IDataCache>().GetOrSetAsync(
            Constants.Cache.RegisteredUsersByMonth,
            () => this.GetRepository<User>().GetRegisteredUsersByMonthAsync(actor.BoardId));
    }

    /// <inheritdoc />
    public Task<User> GetUserAsync(int userId)
    {
        return this.GetRepository<User>().GetByIdAsync(userId);
    }

    /// <inheritdoc />
    public int CountAlbums(int userId)
    {
        return this.GetRepository<UserAlbum>().ListByUser(userId).Count;
    }

    /// <inheritdoc />
    public long GetThanksFromUser(int userId)
    {
        return this.GetRepository<Thanks>().ThanksFromUser(userId);
    }

    /// <inheritdoc />
    public List<ActiveUser> GetForumActiveUsers(int forumId)
    {
        return this.GetRepository<Active>().ListForum(forumId);
    }

    /// <inheritdoc />
    public List<ActiveUser> GetTopicActiveUsers(int topicId)
    {
        return this.GetRepository<Active>().ListTopic(topicId);
    }
}
