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

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The EF implementation of <see cref="IBuddyStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfBuddyStore(IRepository<Buddy> repository, IYafDbContextFactory factory) : IBuddyStore
{
    /// <inheritdoc />
    public bool AddRequest(int fromUserId, int toUserId)
    {
        // nobody can be their own friend
        if (fromUserId == toUserId)
        {
            return false;
        }

        if (repository.Exists(x => x.FromUserID == fromUserId && x.ToUserID == toUserId))
        {
            return false;
        }

        if (repository.Exists(x => x.FromUserID == toUserId && x.ToUserID == fromUserId))
        {
            repository.Insert(
                new Buddy
                {
                    FromUserID = fromUserId, ToUserID = toUserId, Approved = true, Requested = DateTime.UtcNow
                });

            repository.UpdateOnly(
                () => new Buddy { Approved = true },
                b => b.FromUserID == toUserId && b.ToUserID == fromUserId);

            return true;
        }

        repository.Insert(
            new Buddy
            {
                FromUserID = fromUserId,
                ToUserID = toUserId,
                Approved = false,
                Requested = DateTime.UtcNow
            });

        return false;
    }

    /// <inheritdoc />
    public bool ApproveRequest(BuddyUser fromUser, User toUser)
    {
        if (!repository.Exists(x => x.FromUserID == fromUser.UserID && x.ToUserID == toUser.ID))
        {
            return false;
        }

        repository.UpdateOnly(
            () => new Buddy { Approved = true },
            b => b.FromUserID == fromUser.UserID && b.ToUserID == toUser.ID);

        if (toUser.Activity)
        {
            BoardContext.Current.Get<IActivityStream>().AddBecomeFriendsToStream(toUser.ID, fromUser.UserID);
        }

        if (repository.Exists(x => x.FromUserID == toUser.ID && x.ToUserID == fromUser.UserID))
        {
            return true;
        }

        repository.Insert(
            new Buddy
            {
                FromUserID = toUser.ID, ToUserID = fromUser.UserID, Approved = true, Requested = DateTime.UtcNow
            });

        if (fromUser.Activity)
        {
            BoardContext.Current.Get<IActivityStream>().AddBecomeFriendsToStream(fromUser.UserID, toUser.ID);
        }

        return true;
    }

    /// <inheritdoc />
    public void DenyRequest(int fromUserId, int toUserId)
    {
        repository.Delete(b => b.FromUserID == fromUserId && b.ToUserID == toUserId);
    }

    /// <inheritdoc />
    public void RemoveRequest(int toUserId)
    {
        repository.Delete(b => b.FromUserID == BoardContext.Current.PageUserID && b.ToUserID == toUserId);
    }

    /// <inheritdoc />
    public void Remove(int fromUserId, int toUserId)
    {
        // a friendship is stored for both members: the other member listed the removed friend still as a friend
        repository.Delete(
            x => x.FromUserID == fromUserId && x.ToUserID == toUserId
                 || x.FromUserID == toUserId && x.ToUserID == fromUserId);
    }

    /// <inheritdoc />
    public List<BuddyUser> GetAllFriends(int userId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from b in context.Set<Buddy>()
                join u in context.Set<User>() on b.ToUserID equals u.ID
                where (u.Flags & 2) == 2 && (u.Flags & 32) != 32 && b.FromUserID == userId && b.Approved
                select new BuddyUser
                {
                    UserID = u.ID,
                    Name = u.Name,
                    DisplayName = u.DisplayName,
                    Joined = u.Joined,
                    NumPosts = u.NumPosts,
                    Approved = b.Approved,
                    Requested = b.Requested,
                    UserStyle = u.UserStyle,
                    Suspended = u.Suspended,
                    Avatar = u.Avatar,
                    AvatarImage = u.AvatarImage
                }).AsEnumerable().DistinctBy(x => x.UserID).OrderBy(x => x.Name)
        ];
    }

    /// <inheritdoc />
    public List<BuddyUser> GetReceivedRequests(int userId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from b in context.Set<Buddy>()
                join u in context.Set<User>() on b.FromUserID equals u.ID
                where (u.Flags & 2) == 2 && (u.Flags & 32) != 32 && b.ToUserID == userId && !b.Approved
                select new BuddyUser
                {
                    UserID = u.ID,
                    Name = u.Name,
                    DisplayName = u.DisplayName,
                    Joined = u.Joined,
                    NumPosts = u.NumPosts,
                    Approved = b.Approved,
                    Requested = b.Requested,
                    UserStyle = u.UserStyle,
                    Suspended = u.Suspended,
                    Avatar = u.Avatar,
                    AvatarImage = u.AvatarImage,
                    Activity = u.Activity
                }).AsEnumerable().DistinctBy(x => x.UserID).OrderBy(x => x.Name)
        ];
    }

    /// <inheritdoc />
    public List<BuddyUser> GetSendRequests(int userId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from b in context.Set<Buddy>()
                join u in context.Set<User>() on b.ToUserID equals u.ID
                where (u.Flags & 2) == 2 && (u.Flags & 32) != 32 && b.FromUserID == userId && !b.Approved
                select new BuddyUser
                {
                    UserID = u.ID,
                    Name = u.Name,
                    DisplayName = u.DisplayName,
                    Joined = u.Joined,
                    NumPosts = u.NumPosts,
                    Approved = b.Approved,
                    Requested = b.Requested,
                    UserStyle = u.UserStyle,
                    Suspended = u.Suspended,
                    Avatar = u.Avatar,
                    AvatarImage = u.AvatarImage
                }).AsEnumerable().DistinctBy(x => x.UserID).OrderBy(x => x.Name)
        ];
    }
}
