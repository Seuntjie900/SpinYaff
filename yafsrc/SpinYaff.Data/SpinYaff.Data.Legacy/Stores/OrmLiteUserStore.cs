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

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.IO;
using System.Linq.Expressions;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The OrmLite implementation of <see cref="IUserStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteUserStore : IUserStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<User> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteUserStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteUserStore(IRepository<User> repository)
    {
        this.repository = repository;
    }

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
        return repository.DbAccess.Execute(
            db =>
                {
                    SqlExpression<User> Members() =>
                        db.Connection.From<User>().Where(
                            u => u.BoardID == boardId && (u.Flags & 2) == 2 && u.ProviderUserKey != null &&
                                 (u.Flags & 4) != 4 && (u.Flags & 32) != 32);

                    // select distinct substring(...): the database returns the distinct characters only
                    var names = db.Connection.ColumnDistinct<string>(
                        Members().SelectDistinct(u => u.Name.Substring(0, 1)));

                    var displayNames = db.Connection.ColumnDistinct<string>(
                        Members().SelectDistinct(u => u.DisplayName.Substring(0, 1)));

                    return names.Union(displayNames).Where(c => c.IsSet()).Distinct().ToList();
                });
    }

    /// <inheritdoc />
    public Task<List<User>> LatestAsync(int boardId)
    {
        return repository.DbAccess.ExecuteAsync(db =>
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

            expression.Where<User>(u => (u.Flags & 4) != 4 && (u.Flags & 2) == 2 && u.BoardID == boardId && u.Joined >= DateTime.UtcNow.AddMonths(-6));

            expression.OrderByDescending<User>(u => u.Joined).Take(12);

            return db.SelectAsync(expression);
        });
    }

    /// <inheritdoc />
    public Task<List<Tuple<MessageReportedAudit, User>>> MessageReportersAsync(int messageId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<MessageReportedAudit>();

        expression.Join<User>((m, u) => u.ID == m.UserID)
            .Where<MessageReportedAudit>(m => m.MessageID == messageId);

        return repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<MessageReportedAudit, User>(expression));
    }

    /// <inheritdoc />
    public Task<List<Tuple<User, MessageReportedAudit>>> MessageReporterAsync(int messageId, int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

        expression.Join<MessageReportedAudit>((user, m) => m.UserID == userId && m.MessageID == messageId)
            .Where<User>(user => user.ID == userId);

        return repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<User, MessageReportedAudit>(expression));
    }

    /// <inheritdoc />
    public async Task<List<LastActive>> LastActiveAsync(int boardId, int guestUserId, DateTime startDate, int displayNumber)
    {
        return [.. (await repository.DbAccess.ExecuteAsync(db =>
        {
            var provider = OrmLiteConfig.DialectProvider;
            var expression = provider.SqlExpression<User>();

            expression.CustomJoin(
                    $"""
                      inner join (select m.{expression.Column<Message>(x => x.UserID)} as ID,
                                                                      Count(m.{expression.Column<Message>(x => x.UserID)}) as {provider.GetQuotedName("NumOfPosts")}
                                                                from {expression.Table<Message>()} m
                                                                where m.{expression.Column<Message>(x => x.Posted)} >= {OrmLiteConfig.DialectProvider.GetQuotedValue(startDate, startDate.GetType())}
                                                                and (m.{expression.Column<Message>(x => x.Flags)} & 16) = 16
                                                                and (m.{expression.Column<Message>(x => x.Flags)} & 8) != 8
                                                                group by m.{expression.Column<Message>(x => x.UserID)}
                                                              ) as counter on {expression.Column<User>(u => u.ID, true)} = counter.ID
                     """)
                .Where<User>(u => u.BoardID == boardId && u.ID != guestUserId).Select(
                    $"""
                     counter.ID,
                                                 {expression.Column<User>(u => u.Name, true)},
                                                 {expression.Column<User>(u => u.DisplayName, true)},
                                                 {expression.Column<User>(u => u.Suspended, true)},
                                                 {expression.Column<User>(u => u.UserStyle, true)},
                                                 counter.{provider.GetQuotedName("NumOfPosts")}
                     """).OrderBy($"counter.{provider.GetQuotedName("NumOfPosts")} DESC").Take(displayNumber);

            return db.SelectAsync<LastActive>(expression);
        })).OrderByDescending(x => x.NumOfPosts)];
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
        // the entries of the user stay (they are shown as entries of the guest): the log of a deleted spam bot
        // said why it was deleted, the entry was deleted with the user
        await BoardContext.Current.GetRepository<EventLog>().UpdateOnlyAsync(
            () => new EventLog { UserID = null },
            x => x.UserID == user.ID);
        await BoardContext.Current.GetRepository<PrivateMessage>().DeleteAsync(x => x.FromUserId == user.ID);
        await BoardContext.Current.GetRepository<PrivateMessage>().DeleteAsync(x => x.ToUserId == user.ID);

        // legacy private messages
        if (await BoardContext.Current.GetRepository<UserPMessage>().TableExistsAsync())
        {
            await BoardContext.Current.GetRepository<UserPMessage>().DeleteAsync(x => x.UserID == user.ID);
            await BoardContext.Current.GetRepository<PMessage>().DeleteAsync(x => x.FromUserID == user.ID);
        }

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
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<WatchTopic>();

        expression.Join<User>((a, b) => b.ID == a.UserID).Where<WatchTopic, User>((a, b) => b.ID != userId &&
                b.NotificationType != 10 &&
                a.TopicID == topicId && (b.Flags & 2) == 2 && (b.Flags & 4) != 4 && (b.Flags & 32) != 32)
            .Select<User>(x => x);

        var expression2 = OrmLiteConfig.DialectProvider.SqlExpression<WatchForum>();

        expression2.Join<User>((a, b) => b.ID == a.UserID).Join<Topic>((a, c) => c.ForumID == a.ForumID)
            .Where<WatchForum, User, Topic>((a, b, c) => b.ID != userId && b.NotificationType != 10 &&
                                                         c.ID == topicId && (b.Flags & 2) == 2 && (b.Flags & 4) != 4 &&
                                                         (b.Flags & 32) != 32).Select<User>(x => x);

        return
        [
            .. (await repository.DbAccess.ExecuteAsync(
                db => db.SelectAsync<User, WatchTopic>(expression.UnionAll(expression2))))
            .DistinctBy(x => x.ID)
        ];
    }

    /// <inheritdoc />
    public Dictionary<int, int> GroupEmailCounts(int boardId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

        expression.Join<UserGroup>((u, b) => b.UserID == u.ID).Join<UserGroup, Group>((b, c) => c.ID == b.GroupID)
            .Where<User, UserGroup, Group>(
                (a, b, c) => c.BoardID == boardId && (c.Flags & 2) == 0 && a.Email != null && a.Email != string.Empty
                             && (a.Flags & 2) == 2 && (a.Flags & 32) == 0)
            .GroupBy<UserGroup>(b => b.GroupID)
            .Select<UserGroup>(b => new { b.GroupID, Count = Sql.Count(b.UserID) });

        return repository.DbAccess.Execute(db => db.Connection.Dictionary<int, int>(expression));
    }

    /// <inheritdoc />
    public Task<List<string>> GroupEmailsAsync(int groupId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

        expression.Join<UserGroup>((u, b) => b.UserID == u.ID).Join<UserGroup, Group>((b, c) => c.ID == b.GroupID)
            .Where<User, UserGroup, Group>(
                (a, b, c) => b.GroupID == groupId && (c.Flags & 2) == 0 && a.Email != null && a.Email != string.Empty
                             // only approved users that are not disabled
                             && (a.Flags & 2) == 2 && (a.Flags & 32) == 0)
            .Select(u => new { u.Email });

        return repository.DbAccess.ExecuteAsync(db => db.SqlListAsync<string>(expression));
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
        var groupMax = await repository.DbAccess.ExecuteAsync(db => db.SingleAsync<(int maxAlbum, int maxAlbumImages)>(
            db.From<User>().Join<UserGroup>((a, b) => b.UserID == a.ID)
                .Join<UserGroup, Group>((b, c) => c.ID == b.GroupID)
                .Where(a => a.ID == userId && a.BoardID == boardId).Select<Group>(c =>
                    new { MaxAlbum = Sql.Max(c.UsrAlbums), MaxAlbumImages = Sql.Max(c.UsrAlbumImages) })));

        var rankMax = await repository.DbAccess.ExecuteAsync(db => db.SingleAsync<(int maxAlbum, int maxAlbumImages)>(
            db.From<User>().Join<Rank>((a, b) => b.ID == a.RankID)
                .Where(a => a.ID == userId && a.BoardID == boardId).Select<Rank>(b =>
                    new { MaxAlbum = b.UsrAlbums, MaxAlbumImages = b.UsrAlbumImages })));

        dynamic data = new ExpandoObject();

        data.UserAlbum = groupMax.maxAlbum > rankMax.maxAlbum ? groupMax.maxAlbum : rankMax.maxAlbum;
        data.UserAlbumImages = groupMax.maxAlbumImages > rankMax.maxAlbumImages
            ? groupMax.maxAlbumImages
            : rankMax.maxAlbumImages;

        return data;
    }

    /// <inheritdoc />
    public async Task<dynamic> SignatureDataAsync(int userId, int boardId)
    {
        // the limits of every role of the user (MAX of the bb code lists picked the alphabetically last list,
        // e.g. "URL" of one role instead of "B,I" and "URL" of two roles)
        var groups = await repository.DbAccess.ExecuteAsync(db => db.SelectAsync<(string usrSigBBCodes, int? usrSigChars)>(
            db.From<User>().Join<UserGroup>((a, b) => b.UserID == a.ID)
                .Join<UserGroup, Group>((b, c) => c.ID == b.GroupID)
                .Where(a => a.ID == userId && a.BoardID == boardId).Select<Group>(c =>
                    new { c.UsrSigBBCodes, c.UsrSigChars })));

        var ranks = await repository.DbAccess.ExecuteAsync(db => db.SelectAsync<(string usrSigBBCodes, int? usrSigChars)>(
            db.From<User>().Join<Rank>((a, b) => b.ID == a.RankID)
                .Where(a => a.ID == userId && a.BoardID == boardId)
                .Select<Rank>(b => new { b.UsrSigBBCodes, b.UsrSigChars })));

        var limits = groups.Concat(ranks).ToList();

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
    public Task<UserLazyData> LazyDataAsync(int userId, int boardId, bool showPendingBuddies, bool showUnreadPMs, bool showUserAlbums)
    {
        return repository.DbAccess.ExecuteAsync(db =>
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

            expression.Where<User>(u => u.ID == userId);

            // -- moderate Posts
            var moderatePostsExpression = OrmLiteConfig.DialectProvider.SqlExpression<Message>()
                .Join<Topic>((a, b) => b.ID == a.TopicID).Join<Topic, Forum>((b, c) => c.ID == b.ForumID)
                .Join<Forum, Category>((c, d) => d.ID == c.CategoryID)
                .Join<Topic, ActiveAccess>((b, access) => access.ForumID == b.ForumID);

            moderatePostsExpression.Where<Message, Topic, Forum, Category, ActiveAccess>((a, b, c, d, access) =>
                (a.Flags & 128) == 128 && (a.Flags & 8) != 8 && (b.Flags & 8) != 8 &&
                d.BoardID == boardId && access.ModeratorAccess && access.UserID == userId ||
                (a.Flags & 16) != 16 && (a.Flags & 8) != 8 && (b.Flags & 8) != 8 &&
                d.BoardID == boardId && (d.Flags & 1) == 1 && access.ModeratorAccess &&
                access.UserID == userId);

            var moderatePostsSql = moderatePostsExpression.Select(Sql.Count("1"))
                .ToMergedParamsSelectStatement();

            var countAlbumsSql = "0";

            if (showUserAlbums)
            {
                // -- count Albums
                var countAlbumsExpression = OrmLiteConfig.DialectProvider.SqlExpression<UserAlbum>();

                countAlbumsExpression.Where(u => u.UserID == userId);

                countAlbumsSql = countAlbumsExpression.Select(Sql.Count("1"))
                    .ToMergedParamsSelectStatement();
            }

            // -- count ReceivedThanks
            var countThanksExpression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

            countThanksExpression.Where(a => a.UserID == userId && (a.Flags & 1024) == 1024 && a.Notification);

            var countThanksSql = countThanksExpression.Select(Sql.Count("1"))
                .ToMergedParamsSelectStatement();

            // -- count Mention
            var countMentionExpression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

            countMentionExpression.Where(a => a.UserID == userId && (a.Flags & 512) == 512 && a.Notification);

            var countMentionSql = countMentionExpression.Select(Sql.Count("1"))
                .ToMergedParamsSelectStatement();

            // -- count Quoted
            var countQuotedExpression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

            countQuotedExpression.Where(a => a.UserID == userId && (a.Flags & 4096) == 4096 && a.Notification);

            var countQuotedSql = countQuotedExpression.Select(Sql.Count("1"))
                .ToMergedParamsSelectStatement();

            // -- count Unlocked Achievements
            var countAchievementsExpression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

            countAchievementsExpression.Where(a => a.UserID == userId && (a.Flags & 65536) == 65536 && a.Notification);

            var countAchievementsSql = countAchievementsExpression.Select(Sql.Count("1"))
                .ToMergedParamsSelectStatement();

            // -- count the notifications of the types without activity flags (only the alerts are stored unread)
            var countCustomExpression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

            countCustomExpression.Where(a => a.UserID == userId && a.Flags == 0 && a.TypeKey != null && a.Notification);

            var countCustomSql = countCustomExpression.Select(Sql.Count("1"))
                .ToMergedParamsSelectStatement();

            // -- count Watch Topics
            var countWatchTopicsExpression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

            countWatchTopicsExpression.Where(a => a.UserID == userId && a.Notification &&
                                                  ((a.Flags & 8192) == 8192 || (a.Flags & 16384) == 16384));

            var countWatchTopicsSql = countWatchTopicsExpression.Select(Sql.Count("1"))
                .ToMergedParamsSelectStatement();

            var countUnreadSql = "0";
            var lastUnreadSql = "null";

            if (showUnreadPMs)
            {
                // -- count Unread
                var countUnreadExpression = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>();

                countUnreadExpression.Where(x => x.ToUserId == userId && (x.Flags & 1) != 1);

                countUnreadSql = countUnreadExpression.Select(Sql.Count("1"))
                    .ToMergedParamsSelectStatement();

                // -- last Unread
                var lastUnreadExpression = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>()
                    .OrderByDescending<PrivateMessage>(x => x.Created).Limit(1);

                lastUnreadExpression.Where(x => x.ToUserId == userId && (x.Flags & 1) != 1);

                lastUnreadSql = lastUnreadExpression
                    .Select(lastUnreadExpression.Column<PrivateMessage>(x => x.Created))
                    .ToMergedParamsSelectStatement();
            }

            var countBuddiesSql = "0";
            var lastBuddySql = "null";

            if (showPendingBuddies)
            {
                // -- count Buddies
                var countBuddiesExpression = OrmLiteConfig.DialectProvider.SqlExpression<Buddy>();

                countBuddiesExpression.Where(x => x.ToUserID == userId && x.Approved == false);

                countBuddiesSql = countBuddiesExpression.Select(Sql.Count("1"))
                    .ToMergedParamsSelectStatement();

                // -- last Buddy
                var lastBuddyExpression = OrmLiteConfig.DialectProvider.SqlExpression<Buddy>()
                    .OrderByDescending<Buddy>(x => x.Requested).Limit(1);

                lastBuddyExpression.Where(x => x.ToUserID == userId && x.Approved == false);

                lastBuddySql = lastBuddyExpression
                    .Select(lastBuddyExpression.Column<Buddy>(x => x.Requested))
                    .ToMergedParamsSelectStatement();
            }

            // -- has Buddies
            var hasBuddiesExpression = OrmLiteConfig.DialectProvider.SqlExpression<Buddy>();

            hasBuddiesExpression.Where(x => x.FromUserID == userId || x.ToUserID == userId).Limit(1);

            var hasBuddiesSql = hasBuddiesExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

            // -- has Private Messages
            var hasPmsExpression = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>();

            hasPmsExpression.Where(x =>
                    x.FromUserId == userId && (x.Flags & 2) != 2 || x.ToUserId == userId && (x.Flags & 4) != 4)
                .Limit(1);

            var hasPmsSql = hasPmsExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

            expression.Take(1).Select<User>(a => new
            {
                a.ProviderUserKey,
                a.Suspended,
                a.SuspendedReason,
                TimeZoneUser = a.TimeZone,
                IsGuest =
                    Sql.Custom<bool>(
                        $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&4")})"),
                ModeratePosts = Sql.Custom($"({moderatePostsSql})"),
                WatchTopic = Sql.Custom($"({countWatchTopicsSql})"),
                ReceivedThanks = Sql.Custom($"({countThanksSql})"),
                Mention = Sql.Custom($"({countMentionSql})"),
                Quoted = Sql.Custom($"({countQuotedSql})"),
                UnlockedAchievements = Sql.Custom($"({countAchievementsSql})"),
                CustomNotifications = Sql.Custom($"({countCustomSql})"),
                UnreadPrivate = Sql.Custom($"({countUnreadSql})"),
                LastUnreadPrivate = Sql.Custom($"({lastUnreadSql})"),
                PendingBuddies = Sql.Custom($"({countBuddiesSql})"),
                LastPendingBuddies = Sql.Custom($"({lastBuddySql})"),
                NumAlbums = Sql.Custom($"({countAlbumsSql})"),
                UserHasBuddies =
                    Sql.Custom(
                        $"sign({OrmLiteConfig.DialectProvider.IsNullFunction(hasBuddiesSql, 0)})"),
                UserHasPrivateConversations = Sql.Custom(
                    $"sign({OrmLiteConfig.DialectProvider.IsNullFunction(hasPmsSql, 0)})")
            });

            return db.SingleAsync<UserLazyData>(expression);
        });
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
    public Task<List<User>> ListAdminsAsync(int? boardId = null)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

        expression.Join<VAccess>((u, v) => v.UserID == u.ID).Where<VAccess, User>((v, u) =>
            u.BoardID == (boardId ?? repository.BoardID) && (u.Flags & 4) != 4 && v.IsAdmin > 0 &&
            v.ForumID == 0

            // only approved users that are not deleted (the team page listed disabled admins)
            && (u.Flags & 2) == 2 && (u.Flags & 32) == 0).OrderBy<User>(u => u.DisplayName);

        return repository.DbAccess.ExecuteAsync(db => db.SelectAsync(expression));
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

        var users = await repository.DbAccess.ExecuteAsync(db =>
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

            expression.Where<User>(u => (u.Flags & 2) == 2 && u.BoardID == repository.BoardID && (u.Flags & 4) != 4 &&
                                        timeSinceLastLogin < u.LastVisit);

            expression.OrderBy(u => u.LastVisit);

            expression.Select<User>(u => new
            {
                UserID = u.ID,
                UserName = u.Name,
                UserDisplayName = u.DisplayName,
                IsCrawler = 0,
                UserCount = 1,
                IsActiveExcluded =
                    Sql.Custom<bool>(
                        $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&16")})"),
                IsGuest = Sql.Custom<bool>(
                    $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&4")})"),
                u.UserStyle,
                u.Suspended,
                u.LastVisit
            });

            return db.SelectAsync<ActiveUser>(expression);
        });

        return users;
    }

    /// <inheritdoc />
    public async Task<List<SimpleModerator>> GetForumModeratorsAsync()
    {
        var results = await repository.DbAccess.ExecuteAsync(db =>
        {
            // the users with the moderator access of a group or of their own access mask of the forum
            // (Moderate > Forum users, only the groups were listed and notified)
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

            expression
                .Join<VAccessFull>((usr, access) => access.UserID == usr.ID)
                .Join<VAccessFull, Forum>((access, f) => f.ID == access.ForumID)
                .Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                .Where<VAccessFull, User>(
                    (x, u) => x.ModeratorAccess > 0 && u.BoardID == repository.BoardID
                              // only approved users that are not disabled
                              && (u.Flags & 2) == 2 && (u.Flags & 32) == 0)
                .Select<User, VAccessFull, Forum, Category>((usr, access, f, c) => new
                {
                    CategoryID = c.ID,
                    CategoryName = c.Name,
                    access.ForumID,
                    ForumName = f.Name,
                    f.ParentID,
                    ModeratorID = usr.ID,
                    usr.Name,
                    usr.Email,
                    ModeratorBlockFlags = usr.BlockFlags,
                    usr.Avatar,
                    usr.DisplayName,
                    Style = usr.UserStyle,
                    usr.Suspended
                });

            return db.SelectAsync<SimpleModerator>(expression);
        });

        // the avatar image itself is not loaded (the list is cached), only if there is one
        var moderatorIds = results.Select(x => x.ModeratorID).Distinct().ToList();

        var withImage = (await repository.DbAccess.ExecuteAsync(
                             db => db.ColumnAsync<int>(
                                 db.From<User>().Where(u => Sql.In(u.ID, moderatorIds) && u.AvatarImage != null)
                                     .Select(u => u.ID)))).ToHashSet();

        results.FindAll(x => withImage.Contains(x.ModeratorID)).ForEach(x => x.AvatarImage = []);

        return [.. results.OrderByDescending(x => x.Name)];
    }

    /// <inheritdoc />
    public Task<List<User>> GetRegisteredUsersByMonthAsync(int boardId)
    {
        return repository.GetAsync(a => a.BoardID == boardId && a.Joined > DateTime.UtcNow - TimeSpan.FromDays(730));
    }

    /// <inheritdoc />
    public Task<List<int>> GetApprovedUserIdsAsync(int boardId)
    {
        return repository.DbAccess.ExecuteAsync(
            db => db.ColumnAsync<int>(
                db.From<User>().Where(u => u.BoardID == boardId && (u.Flags & 4) != 4 && (u.Flags & 2) == 2)
                    .Select(u => u.ID)));
    }

    /// <inheritdoc />
    public List<UserAvatar> GetAvatars(List<int> userIds)
    {
        return repository.DbAccess.Execute(
            db =>
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

                // the conditional becomes a CASE, a bare comparison is no column for every database (like the message list)
#pragma warning disable S1125
                expression.Where(u => Sql.In(u.ID, userIds)).Select(
                    u => new { u.ID, u.Avatar, HasAvatarImage = u.AvatarImage != null ? true : false });
#pragma warning restore S1125

                return db.Connection.Select<UserAvatar>(expression);
            });
    }

    /// <inheritdoc />
    public async Task<Tuple<User, Rank, VAccess>> GetBoardUserAsync(int userId, int boardId, bool includeNonApproved)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

        expression.LeftJoin<VAccess>((u, v) => v.UserID == u.ID).Join<Rank>((u, r) => r.ID == u.RankID);

        if (includeNonApproved)
        {
            expression.Where<VAccess, User>((v, u) => u.ID == userId && u.BoardID == boardId);
        }
        else
        {
            expression.Where<VAccess, User>(
                (v, u) => u.ID == userId && u.BoardID == boardId && (u.Flags & 2) == 2);
        }

        var users = await repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<User, Rank, VAccess>(expression));

        return users.FirstOrDefault();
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
        return repository.DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

                    var userBoardId = boardId;

                    Expression<Func<User, bool>> whereCriteria = u => u.BoardID == userBoardId;

                    // -- count total
                    var countTotalExpression = db.Connection.From<User>();

                    expression.Join<Rank>((u, r) => r.ID == u.RankID);

                    countTotalExpression.Where(whereCriteria);

                    expression.Where(whereCriteria);

                    // the users that are not approved yet (only for the admin)
                    if (!includeNonApproved)
                    {
                        countTotalExpression.And<User>(u => (u.Flags & 2) == 2);

                        expression.And<User>(u => (u.Flags & 2) == 2);
                    }

                    if (!includeGuests)
                    {
                        countTotalExpression.And<User>(u => (u.Flags & 4) != 4);

                        expression.And<User>(u => (u.Flags & 4) != 4);
                    }

                    // filter by name
                    if (name.IsSet())
                    {
                        countTotalExpression.And<User>(u => u.Name.Contains(name) || u.DisplayName.Contains(name));

                        expression.And<User>(u => u.Name.Contains(name) || u.DisplayName.Contains(name));
                    }

                    // filter by email
                    if (email.IsSet())
                    {
                        countTotalExpression.And<User>(u => u.Email.Contains(email));

                        expression.And<User>(u => u.Email.Contains(email));
                    }

                    // filter by date of registration
                    if (joinedDate.HasValue)
                    {
                        countTotalExpression.And<User>(u => u.Joined > joinedDate.Value);

                        expression.And<User>(u => u.Joined > joinedDate.Value);
                    }

                    // show only suspended ?
                    if (onlySuspended)
                    {
                        countTotalExpression.And<User>(u => u.Suspended != null);

                        expression.And<User>(u => u.Suspended != null);
                    }

                    // filter by rank
                    if (rankId.HasValue)
                    {
                        countTotalExpression.And<User>(u => u.RankID == rankId.Value);

                        expression.And<User>(u => u.RankID == rankId.Value);
                    }

                    // filter by group
                    if (groupId.HasValue)
                    {
                        countTotalExpression.UnsafeAnd(
                            $"""
                             exists(select 1 from {countTotalExpression.Table<UserGroup>()} x
                                                                            where x.{countTotalExpression.Column<UserGroup>(x => x.UserID)} = {countTotalExpression.Column<User>(x => x.ID, true)}
                                                                            and x.{countTotalExpression.Column<UserGroup>(x => x.GroupID)} = {groupId.Value})
                             """);

                        expression.UnsafeAnd(
                            $"""
                             exists(select 1 from {expression.Table<UserGroup>()} x
                                                                            where x.{expression.Column<UserGroup>(x => x.UserID)} = {expression.Column<User>(x => x.ID, true)}
                                                                            and x.{expression.Column<UserGroup>(x => x.GroupID)} = {groupId.Value})
                             """);
                    }

                    var countTotalSql = countTotalExpression
                        .Select(Sql.Count($"{countTotalExpression.Column<User>(x => x.ID)}")).ToSelectStatement();

                    expression.Select<User, Rank>(
                        (u, r) => new {
                                                 UserID = u.ID,
                                                 u.Name,
                                                 u.DisplayName,
                                                 u.Flags,
                                                 u.Suspended,
                                                 u.UserStyle,
                                                 u.Avatar,
                                                 u.AvatarImage,
                                                 u.Email,
                                                 u.Joined,
                                                 u.LastVisit,
                                                 u.NumPosts,
                                                 IsGuest = Sql.Custom<bool>($"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&4")})"),
                                                 RankName = r.Name,
                                                 TotalRows = Sql.Custom($"({countTotalSql})")
                                             });

                    expression.OrderBy(u => u.Name);

                    // Set Paging
                    expression.Page(pageIndex + 1, pageSize);

                    return db.Connection.Select<PagedUser>(expression);
                });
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
        return repository.DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

                    Expression<Func<User, bool>> whereCriteria = u => u.BoardID == boardId && (u.Flags & 2) == 2;

                    expression.Join<Rank>((u, r) => r.ID == u.RankID);

                    expression.Where(whereCriteria);

                    // only users with an identity
                    expression.And<User>(u => u.ProviderUserKey != null);

                    if (startLetter == char.MinValue)
                    {
                        // filter by name
                        if (name.IsSet())
                        {
                            expression.And<User>(u => u.Name.Contains(name) || u.DisplayName.Contains(name));
                        }
                    }
                    else if (startLetter == '#')
                    {
                        // the names that are listed under none of the letters
                        var noLetter = StartsWithNoneOf(BoardContext.Current.Get<ILocalization>().GetText("LANGUAGE", "CHARSET"));

                        if (noLetter is not null)
                        {
                            expression.And(noLetter);
                        }
                    }
                    else
                    {
                        // both cases, "like" is case-sensitive on PostgreSQL (and on SQLite for letters that aren't ASCII)
                        var upper = char.ToUpperInvariant(startLetter).ToString();
                        var lower = char.ToLowerInvariant(startLetter).ToString();

                        expression.And<User>(u => u.Name.StartsWith(upper) || u.Name.StartsWith(lower) ||
                                                  u.DisplayName.StartsWith(upper) ||
                                                  u.DisplayName.StartsWith(lower));
                    }

                    // Remove Guests amd deleted
                    expression.And<User>(u => (u.Flags & 4) != 4 && (u.Flags & 32) != 32);

                    // filter by posts
                    if (numPosts.HasValue)
                    {
                        switch (numPostCompare)
                        {
                            case 1:
                                expression.And<User>(u => u.NumPosts == numPosts.Value);
                                break;
                            case 2:
                                expression.And<User>(u => u.NumPosts <= numPosts.Value);
                                break;
                            case 3:
                                expression.And<User>(u => u.NumPosts >= numPosts.Value);
                                break;
                        }
                    }

                    // filter by rank
                    if (rankId.HasValue)
                    {
                        expression.And<User>(u => u.RankID == rankId.Value);
                    }

                    // filter by group
                    if (groupId.HasValue)
                    {
                        expression.UnsafeAnd(
                            $"""
                             exists(select 1 from {expression.Table<UserGroup>()} x
                                                                            where x.{expression.Column<UserGroup>(x => x.UserID)} = {expression.Column<User>(x => x.ID, true)}
                                                                            and x.{expression.Column<UserGroup>(x => x.GroupID)} = {groupId.Value})
                             """);
                    }

                    // -- count total
                    var countTotalExpression2 = expression;

                    var countTotalSql = countTotalExpression2
                        .Select(Sql.Count($"{countTotalExpression2.Column<User>(x => x.ID)}")).ToSelectStatement();

                    expression.Select<User, Rank>(
                        (u, r) => new {
                                                 UserID = u.ID,
                                                 u.Name,
                                                 u.DisplayName,
                                                 u.Flags,
                                                 u.Suspended,
                                                 u.UserStyle,
                                                 u.Avatar,
                                                 u.AvatarImage,
                                                 u.Email,
                                                 u.Joined,
                                                 u.LastVisit,
                                                 u.NumPosts,
                                                 IsGuest = Sql.Custom<bool>($"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&4")})"),
                                                 RankName = r.Name,
                                                 TotalRows = Sql.Custom($"({countTotalSql})")
                                             });

                    // Set Sorting
                    if (sortName is > 0)
                    {
                        if (sortName.Value == 1)
                        {
                            expression.OrderBy(u => u.Name);
                        }
                        else
                        {
                            expression.OrderByDescending(u => u.Name);
                        }
                    }

                    if (sortRank is > 0)
                    {
                        if (sortRank.Value == 1)
                        {
                            expression.OrderBy<Rank>(r => r.Name);
                        }
                        else
                        {
                            expression.OrderByDescending<Rank>(r => r.Name);
                        }
                    }

                    if (sortJoined is > 0)
                    {
                        if (sortJoined.Value == 1)
                        {
                            expression.OrderBy(u => u.Joined);
                        }
                        else
                        {
                            expression.OrderByDescending(u => u.Joined);
                        }
                    }

                    if (sortLastVisit is > 0)
                    {
                        if (sortLastVisit.Value == 1)
                        {
                            expression.OrderBy(u => u.LastVisit);
                        }
                        else
                        {
                            expression.OrderByDescending(u => u.LastVisit);
                        }
                    }

                    if (sortPosts is > 0)
                    {
                        if (sortPosts.Value == 1)
                        {
                            expression.OrderBy(u => u.NumPosts);
                        }
                        else
                        {
                            expression.OrderByDescending(u => u.NumPosts);
                        }
                    }

                    // Set Paging
                    expression.Page(pageIndex + 1, pageSize);

                    return db.Connection.Select<PagedUser>(expression);
                });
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
