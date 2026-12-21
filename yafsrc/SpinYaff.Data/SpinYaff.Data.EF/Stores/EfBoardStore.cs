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

using SpinYaff.Core.Helpers;
using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The EF implementation of <see cref="IBoardStore"/> (50-08).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfBoardStore(IRepository<Board> repository, IYafDbContextFactory factory) : IBoardStore
{
    /// <inheritdoc />
    public async Task<int> CreateAsync(string boardName, string boardDescription, string boardEmail, string culture, string languageFile, string userName, string userEmail, string userKey, bool isHostAdmin, string rolePrefix)
    {
        // -- Board
        var newBoardId = await repository.InsertAsync(new Board { Name = boardName, Description = boardDescription });

        BoardContext.Current.GetRepository<Registry>().Save("culture", culture, newBoardId);
        BoardContext.Current.GetRepository<Registry>().Save("language", languageFile, newBoardId);

        // -- Rank
        var rankIdAdmin = await BoardContext.Current.GetRepository<Rank>().InsertAsync(
            new Rank
            {
                BoardID = newBoardId,
                Name = "Administration",
                Flags = 0,
                MinPosts = 0,
                Style = "color: #811334",
                SortOrder = 0
            });

        var rankIdGuest = await BoardContext.Current.GetRepository<Rank>().InsertAsync(
            new Rank
            {
                BoardID = newBoardId,
                Name = "Guest",
                Flags = 0,
                MinPosts = 0,
                SortOrder = 100
            });

        await BoardContext.Current.GetRepository<Rank>().InsertAsync(
            new Rank
            {
                BoardID = newBoardId,
                Name = "Newbie",

                // the start rank is on the ladder, the users are promoted to the next ranks (flags start + ladder)
                Flags = 3,
                MinPosts = 0,
                SortOrder = 3
            });

        await BoardContext.Current.GetRepository<Rank>().InsertAsync(
            new Rank
            {
                BoardID = newBoardId,
                Name = "Member",
                Flags = 2,
                MinPosts = 10,
                SortOrder = 2
            });

        await BoardContext.Current.GetRepository<Rank>().InsertAsync(
            new Rank
            {
                BoardID = newBoardId,
                Name = "Advanced Member",
                Flags = 2,
                MinPosts = 30,
                SortOrder = 1
            });

        // -- Achievement (the default achievements, their texts are in the language files)
        foreach (var achievement in AchievementDefaults.Create(newBoardId))
        {
            await BoardContext.Current.GetRepository<Achievement>().InsertAsync(achievement);
        }

        // -- AccessMask
        var adminAccessFlag = new AccessFlags
        {
            DeleteAccess = true,
            EditAccess = true,
            ModeratorAccess = true,
            PollAccess = true,
            PostAccess = true,
            PriorityAccess = true,
            ReadAccess = true,
            ReplyAccess = true,
            VoteAccess = true
        };

        var accessMaskIdAdmin = await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
            new AccessMask { BoardID = newBoardId, Name = "Admin Access", Flags = adminAccessFlag.BitValue, SortOrder = 4 });

        await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
            new AccessMask { BoardID = newBoardId, Name = "Moderator Access", Flags = adminAccessFlag.BitValue, SortOrder = 3 });

        var accessMaskIdMember = await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
            new AccessMask { BoardID = newBoardId, Name = "Member Access", Flags = 423, SortOrder = 2 });

        var accessMaskIdReadOnly = await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
            new AccessMask { BoardID = newBoardId, Name = "Read Only Access", Flags = 1, SortOrder = 1 });

        await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
            new AccessMask { BoardID = newBoardId, Name = "No Access", Flags = 0, SortOrder = 0 });

        // the default access mask of new forums is the member access of this board (the default of the
        // setting is the id of the first board)
        BoardContext.Current.GetRepository<Registry>().Save("ForumDefaultAccessMask", accessMaskIdMember, newBoardId);

        // -- Group
        var adminGroupFlag = new GroupFlags
        {
            IsAdmin = true,
            AllowUpload = true,
            AllowDownload = true
        };

        var groupIdAdmin = await BoardContext.Current.GetRepository<Group>().InsertAsync(
            new Group
            {
                BoardID = newBoardId,
                Name = $"{rolePrefix}Administrators",
                Flags = adminGroupFlag.BitValue,
                Style = "color: red",
                SortOrder = 0,
                UsrSigChars = 256,
                UsrSigBBCodes = "URL,IMG,SPOILER,QUOTE",
                UsrAlbums = 10,
                UsrAlbumImages = 120
            });

        var guestGroupFlag = new GroupFlags
        {
            IsGuest = true
        };

        var groupIdGuest = await BoardContext.Current.GetRepository<Group>().InsertAsync(
            new Group
            {
                BoardID = newBoardId,
                Name = "Guests",
                Flags = guestGroupFlag.BitValue,
                Style = "font-style: italic; font-weight: bold; color: #0c7333",
                SortOrder = 1,
                UsrSigChars = 0,
                UsrSigBBCodes = null,
                UsrAlbums = 0,
                UsrAlbumImages = 0
            });

        var memberGroupFlag = new GroupFlags
        {
            AllowDownload = true,
            IsStart = true
        };

        var groupIdMember = await BoardContext.Current.GetRepository<Group>().InsertAsync(
            new Group
            {
                BoardID = newBoardId,
                Name = $"{rolePrefix}Registered Users",
                Flags = memberGroupFlag.BitValue,
                SortOrder = 2,
                UsrSigChars = 128,
                UsrSigBBCodes = "URL,IMG,SPOILER,QUOTE",
                UsrAlbums = 5,
                UsrAlbumImages = 30
            });

        // -- User (GUEST)
        var userIdGuest = await BoardContext.Current.GetRepository<User>().InsertAsync(
            new User
            {
                BoardID = newBoardId,
                RankID = rankIdGuest,
                Name = "Guest",
                DisplayName = "Guest",
                Joined = DateTime.UtcNow,
                LastVisit = DateTime.UtcNow,
                NumPosts = 0,
                TimeZone = TimeZoneInfo.Local.Id,
                Email = boardEmail,
                Flags = 6,
                PageSize = 5
            });

        var userFlags = 2;

        if (isHostAdmin)
        {
            userFlags = 3;
        }

        // -- User (ADMIN)
        var adminUser = new User
        {
            BoardID = newBoardId,
            RankID = rankIdAdmin,
            Name = userName,
            DisplayName = userName,
            ProviderUserKey = userKey,
            Joined = DateTime.UtcNow,
            LastVisit = DateTime.UtcNow,
            NumPosts = 0,
            TimeZone = TimeZoneInfo.Local.Id,
            Email = userEmail,
            Flags = userFlags,
            PageSize = 5
        };

        adminUser.ID = await BoardContext.Current.GetRepository<User>().InsertAsync(adminUser);

        // -- UserGroup
        await BoardContext.Current.GetRepository<UserGroup>().InsertAsync(
            new UserGroup { UserID = adminUser.ID, GroupID = groupIdAdmin });

        await BoardContext.Current.GetRepository<UserGroup>().InsertAsync(
            new UserGroup { UserID = userIdGuest, GroupID = groupIdGuest });

        var categoryFlags = new CategoryFlags {IsActive = true};

        // -- Category
        var categoryId = await BoardContext.Current.GetRepository<Category>().InsertAsync(
            new Category { BoardID = newBoardId, Name = "Test Category", SortOrder = 1, Flags = categoryFlags.BitValue});

        // -- Forum
        var forum = new Forum
        {
            CategoryID = categoryId,
            Name = "Test Forum",
            Description = "A test forum",
            SortOrder = 1,
            NumTopics = 0,
            NumPosts = 0,
            Flags = 4
        };

        forum.ID = await BoardContext.Current.GetRepository<Forum>().InsertAsync(
            forum);

        // -- ForumAccess
        await BoardContext.Current.GetRepository<ForumAccess>().InsertAsync(
            new ForumAccess { GroupID = groupIdAdmin, ForumID = forum.ID, AccessMaskID = accessMaskIdAdmin });

        await BoardContext.Current.GetRepository<ForumAccess>().InsertAsync(
            new ForumAccess { GroupID = groupIdGuest, ForumID = forum.ID, AccessMaskID = accessMaskIdReadOnly });

        await BoardContext.Current.GetRepository<ForumAccess>().InsertAsync(
            new ForumAccess { GroupID = groupIdMember, ForumID = forum.ID, AccessMaskID = accessMaskIdMember });

        await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateUserStylesEvent(newBoardId));

        // -- Create Welcome Topic
        var messageFlags = new MessageFlags
        {
            IsHtml = false, IsBBCode = true, IsPersistent = true, IsApproved = true
        };

        await BoardContext.Current.GetRepository<Topic>().SaveNewAsync(
            forum,
            "🎉 Hello from SpinYaff",
            string.Empty,
            string.Empty,
            "Welcome to the New SpinYaff Installation",
            """
            😎 Thank you for installing SpinYaff, a fork of [url=https://github.com/YAFNET/YAFNET]YAF.NET[/url].

            If you found any issues or have problems use the GitHub Issue tracker on the [url=https://github.com/Seuntjie900/SpinYaff/issues]Project Site[/url]
            """,
            adminUser,
            0,
            userName,
            userName,
            BoardContext.Current.Get<IHttpContextAccessor>().HttpContext.GetUserRealIPAddress(),
            DateTime.UtcNow,
            messageFlags);

        return newBoardId;
    }

    /// <inheritdoc />
    public async Task<BoardStat> PostStatsAsync(int boardId, bool showNoCountPosts)
    {
        BoardStat data;

        await using (var context = factory.CreateDbContext())
        {
            // the stats are only read when the board has an approved post (OrmLite: one row of the newest post)
            var messages = from a in context.Set<Message>()
                           join b in context.Set<Topic>() on a.TopicID equals b.ID
                           join c in context.Set<Forum>() on b.ForumID equals c.ID
                           join d in context.Set<Category>() on c.CategoryID equals d.ID
                           where (a.Flags & 16) == 16 && (b.Flags & 8) != 8 && d.BoardID == boardId && (d.Flags & 1) == 1
                           select new { a.Posted, ForumFlags = c.Flags };

            if (!showNoCountPosts)
            {
                messages = messages.Where(x => (x.ForumFlags & 4) != 4);
            }

            // -- count Posts
            var posts = from a in context.Set<Message>()
                        join b in context.Set<Topic>() on a.TopicID equals b.ID
                        join c in context.Set<Forum>() on b.ForumID equals c.ID
                        join d in context.Set<Category>() on c.CategoryID equals d.ID
                        where (a.Flags & 8) != 8 && (b.Flags & 8) != 8 && d.BoardID == boardId && (d.Flags & 1) == 1
                        select a.ID;

            // -- count Topics
            var topics = from a in context.Set<Topic>()
                         join b in context.Set<Forum>() on a.ForumID equals b.ID
                         join c in context.Set<Category>() on b.CategoryID equals c.ID
                         where (a.Flags & 8) != 8 && a.NumPosts > 0 && c.BoardID == boardId && (c.Flags & 1) == 1
                         select a.ID;

            // -- count Forums
            var forums = from a in context.Set<Forum>()
                         join b in context.Set<Category>() on a.CategoryID equals b.ID
                         where b.BoardID == boardId
                         select a.ID;

            data = await messages.OrderByDescending(x => x.Posted).Select(
                       x => new BoardStat { Posts = posts.Count(), Topics = topics.Count(), Forums = forums.Count() })
                       .FirstOrDefaultAsync();
        }

        return data ?? await repository.StatsAsync(boardId);
    }

    /// <inheritdoc />
    public void Save(int boardId, string name, string description, string languageFile, string culture)
    {
        BoardContext.Current.GetRepository<Registry>().Save("culture", culture, boardId);
        BoardContext.Current.GetRepository<Registry>().Save("language", languageFile, boardId);

        repository.UpdateOnly(() => new Board { Name = name, Description = description }, board => board.ID == boardId);
    }

    /// <inheritdoc />
    public async Task<BoardStat> StatsAsync(int boardId)
    {
        await using var context = factory.CreateDbContext();

        // -- count Posts
        var posts = await (from a in context.Set<Message>()
                           join b in context.Set<Topic>() on a.TopicID equals b.ID
                           join c in context.Set<Forum>() on b.ForumID equals c.ID
                           join d in context.Set<Category>() on c.CategoryID equals d.ID
                           where (a.Flags & 8) != 8 && (b.Flags & 8) != 8 && d.BoardID == boardId && (d.Flags & 1) == 1
                           select a.ID).CountAsync();

        // -- count Topics
        var topics = await (from a in context.Set<Topic>()
                            join b in context.Set<Forum>() on a.ForumID equals b.ID
                            join c in context.Set<Category>() on b.CategoryID equals c.ID
                            where (a.Flags & 8) != 8 && a.NumPosts > 0 && (c.Flags & 1) == 1 && c.BoardID == boardId
                            select a.ID).CountAsync();

        // -- count Forums
        var forums = await (from a in context.Set<Forum>()
                            join b in context.Set<Category>() on a.CategoryID equals b.ID
                            where b.BoardID == boardId
                            select a.ID).CountAsync();

        // -- count Users (the approved users, without the guests and the deleted users), the first join date
        var users = context.Set<User>().Where(
            u => u.BoardID == boardId && (u.Flags & 4) != 4 && (u.Flags & 32) != 32 && (u.Flags & 2) == 2);

        var userCount = await users.CountAsync();
        var boardStart = await users.MinAsync(u => (DateTime?)u.Joined);

        // -- count Categories
        var categories = await context.Set<Category>().CountAsync(x => x.BoardID == boardId);

        return new BoardStat
        {
            Categories = categories,
            Posts = posts,
            Forums = forums,
            Topics = topics,
            Users = userCount,
            BoardStart = boardStart ?? default
        };
    }

    /// <inheritdoc />
    public async Task DeleteBoardAsync(int boardId)
    {
        // --- the links of extensions to the topics and attachments of the board
        await BoardContext.Current.GetRepository<ExternalLink>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<CannedReply>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<ModerationAction>().DeleteAsync(x => x.BoardID == boardId);

        var settingsVersions = (await BoardContext.Current.GetRepository<SettingsVersion>().GetAsync(x => x.BoardID == boardId))
            .Select(x => x.ID).ToList();

        if (settingsVersions.Count > 0)
        {
            await BoardContext.Current.GetRepository<SettingsChange>()
                .DeleteAsync(x => settingsVersions.Contains(x.SettingsVersionID));
            await BoardContext.Current.GetRepository<SettingsVersion>().DeleteAsync(x => x.BoardID == boardId);
        }


        // --- Delete all forums of the board
        var forums = BoardContext.Current.GetRepository<Forum>().ListAll(boardId);

        foreach (var f in forums)
        {
            await BoardContext.Current.GetRepository<Forum>().DeleteAsync(f.Item2.ID);
        }

        // --- Delete user(s)
        var users = await BoardContext.Current.GetRepository<User>().GetAsync(u => u.BoardID == boardId);

        foreach (var user in users)
        {
            await BoardContext.Current.GetRepository<User>().DeleteAsync(user);
        }

        // --- Delete Group
        var groups = await BoardContext.Current.GetRepository<Group>().GetAsync(g => g.BoardID == boardId);

        foreach (var groupId in groups.Select(g => g.ID))
        {
            await BoardContext.Current.GetRepository<GroupMedal>().DeleteAsync(x => x.GroupID == groupId);
            await BoardContext.Current.GetRepository<GroupPageAccess>().DeleteAsync(x => x.GroupID == groupId);
            await BoardContext.Current.GetRepository<ForumAccess>().DeleteAsync(x => x.GroupID == groupId);
            await BoardContext.Current.GetRepository<UserGroup>().DeleteAsync(x => x.GroupID == groupId);
            await BoardContext.Current.GetRepository<Group>().DeleteAsync(x => x.ID == groupId);
        }

        await BoardContext.Current.GetRepository<Category>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<ActiveAccess>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<Active>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<Rank>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<AccessMask>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<BBCode>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<Medal>().DeleteAsync(x => x.BoardID == boardId);

        // the awards of the users are deleted with the users
        await BoardContext.Current.GetRepository<Achievement>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<ReplaceWords>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<SpamWords>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<BannedIP>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<BannedName>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<BannedEmail>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<BannedCountry>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<BannedUserAgent>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<Tag>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<ProfileDefinition>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<DeviceSubscription>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<Registry>().DeleteAsync(x => x.BoardID == boardId);
        await BoardContext.Current.GetRepository<EventLog>().DeleteAsync(x => x.BoardID == boardId);

        await repository.DeleteAsync(x => x.ID == boardId);
    }

    /// <inheritdoc />
    public async Task<List<int>> GetAllBoardIdsAsync()
    {
        await using var context = factory.CreateDbContext();

        return await context.Set<Board>().Select(x => x.ID).ToListAsync();
    }
}
