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

// the expressions are translated to SQL by OrmLite, they are moved unchanged (50-01)
#pragma warning disable S1125

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.IO;
using System.Linq.Expressions;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The EF implementation of <see cref="IUserStore"/> (50-08).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfUserStore(IRepository<User> repository, IYafDbContextFactory factory) : IUserStore
{
    /// <inheritdoc />
    public async Task PromoteAsync(int userId)
    {
        // -- Get user and rank information
        var rankInfo = await BoardContext.Current.GetRepository<Rank>().GetUserAndRankAsync(userId);

        if (!rankInfo.Item2.RankFlags.IsLadder)
        {
            // -- If user isn't member of a ladder rank, exit
            return;
        }

        Rank newRank;

        // -- does user have rank from his board?
        if (rankInfo.Item2.BoardID != rankInfo.Item1.BoardID)
        {
            // -- get the highest rank of the board of the user
            var result = await BoardContext.Current.GetRepository<Rank>().GetAsync(x =>
                x.BoardID == rankInfo.Item1.BoardID && (x.Flags & 2) == 2 &&
                x.MinPosts <= rankInfo.Item1.NumPosts);

            newRank = result.MaxBy(x => x.MinPosts);
        }
        else
        {
            // -- See if user got enough posts for next ladder group
            var result = await BoardContext.Current.GetRepository<Rank>().GetAsync(x =>
                x.BoardID == rankInfo.Item2.BoardID && (x.Flags & 2) == 2 &&
                x.MinPosts <= rankInfo.Item1.NumPosts && x.MinPosts > rankInfo.Item2.MinPosts);

            newRank = result.MaxBy(x => x.MinPosts);
        }

        if (newRank != null)
        {
            await repository.UpdateOnlyAsync(() => new User { RankID = newRank.ID }, u => u.ID == userId);

            // the style of the new rank
            await repository.UpdateStyleAsync(userId);
        }
    }

    /// <inheritdoc />
    public async Task UpdateStylesAsync(int boardId)
    {
        var users = await repository.GetAsync(u => u.BoardID == boardId);

        foreach (var user in users)
        {
            await repository.UpdateStyleAsync(user.ID);
        }
    }

    /// <inheritdoc />
    public async Task UpdateStyleAsync(int userId)
    {
        var groupStyle = await BoardContext.Current.GetRepository<UserGroup>().GetGroupStyleForUserAsync(userId);
        var rankStyle = await BoardContext.Current.GetRepository<Rank>().GetRankStyleForUserAsync(userId);

        // also without a group or rank style: an old style (e.g. of a group the user was removed from) is cleared
        var style = rankStyle.IsSet() ? rankStyle : null;

        if (groupStyle.IsSet())
        {
            style = groupStyle;
        }

        await repository.UpdateOnlyAsync(() => new User { UserStyle = style }, u => u.ID == userId);
    }

    /// <inheritdoc />
    public Task<long> BoardMembersAsync(int boardId)
    {
        return repository.CountAsync(u =>
            u.BoardID == boardId && (u.Flags & 4) != 4 && (u.Flags & 32) != 32 && (u.Flags & 2) == 2);
    }

    /// <inheritdoc />
    public List<string> GetMemberInitials(int boardId)
    {
        using var context = factory.CreateDbContext();

        var members = context.Set<User>().Where(
            u => u.BoardID == boardId && (u.Flags & 2) == 2 && u.ProviderUserKey != null && (u.Flags & 4) != 4 &&
                 (u.Flags & 32) != 32);

        // select distinct substring(...): the database returns the distinct characters only
        var names = members.Select(u => u.Name.Substring(0, 1)).Distinct().ToList();
        var displayNames = members.Select(u => u.DisplayName.Substring(0, 1)).Distinct().ToList();

        return [.. names.Union(displayNames).Where(c => c.IsSet()).Distinct()];
    }

    /// <inheritdoc />
    public async Task<List<User>> LatestAsync(int boardId)
    {
        await using var context = factory.CreateDbContext();

        var joined = DateTime.UtcNow.AddMonths(-6);

        return await context.Set<User>()
                   .Where(u => (u.Flags & 4) != 4 && (u.Flags & 2) == 2 && u.BoardID == boardId && u.Joined >= joined)
                   .OrderByDescending(u => u.Joined).Take(12).ToListAsync();
    }

    /// <inheritdoc />
    public async Task<List<Tuple<MessageReportedAudit, User>>> MessageReportersAsync(int messageId)
    {
        await using var context = factory.CreateDbContext();

        return
        [
            .. (await (from m in context.Set<MessageReportedAudit>()
                       join u in context.Set<User>() on m.UserID equals u.ID
                       where m.MessageID == messageId
                       select new { Audit = m, User = u }).ToListAsync())
            .Select(x => Tuple.Create(x.Audit, x.User))
        ];
    }

    /// <inheritdoc />
    public async Task<List<Tuple<User, MessageReportedAudit>>> MessageReporterAsync(int messageId, int userId)
    {
        await using var context = factory.CreateDbContext();

        return
        [
            .. (await (from user in context.Set<User>()
                       from m in context.Set<MessageReportedAudit>()
                       where m.UserID == userId && m.MessageID == messageId && user.ID == userId
                       select new { User = user, Audit = m }).ToListAsync())
            .Select(x => Tuple.Create(x.User, x.Audit))
        ];
    }

    /// <inheritdoc />
    public async Task<List<LastActive>> LastActiveAsync(int boardId, int guestUserId, DateTime startDate, int displayNumber)
    {
        await using var context = factory.CreateDbContext();

        var counter = from m in context.Set<Message>()
                      where m.Posted >= startDate && (m.Flags & 16) == 16 && (m.Flags & 8) != 8
                      group m by m.UserID
                      into g
                      select new { ID = g.Key, NumOfPosts = g.Count() };

        return
        [
            .. (await (from u in context.Set<User>()
                       join c in counter on u.ID equals c.ID
                       where u.BoardID == boardId && u.ID != guestUserId
                       orderby c.NumOfPosts descending
                       select new LastActive
                       {
                           ID = c.ID,
                           Name = u.Name,
                           DisplayName = u.DisplayName,
                           Suspended = u.Suspended,
                           UserStyle = u.UserStyle,
                           NumOfPosts = c.NumOfPosts
                       }).Take(displayNumber).ToListAsync()).OrderByDescending(x => x.NumOfPosts)
        ];
    }

    /// <inheritdoc />
    public async Task AddPointsAsync(int userId, int? fromUserId, int points)
    {
        await repository.UpdateAddAsync(() => new User { Points = points }, u => u.ID == userId);

        if (fromUserId.HasValue)
        {
            await BoardContext.Current.GetRepository<ReputationVote>().UpdateOrAddAsync(fromUserId.Value, userId);
        }
    }

    /// <inheritdoc />
    public async Task RemovePointsAsync(int userId, int? fromUserId, int points)
    {
        await repository.UpdateAddAsync(() => new User { Points = -points }, u => u.ID == userId);

        if (fromUserId.HasValue)
        {
            await BoardContext.Current.GetRepository<ReputationVote>().UpdateOrAddAsync(fromUserId.Value, userId);
        }
    }

    /// <inheritdoc />
    public async Task AdminSaveAsync(int boardId, int userId, int flags, int rankId)
    {
        await repository.UpdateOnlyAsync(
            () => new User
            {
                BoardID = boardId,
                Flags = flags,
                RankID = rankId
            },
            u => u.ID == userId);

        // the style of the rank
        await repository.UpdateStyleAsync(userId);
    }

    /// <inheritdoc />
    public async Task ApproveAsync(int userId)
    {
        await repository.ApproveAsync(await repository.GetByIdAsync(userId));
    }

    /// <inheritdoc />
    public async Task ApproveAsync(User user)
    {
        var userFlags = user.UserFlags;

        if (userFlags.IsApproved)
        {
            return;
        }

        userFlags.IsApproved = true;

        await repository.UpdateOnlyAsync(() => new User { Flags = userFlags.BitValue }, u => u.ID == user.ID);

        // Send welcome mail/pm to user
        await BoardContext.Current.Get<ISendNotification>().SendUserWelcomeNotificationAsync(user);
    }

    /// <inheritdoc />
    public async Task<int> AspNetAsync(int boardId, string userName, string displayName, string email, string providerUserKey, int pageSize, bool isApproved, User existingUser = null)
    {
        var approvedFlag = 0;
        int userId;

        if (isApproved)
        {
            approvedFlag = 2;
        }

        User user;

        if (existingUser == null)
        {
            user = await repository.GetSingleAsync(u =>
                u.BoardID == boardId && (u.ProviderUserKey == providerUserKey || u.Name == userName));
        }
        else
        {
            user = existingUser;
        }

        var updateExisting = false;

        if (user != null)
        {
            userId = user.ID;
            var flags = user.UserFlags;

            if (isApproved && !flags.IsApproved)
            {
                flags.IsApproved = true;

                updateExisting = true;
            }

            if (displayName.IsNotSet())
            {
                displayName = user.DisplayName;

                updateExisting = true;
            }

            if (updateExisting)
            {
                await repository.UpdateOnlyAsync(
                    () => new User
                    {
                        DisplayName = displayName,
                        Email = email,
                        Flags = flags.BitValue
                    },
                    u => u.ID == user.ID);
            }
        }
        else
        {
            var rankId = (await BoardContext.Current.GetRepository<Rank>()
                .GetSingleAsync(r => r.BoardID == boardId && (r.Flags & 1) == 1)).ID;

            if (displayName.IsNotSet())
            {
                displayName = userName;
            }

            userId = await repository.InsertAsync(
                new User
                {
                    BoardID = boardId,
                    RankID = rankId,
                    Name = userName,
                    DisplayName = displayName,
                    Email = email,
                    Joined = DateTime.UtcNow,
                    LastVisit = DateTime.UtcNow,
                    NumPosts = 0,
                    TimeZone = TimeZoneInfo.Local.Id,
                    Flags = approvedFlag,
                    ProviderUserKey = providerUserKey,
                    PageSize = pageSize
                });
        }

        return userId;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(User user)
    {
        var guestUserId = BoardContext.Current.GuestUserID;

        if (guestUserId == user.ID)
        {
            return;
        }

        await BoardContext.Current.GetRepository<Message>().UpdateOnlyAsync(
            () => new Message { UserName = user.Name, UserDisplayName = user.DisplayName, UserID = guestUserId },
            u => u.UserID == user.ID);
        await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic { UserName = user.Name, UserDisplayName = user.DisplayName, UserID = guestUserId },
            u => u.UserID == user.ID);
        await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic
                { LastUserName = user.Name, LastUserDisplayName = user.DisplayName, LastUserID = guestUserId },
            u => u.LastUserID == user.ID);
        await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
            () => new Forum
                { LastUserName = user.Name, LastUserDisplayName = user.DisplayName, LastUserID = guestUserId },
            u => u.LastUserID == user.ID);

        await BoardContext.Current.GetRepository<Active>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<Activity>().DeleteAsync(x => x.FromUserID == user.ID || x.UserID == user.ID);

        // the mails to the user that are not sent yet or failed (not when another user has the address)
        if (user.Email.IsSet()
            && !await BoardContext.Current.GetRepository<User>().ExistsAsync(x => x.Email == user.Email && x.ID != user.ID))
        {
            await BoardContext.Current.GetRepository<MailQueue>().DeleteAsync(
                x => x.ToEmail == user.Email && x.Status != (int)MailQueueStatus.Sent);
        }

        await BoardContext.Current.GetRepository<EventAttendee>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<ScheduledTopic>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<Draft>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<Bookmark>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<UserWarning>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<UserNote>().DeleteAsync(x => x.UserID == user.ID);

        // the moderation actions about the user (the actions of a deleted moderator stay in the log)
        await BoardContext.Current.GetRepository<ModerationAction>().DeleteAsync(x => x.UserID == user.ID);
        // the entries of the user stay (they are shown as entries of the guest): the log of a deleted spam bot
        // said why it was deleted, the entry was deleted with the user
        await BoardContext.Current.GetRepository<EventLog>().UpdateOnlyAsync(
            () => new EventLog { UserID = null },
            x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<PrivateMessage>().DeleteAsync(x => x.FromUserId == user.ID);
        await BoardContext.Current.GetRepository<PrivateMessage>().DeleteAsync(x => x.ToUserId == user.ID);

        // no legacy private messages (UserPMessage, PMessage): Migration1001 moved them and dropped the tables,
        // it runs before the EF baseline, so they are not in the EF model

        await BoardContext.Current.GetRepository<Thanks>()
            .DeleteAsync(x => x.ThanksFromUserID == user.ID || x.ThanksToUserID == user.ID);
        await BoardContext.Current.GetRepository<Buddy>().DeleteAsync(x => x.FromUserID == user.ID);
        await BoardContext.Current.GetRepository<Buddy>().DeleteAsync(x => x.ToUserID == user.ID);
        await BoardContext.Current.GetRepository<Attachment>().DeleteWithFilesAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<CheckEmail>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<WatchTopic>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<WatchForum>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<UserNotificationPreference>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<TopicReadTracking>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<ForumReadTracking>().DeleteAsync(x => x.UserID == user.ID);

        // -- Delete user albums
        var albums = BoardContext.Current.GetRepository<UserAlbum>().ListByUser(user.ID);

        foreach (var album in albums)
        {
            await BoardContext.Current.GetRepository<UserAlbumImage>().DeleteAsync(x => x.AlbumID == album.ID);
        }

        await BoardContext.Current.GetRepository<UserAlbum>().DeleteAsync(x => x.UserID == user.ID);

        await BoardContext.Current.GetRepository<ReputationVote>().DeleteAsync(x => x.ReputationFromUserID == user.ID);
        await BoardContext.Current.GetRepository<ReputationVote>().DeleteAsync(x => x.ReputationToUserID == user.ID);
        await BoardContext.Current.GetRepository<UserGroup>().DeleteAsync(x => x.UserID == user.ID);

        await BoardContext.Current.GetRepository<UserForum>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<IgnoreUser>()
            .DeleteAsync(x => x.UserID == user.ID || x.IgnoredUserID == user.ID);
        await BoardContext.Current.GetRepository<AdminPageUserAccess>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<UserMedal>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<UserAchievement>().DeleteAsync(x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<DeviceSubscription>().DeleteAsync(x => x.UserID == user.ID);

        await BoardContext.Current.GetRepository<ProfileCustom>().DeleteAsync(x => x.UserID == user.ID);

        await repository.DeleteByIdAsync(user.ID);
    }

    /// <inheritdoc />
    public async Task DeleteAvatarAsync(int userId)
    {
        var user = await repository.GetByIdAsync(userId);

        // Delete File if Avatar was uploaded, only files inside the uploads folder
        if (user.Avatar.IsSet() && user.Avatar.StartsWith('/'))
        {
            var webRootPath = BoardContext.Current.Get<IWebHostEnvironment>().WebRootPath;

            var uploadsFolder = Path.GetFullPath(
                Path.Combine(webRootPath, BoardContext.Current.Get<BoardFolders>().Uploads))
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            var filePath = Path.GetFullPath(
                Path.Combine(webRootPath, user.Avatar.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));

            if (filePath.StartsWith(uploadsFolder, StringComparison.OrdinalIgnoreCase) && File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }

        await repository.UpdateOnlyAsync(
            () => new User { AvatarImage = null, Avatar = null, AvatarImageType = null },
            u => u.ID == userId);
    }

    /// <inheritdoc />
    public async Task<List<User>> WatchMailListAsync(int topicId, int userId)
    {
        await using var context = factory.CreateDbContext();

        var list = await (from a in context.Set<WatchTopic>()
                          join b in context.Set<User>() on a.UserID equals b.ID
                          where b.ID != userId && b.NotificationType != 10 && a.TopicID == topicId && (b.Flags & 2) == 2 &&
                                (b.Flags & 4) != 4 && (b.Flags & 32) != 32
                          select b)
                       .Concat(
                           from a in context.Set<WatchForum>()
                           join b in context.Set<User>() on a.UserID equals b.ID
                           join c in context.Set<Topic>() on a.ForumID equals c.ForumID
                           where b.ID != userId && b.NotificationType != 10 && c.ID == topicId && (b.Flags & 2) == 2 &&
                                 (b.Flags & 4) != 4 && (b.Flags & 32) != 32
                           select b)
                       .ToListAsync();

        return [.. list.DistinctBy(x => x.ID)];
    }

    /// <inheritdoc />
    public Dictionary<int, int> GroupEmailCounts(int boardId)
    {
        using var context = factory.CreateDbContext();

        return (from a in context.Set<User>()
                join b in context.Set<UserGroup>() on a.ID equals b.UserID
                join c in context.Set<Group>() on b.GroupID equals c.ID
                where c.BoardID == boardId && (c.Flags & 2) == 0 && a.Email != null && a.Email != string.Empty &&
                      (a.Flags & 2) == 2 && (a.Flags & 32) == 0
                group b by b.GroupID
                into g
                select new { g.Key, Count = g.Count() }).ToDictionary(x => x.Key, x => x.Count);
    }

    /// <inheritdoc />
    public async Task<List<string>> GroupEmailsAsync(int groupId)
    {
        await using var context = factory.CreateDbContext();

        return await (from a in context.Set<User>()
                      join b in context.Set<UserGroup>() on a.ID equals b.UserID
                      join c in context.Set<Group>() on b.GroupID equals c.ID
                      where b.GroupID == groupId && (c.Flags & 2) == 0 && a.Email != null && a.Email != string.Empty

                            // only approved users that are not disabled
                            && (a.Flags & 2) == 2 && (a.Flags & 32) == 0
                      select a.Email).ToListAsync();
    }

    /// <inheritdoc />
    public async Task<User> GetUserByProviderKeyAsync(int? boardId, string providerUserKey)
    {
        return boardId == null
            ? await repository.GetSingleAsync(u => u.ProviderUserKey == providerUserKey)
            : await repository.GetSingleAsync(u => u.BoardID == boardId && u.ProviderUserKey == providerUserKey);
    }

    /// <inheritdoc />
    public async Task<dynamic> MaxAlbumDataAsync(int userId, int boardId)
    {
        await using var context = factory.CreateDbContext();

        var groups = from a in context.Set<User>()
                     join b in context.Set<UserGroup>() on a.ID equals b.UserID
                     join c in context.Set<Group>() on b.GroupID equals c.ID
                     where a.ID == userId && a.BoardID == boardId
                     select c;

        var groupMaxAlbum = await groups.MaxAsync(c => (int?)c.UsrAlbums) ?? 0;
        var groupMaxAlbumImages = await groups.MaxAsync(c => (int?)c.UsrAlbumImages) ?? 0;

        var rankMax = await (from a in context.Set<User>()
                             join b in context.Set<Rank>() on a.RankID equals b.ID
                             where a.ID == userId && a.BoardID == boardId
                             select new { b.UsrAlbums, b.UsrAlbumImages }).FirstOrDefaultAsync();

        var rankMaxAlbum = rankMax?.UsrAlbums ?? 0;
        var rankMaxAlbumImages = rankMax?.UsrAlbumImages ?? 0;

        dynamic data = new ExpandoObject();

        data.UserAlbum = groupMaxAlbum > rankMaxAlbum ? groupMaxAlbum : rankMaxAlbum;
        data.UserAlbumImages = groupMaxAlbumImages > rankMaxAlbumImages ? groupMaxAlbumImages : rankMaxAlbumImages;

        return data;
    }

    /// <inheritdoc />
    public async Task<dynamic> SignatureDataAsync(int userId, int boardId)
    {
        await using var context = factory.CreateDbContext();

        // the limits of every role of the user (MAX of the bb code lists picked the alphabetically last list,
        // e.g. "URL" of one role instead of "B,I" and "URL" of two roles)
        var groups = await (from a in context.Set<User>()
                            join b in context.Set<UserGroup>() on a.ID equals b.UserID
                            join c in context.Set<Group>() on b.GroupID equals c.ID
                            where a.ID == userId && a.BoardID == boardId
                            select new { c.UsrSigBBCodes, UsrSigChars = (int?)c.UsrSigChars }).ToListAsync();

        var ranks = await (from a in context.Set<User>()
                           join b in context.Set<Rank>() on a.RankID equals b.ID
                           where a.ID == userId && a.BoardID == boardId
                           select new { b.UsrSigBBCodes, UsrSigChars = (int?)b.UsrSigChars }).ToListAsync();

        var limits = groups.Concat(ranks).Select(x => (usrSigBBCodes: x.UsrSigBBCodes, usrSigChars: x.UsrSigChars)).ToList();

        dynamic data = new ExpandoObject();

        // the most characters of the roles and the rank
        data.UsrSigChars = limits.Count == 0 ? 0 : limits.Max(x => x.usrSigChars ?? 0);

        // all bb codes any of the roles or the rank allows (the longest list was used)
        data.UsrSigBBCodes = string.Join(
            ",",
            limits.Where(x => x.usrSigBBCodes.IsSet())
                .SelectMany(x => x.usrSigBBCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase));

        return data;
    }

    /// <inheritdoc />
    public async Task<UserLazyData> LazyDataAsync(int userId, int boardId, bool showPendingBuddies, bool showUnreadPMs, bool showUserAlbums)
    {
        await using var context = factory.CreateDbContext();

        // one query, as the OrmLite version: the counts are sub queries (part of every page load of a registered user)
        var moderatePosts = from a in context.Set<Message>()
                            join b in context.Set<Topic>() on a.TopicID equals b.ID
                            join c in context.Set<Forum>() on b.ForumID equals c.ID
                            join d in context.Set<Category>() on c.CategoryID equals d.ID
                            join access in context.Set<ActiveAccess>() on b.ForumID equals access.ForumID
                            where (a.Flags & 128) == 128 && (a.Flags & 8) != 8 && (b.Flags & 8) != 8 &&
                                  d.BoardID == boardId && access.ModeratorAccess && access.UserID == userId ||
                                  (a.Flags & 16) != 16 && (a.Flags & 8) != 8 && (b.Flags & 8) != 8 &&
                                  d.BoardID == boardId && (d.Flags & 1) == 1 && access.ModeratorAccess &&
                                  access.UserID == userId
                            select a.ID;

        var activities = context.Set<Activity>().Where(a => a.UserID == userId && a.Notification);
        var unread = context.Set<PrivateMessage>().Where(x => x.ToUserId == userId && (x.Flags & 1) != 1);
        var pendingBuddies = context.Set<Buddy>().Where(x => x.ToUserID == userId && !x.Approved);

        // the dates are read as null and defaulted here: SQL Server has no 0001-01-01 in a datetime (50-13)
        var result = await context.Set<User>().Where(u => u.ID == userId).Select(
                   a => new
                   {
                       Data = new UserLazyData
                       {
                           ProviderUserKey = a.ProviderUserKey,
                           Suspended = a.Suspended,
                           SuspendedReason = a.SuspendedReason,
                           TimeZoneUser = a.TimeZone,
                           IsGuest = (a.Flags & 4) != 0,
                           ModeratePosts = moderatePosts.Count(),
                           WatchTopic = activities.Count(x => (x.Flags & 8192) == 8192 || (x.Flags & 16384) == 16384),
                           ReceivedThanks = activities.Count(x => (x.Flags & 1024) == 1024),
                           Mention = activities.Count(x => (x.Flags & 512) == 512),
                           Quoted = activities.Count(x => (x.Flags & 4096) == 4096),
                           UnlockedAchievements = activities.Count(x => (x.Flags & 65536) == 65536),
                           CustomNotifications = activities.Count(x => x.Flags == 0 && x.TypeKey != null),
                           UnreadPrivate = showUnreadPMs ? unread.Count() : 0,
                           PendingBuddies = showPendingBuddies ? pendingBuddies.Count() : 0,
                           NumAlbums = showUserAlbums ? context.Set<UserAlbum>().Count(x => x.UserID == userId) : 0,
                           UserHasBuddies = context.Set<Buddy>().Any(x => x.FromUserID == userId || x.ToUserID == userId),
                           UserHasPrivateConversations = context.Set<PrivateMessage>().Any(
                               x => x.FromUserId == userId && (x.Flags & 2) != 2 || x.ToUserId == userId && (x.Flags & 4) != 4)
                       },
                       LastUnreadPrivate = showUnreadPMs
                                               ? unread.OrderByDescending(x => x.Created).Select(x => (DateTime?)x.Created).FirstOrDefault()
                                               : null,
                       LastPendingBuddies = showPendingBuddies
                                                ? pendingBuddies.OrderByDescending(x => x.Requested).Select(x => (DateTime?)x.Requested).FirstOrDefault()
                                                : null
                   }).FirstOrDefaultAsync();

        if (result == null)
        {
            return null;
        }

        result.Data.LastUnreadPrivate = result.LastUnreadPrivate ?? default;
        result.Data.LastPendingBuddies = result.LastPendingBuddies ?? default;

        return result.Data;
    }

    /// <inheritdoc />
    public Task SaveAsync(int userId, UserFlags flags, string timeZone, string languageFile, string culture, string themeFile, bool hideUser, bool activity, int pageSize)
    {
        // -- set user dirty
        flags.IsDirty = true;
        flags.IsActiveExcluded = hideUser;

        // the page size is sent by the client (the lists offer at most 50 entries)
        pageSize = pageSize is >= 1 and <= 100 ? pageSize : 5;

        return repository.UpdateOnlyAsync(
            () => new User
            {
                Activity = activity,
                TimeZone = timeZone,
                LanguageFile = languageFile,
                ThemeFile = themeFile,
                Culture = culture,
                Flags = flags.BitValue,
                PageSize = pageSize
            },
            u => u.ID == userId);
    }

    /// <inheritdoc />
    public async Task UpdateDisplayNameAsync(User user, string displayName)
    {
        var updateDisplayName = false;

        var oldDisplayName = user.DisplayName;

        if (displayName.IsNotSet())
        {
            displayName = user.DisplayName;
        }
        else
        {
            updateDisplayName = displayName != oldDisplayName;
        }

        if (!updateDisplayName)
        {
            return;
        }

        await repository.UpdateOnlyAsync(
            () => new User
            {
                DisplayName = displayName
            },
            u => u.ID == user.ID);

        // -- here we sync a new display name everywhere
        await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
            () => new Forum { LastUserDisplayName = displayName },
            x => x.LastUserID == user.ID &&
                 (x.LastUserDisplayName == null || x.LastUserDisplayName == oldDisplayName));

        await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic { LastUserDisplayName = displayName },
            x => x.LastUserID == user.ID &&
                 (x.LastUserDisplayName == null || x.LastUserDisplayName == oldDisplayName));

        await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic { UserDisplayName = displayName },
            x => x.UserID == user.ID &&
                 (x.UserDisplayName == null || x.UserDisplayName == oldDisplayName));

        await BoardContext.Current.GetRepository<Message>().UpdateOnlyAsync(
            () => new Message { UserDisplayName = displayName },
            x => x.UserID == user.ID &&
                 (x.UserDisplayName == null || x.UserDisplayName == oldDisplayName));
    }

    /// <inheritdoc />
    public async Task SaveAvatarAsync(int userId, string avatarUrl, Stream stream, string avatarImageType)
    {
        if (avatarUrl == null)
        {
            byte[] data = null;

            if (stream != null)
            {
                data = new byte[stream.Length];
                stream.Seek(0, SeekOrigin.Begin);
                await stream.ReadExactlyAsync(data, 0, stream.Length.ToType<int>());
            }

            await repository.UpdateOnlyAsync(
                () => new User { Avatar = avatarUrl, AvatarImage = data, AvatarImageType = avatarImageType },
                u => u.ID == userId);
        }
        else
        {
            await repository.UpdateOnlyAsync(
                () => new User { Avatar = avatarUrl, AvatarImage = null, AvatarImageType = null },
                u => u.ID == userId);
        }
    }

    /// <inheritdoc />
    public Task SaveNotificationAsync(int userId, bool autoWatchTopics, int? notificationType, bool dailyDigest)
    {
        return repository.UpdateOnlyAsync(
            () => new User
            {
                AutoWatchTopics = autoWatchTopics,
                NotificationType = notificationType,
                DailyDigest = dailyDigest
            },
            u => u.ID == userId);
    }

    /// <inheritdoc />
    public async Task<List<User>> ListAdminsAsync(int? boardId = null)
    {
        await using var context = factory.CreateDbContext();

        var board = boardId ?? repository.BoardID;

        return await (from u in context.Set<User>()
                      join v in context.Set<VAccess>() on u.ID equals v.UserID
                      where u.BoardID == board && (u.Flags & 4) != 4 && v.IsAdmin > 0 && v.ForumID == 0

                            // only approved users that are not deleted (the team page listed disabled admins)
                            && (u.Flags & 2) == 2 && (u.Flags & 32) == 0
                      orderby u.DisplayName
                      select u).ToListAsync();
    }

    /// <inheritdoc />
    public Task<List<User>> GetUnApprovedUsersAsync(int boardId)
    {
        return repository.GetAsync(u => u.BoardID == boardId && (u.Flags & 2) != 2 && (u.Flags & 32) != 32);
    }

    /// <inheritdoc />
    public Task SaveSignatureAsync(int userId, string signature)
    {
        return repository.UpdateOnlyAsync(() => new User { Signature = signature }, u => u.ID == userId);
    }

    /// <inheritdoc />
    public Task SetPointsAsync(int userId, int points)
    {
        return repository.UpdateOnlyAsync(() => new User { Points = points }, u => u.ID == userId);
    }

    /// <inheritdoc />
    public Task SuspendAsync(int userId, DateTime? suspend = null, string suspendReason = null, int suspendBy = 0)
    {
        return repository.UpdateOnlyAsync(
            () => new User { Suspended = suspend, SuspendedReason = suspendReason, SuspendedBy = suspendBy },
            u => u.ID == userId);
    }

    /// <inheritdoc />
    public Task UpdateBlockFlagsAsync(int userId, int flags)
    {
        return repository.UpdateOnlyAsync(() => new User { BlockFlags = flags }, u => u.ID == userId);
    }

    /// <inheritdoc />
    public async Task<List<ActiveUser>> GetRecentUsersAsync()
    {
        var timeSinceLastLogin = DateTime.UtcNow.AddMinutes(0 - 60 * 24 * 30);

        await using var context = factory.CreateDbContext();

        return await context.Set<User>()
                   .Where(u => (u.Flags & 2) == 2 && u.BoardID == repository.BoardID && (u.Flags & 4) != 4 && timeSinceLastLogin < u.LastVisit)
                   .OrderBy(u => u.LastVisit).Select(
                       u => new ActiveUser
                       {
                           UserID = u.ID,
                           UserName = u.Name,
                           UserDisplayName = u.DisplayName,
                           UserCount = 1,
                           IsActiveExcluded = (u.Flags & 16) != 0,
                           UserStyle = u.UserStyle,
                           Suspended = u.Suspended,
                           LastVisit = u.LastVisit
                       }).ToListAsync();
    }

    /// <inheritdoc />
    public async Task<List<SimpleModerator>> GetForumModeratorsAsync()
    {
        await using var context = factory.CreateDbContext();

        // the users with the moderator access of a group or of their own access mask of the forum
        // (Moderate > Forum users, only the groups were listed and notified); the avatar image itself is not loaded (the
        // list is cached), only if there is one
        var results = await (from usr in context.Set<User>()
                             join access in context.Set<VAccessFull>() on usr.ID equals access.UserID
                             join f in context.Set<Forum>() on access.ForumID equals f.ID
                             join c in context.Set<Category>() on f.CategoryID equals c.ID
                             where access.ModeratorAccess > 0 && usr.BoardID == repository.BoardID

                                   // only approved users that are not disabled
                                   && (usr.Flags & 2) == 2 && (usr.Flags & 32) == 0
                             select new SimpleModerator
                             {
                                 CategoryID = c.ID,
                                 CategoryName = c.Name,
                                 ForumID = access.ForumID ?? 0,
                                 ForumName = f.Name,
                                 ParentID = f.ParentID,
                                 ModeratorID = usr.ID,
                                 Name = usr.Name,
                                 Email = usr.Email,
                                 ModeratorBlockFlags = usr.BlockFlags,
                                 Avatar = usr.Avatar,
                                 DisplayName = usr.DisplayName,
                                 Style = usr.UserStyle,
                                 Suspended = usr.Suspended
                             }).ToListAsync();

        var moderatorIds = results.Select(x => x.ModeratorID).Distinct().ToList();

        var withImage = (await context.Set<User>().Where(u => moderatorIds.Contains(u.ID) && u.AvatarImage != null)
                             .Select(u => u.ID).ToListAsync()).ToHashSet();

        results.FindAll(x => withImage.Contains(x.ModeratorID)).ForEach(x => x.AvatarImage = []);

        return [.. results.OrderByDescending(x => x.Name)];
    }

    /// <inheritdoc />
    public Task<List<User>> GetRegisteredUsersByMonthAsync(int boardId)
    {
        // the date in C#: SQLite does not translate the date arithmetic (its dates are text)
        var since = DateTime.UtcNow.AddDays(-730);

        return repository.GetAsync(a => a.BoardID == boardId && a.Joined > since);
    }

    /// <inheritdoc />
    public async Task<List<int>> GetApprovedUserIdsAsync(int boardId)
    {
        await using var context = factory.CreateDbContext();

        return await context.Set<User>().Where(u => u.BoardID == boardId && (u.Flags & 4) != 4 && (u.Flags & 2) == 2)
                   .Select(u => u.ID).ToListAsync();
    }

    /// <inheritdoc />
    public List<UserAvatar> GetAvatars(List<int> userIds)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. context.Set<User>().Where(u => userIds.Contains(u.ID)).Select(
                u => new UserAvatar { ID = u.ID, Avatar = u.Avatar, HasAvatarImage = u.AvatarImage != null })
        ];
    }

    /// <inheritdoc />
    public async Task<Tuple<User, Rank, VAccess>> GetBoardUserAsync(int userId, int boardId, bool includeNonApproved)
    {
        await using var context = factory.CreateDbContext();

        var row = await (from u in context.Set<User>()
                         join r in context.Set<Rank>() on u.RankID equals r.ID
                         where u.ID == userId && u.BoardID == boardId && (includeNonApproved || (u.Flags & 2) == 2)
                         select new { User = u, Rank = r }).FirstOrDefaultAsync();

        if (row == null)
        {
            return null;
        }

        // an access row of the user (the admin flag of the groups is the same in all rows); joined with the view of
        // all users the database computed the rights of all users for it (upstream YAF.NET c66951daf6)
        var access = (await BoardContext.Current.GetRepository<VAccess>().GetUserAccessAsync(userId)).FirstOrDefault();

        return Tuple.Create(row.User, row.Rank, context.OrEmptyRow(access));
    }

    /// <inheritdoc />
    public List<PagedUser> GetUsersPaged(
        int boardId,
        int pageIndex,
        int pageSize,
        string name,
        string email,
        DateTime? joinedDate,
        bool onlySuspended,
        int? groupId,
        int? rankId,
        bool includeGuests,
        bool includeNonApproved)
    {
        using var context = factory.CreateDbContext();

        var users = context.Set<User>().Where(u => u.BoardID == boardId);

        // the users that are not approved yet (only for the admin)
        if (!includeNonApproved)
        {
            users = users.Where(u => (u.Flags & 2) == 2);
        }

        if (!includeGuests)
        {
            users = users.Where(u => (u.Flags & 4) != 4);
        }

        if (name.IsSet())
        {
            users = users.Where(u => u.Name.Contains(name) || u.DisplayName.Contains(name));
        }

        if (email.IsSet())
        {
            users = users.Where(u => u.Email.Contains(email));
        }

        if (joinedDate.HasValue)
        {
            var joined = joinedDate.Value;

            users = users.Where(u => u.Joined > joined);
        }

        if (onlySuspended)
        {
            users = users.Where(u => u.Suspended != null);
        }

        if (rankId.HasValue)
        {
            var rank = rankId.Value;

            users = users.Where(u => u.RankID == rank);
        }

        if (groupId.HasValue)
        {
            var group = groupId.Value;

            users = users.Where(u => context.Set<UserGroup>().Any(x => x.UserID == u.ID && x.GroupID == group));
        }

        // the total is the count without the join of the rank, as in OrmLite
        var total = users;

        return
        [
            .. (from u in users
                join r in context.Set<Rank>() on u.RankID equals r.ID
                orderby u.Name
                select new PagedUser
                {
                    UserID = u.ID,
                    Name = u.Name,
                    DisplayName = u.DisplayName,
                    Flags = u.Flags,
                    Suspended = u.Suspended,
                    UserStyle = u.UserStyle,
                    Avatar = u.Avatar,
                    AvatarImage = u.AvatarImage,
                    Email = u.Email,
                    Joined = u.Joined,
                    LastVisit = u.LastVisit,
                    NumPosts = u.NumPosts,
                    IsGuest = (u.Flags & 4) == 4,
                    RankName = r.Name,
                    TotalRows = total.Count()
                }).OrmLitePage(pageIndex, pageSize)
        ];
    }

    /// <inheritdoc />
    public List<PagedUser> ListMembersPaged(
        int boardId,
        int? groupId,
        int? rankId,
        char startLetter,
        string name,
        int pageIndex,
        int pageSize,
        int? sortName,
        int? sortRank,
        int? sortJoined,
        int? sortPosts,
        int? sortLastVisit,
        int? numPosts,
        int numPostCompare)
    {
        using var context = factory.CreateDbContext();

        // only users with an identity
        var rows = from u in context.Set<User>()
                   join r in context.Set<Rank>() on u.RankID equals r.ID
                   where u.BoardID == boardId && (u.Flags & 2) == 2 && u.ProviderUserKey != null
                   select new { u, r };

        if (startLetter == char.MinValue)
        {
            if (name.IsSet())
            {
                rows = rows.Where(x => x.u.Name.Contains(name) || x.u.DisplayName.Contains(name));
            }
        }
        else if (startLetter == '#')
        {
            // the names that are listed under none of the letters
            var noLetter = StartsWithNoneOf(BoardContext.Current.Get<ILocalization>().GetText("LANGUAGE", "CHARSET"));

            if (noLetter is not null)
            {
                var users = context.Set<User>().Where(noLetter).Select(u => u.ID);

                rows = rows.Where(x => users.Contains(x.u.ID));
            }
        }
        else
        {
            // both cases, "like" is case-sensitive on PostgreSQL (and on SQLite for letters that aren't ASCII)
            var upper = char.ToUpperInvariant(startLetter).ToString();
            var lower = char.ToLowerInvariant(startLetter).ToString();

            rows = rows.Where(
                x => x.u.Name.StartsWith(upper) || x.u.Name.StartsWith(lower) || x.u.DisplayName.StartsWith(upper) ||
                     x.u.DisplayName.StartsWith(lower));
        }

        // Remove Guests amd deleted
        rows = rows.Where(x => (x.u.Flags & 4) != 4 && (x.u.Flags & 32) != 32);

        if (numPosts.HasValue)
        {
            var posts = numPosts.Value;

            rows = numPostCompare switch
            {
                1 => rows.Where(x => x.u.NumPosts == posts),
                2 => rows.Where(x => x.u.NumPosts <= posts),
                3 => rows.Where(x => x.u.NumPosts >= posts),
                _ => rows
            };
        }

        if (rankId.HasValue)
        {
            var rank = rankId.Value;

            rows = rows.Where(x => x.u.RankID == rank);
        }

        if (groupId.HasValue)
        {
            var group = groupId.Value;

            rows = rows.Where(x => context.Set<UserGroup>().Any(g => g.UserID == x.u.ID && g.GroupID == group));
        }

        // the total counts the same rows (with the join of the rank)
        var total = rows;

        // OrmLite's OrderBy replaces the order before it: the last sort that is set wins, no sort is no order
        var ordered = rows;

        if (sortPosts is > 0)
        {
            ordered = sortPosts.Value == 1 ? rows.OrderBy(x => x.u.NumPosts) : rows.OrderByDescending(x => x.u.NumPosts);
        }
        else if (sortLastVisit is > 0)
        {
            ordered = sortLastVisit.Value == 1
                          ? rows.OrderBy(x => x.u.LastVisit)
                          : rows.OrderByDescending(x => x.u.LastVisit);
        }
        else if (sortJoined is > 0)
        {
            ordered = sortJoined.Value == 1 ? rows.OrderBy(x => x.u.Joined) : rows.OrderByDescending(x => x.u.Joined);
        }
        else if (sortRank is > 0)
        {
            ordered = sortRank.Value == 1 ? rows.OrderBy(x => x.r.Name) : rows.OrderByDescending(x => x.r.Name);
        }
        else if (sortName is > 0)
        {
            ordered = sortName.Value == 1 ? rows.OrderBy(x => x.u.Name) : rows.OrderByDescending(x => x.u.Name);
        }

        return
        [
            .. ordered.Select(
                x => new PagedUser
                    {
                        UserID = x.u.ID,
                        Name = x.u.Name,
                        DisplayName = x.u.DisplayName,
                        Flags = x.u.Flags,
                        Suspended = x.u.Suspended,
                        UserStyle = x.u.UserStyle,
                        Avatar = x.u.Avatar,
                        AvatarImage = x.u.AvatarImage,
                        Email = x.u.Email,
                        Joined = x.u.Joined,
                        LastVisit = x.u.LastVisit,
                        NumPosts = x.u.NumPosts,
                        IsGuest = (x.u.Flags & 4) == 4,
                        RankName = x.r.Name,
                        TotalRows = total.Count()
                    }).OrmLitePage(pageIndex, pageSize)
        ];
    }

    /// <summary>
    /// The users whose user name and display name start with none of the letters of the character set (the letter
    /// "#" of the members list: digits, symbols and letters of other alphabets).
    /// </summary>
    /// <param name="charSet">The character set of the language (<c>LANGUAGE.CHARSET</c>, e.g. "ABC/#").</param>
    /// <returns>The filter, or null without letters.</returns>
    private static Expression<Func<User, bool>> StartsWithNoneOf(string charSet)
    {
        var user = Expression.Parameter(typeof(User), "u");
        var startsWith = typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string)])!;

        // both cases, "like" is case-sensitive on PostgreSQL
        var letters = charSet.Where(c => c is not '#' and not '/')
            .SelectMany(c => new[] { char.ToUpperInvariant(c), char.ToLowerInvariant(c) }).Distinct()
            .Select(c => c.ToString()).ToList();

        if (letters.Count == 0)
        {
            return null;
        }

        Expression NoneOf(Expression column) =>
            letters.Select(Expression (l) => Expression.Not(Expression.Call(column, startsWith, Expression.Constant(l))))
                .Aggregate(Expression.AndAlso);

        var body = Expression.OrElse(
            NoneOf(Expression.Property(user, nameof(User.Name))),
            NoneOf(Expression.Property(user, nameof(User.DisplayName))));

        return Expression.Lambda<Func<User, bool>>(body, user);
    }
}
