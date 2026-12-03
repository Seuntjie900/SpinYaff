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

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;

using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// YAF Friends service. The methods without an actor work for the current user.
/// </summary>
public class Friends : IFriends, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Friends"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public Friends(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    private IForumActor CurrentUser => this.Get<ICurrentForumUser>();

    /// <inheritdoc />
    public bool AddRequest(int toUserId)
    {
        return this.AddRequest(this.CurrentUser, toUserId);
    }

    /// <inheritdoc />
    public bool AddRequest(IForumActor actor, int toUserId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        this.ClearCache(actor, toUserId);

        return this.GetRepository<Buddy>().AddRequest(actor.UserId, toUserId);
    }

    /// <inheritdoc />
    public void ApproveAllRequests()
    {
        this.ApproveAllRequests(this.CurrentUser);
    }

    /// <inheritdoc />
    public void ApproveAllRequests(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var users = this.GetRepository<Buddy>().GetReceivedRequests(actor.UserId);

        users.ForEach(user => this.ApproveRequest(actor, user));
    }

    /// <inheritdoc />
    public bool ApproveRequest(BuddyUser toUser)
    {
        return this.ApproveRequest(this.CurrentUser, toUser);
    }

    /// <inheritdoc />
    public bool ApproveRequest(IForumActor actor, BuddyUser fromUser)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(fromUser);

        this.ClearCache(actor, fromUser.UserID);

        return this.GetRepository<Buddy>().ApproveRequest(fromUser, actor.User);
    }

    /// <inheritdoc />
    public string ApproveRequest(IForumActor actor, int fromUserId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var user = this.GetRepository<User>().GetById(fromUserId);

        // only an existing request of that user can be approved
        return user is not null && this.ApproveRequest(actor, new BuddyUser { UserID = user.ID, Activity = user.Activity })
                   ? user.DisplayOrUserName()
                   : null;
    }

    /// <summary>
    /// Clears the cache of the current user and the other user.
    /// </summary>
    /// <param name="userId">
    /// The other user.
    /// </param>
    public void ClearCache(int userId)
    {
        this.ClearCache(this.CurrentUser, userId);
    }

    /// <summary>
    /// Clears the cache of the actor and the other user.
    /// </summary>
    private void ClearCache(IForumActor actor, int userId)
    {
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(actor.UserId));
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
    }

    /// <inheritdoc />
    public void DenyAllRequests()
    {
        this.DenyAllRequests(this.CurrentUser);
    }

    /// <inheritdoc />
    public void DenyAllRequests(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var users = this.GetRepository<Buddy>().GetReceivedRequests(actor.UserId)
            .Where(x => Convert.ToDateTime(x.Requested).AddDays(14) < DateTime.UtcNow);

        users.ForEach(user => this.DenyRequest(actor, user.UserID));
    }

    /// <inheritdoc />
    public void DenyRequest(int fromUserId)
    {
        this.DenyRequest(this.CurrentUser, fromUserId);
    }

    /// <inheritdoc />
    public void DenyRequest(IForumActor actor, int fromUserId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        this.ClearCache(actor, fromUserId);

        this.GetRepository<Buddy>().DenyRequest(fromUserId, actor.UserId);
    }

    /// <inheritdoc />
    public bool IsBuddy(int buddyUserId)
    {
        return this.IsBuddy(this.CurrentUser, buddyUserId);
    }

    /// <inheritdoc />
    public bool IsBuddy(IForumActor actor, int buddyUserId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (buddyUserId == actor.UserId)
        {
            return true;
        }

        var userBuddyList = this.GetRepository<Buddy>().Get(x => x.ToUserID == buddyUserId && x.FromUserID == actor.UserId);

        return !userBuddyList.NullOrEmpty();
    }

    /// <inheritdoc />
    public string Remove(int toUserId)
    {
        return this.Remove(this.CurrentUser, toUserId);
    }

    /// <inheritdoc />
    public string Remove(IForumActor actor, int toUserId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        this.ClearCache(actor, toUserId);

        this.GetRepository<Buddy>().Remove(actor.UserId, toUserId);

        return this.Get<IUserDisplayName>().GetNameById(toUserId);
    }

    /// <inheritdoc />
    public void RemoveRequest(IForumActor actor, int toUserId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        this.GetRepository<Buddy>().Delete(b => b.FromUserID == actor.UserId && b.ToUserID == toUserId);
    }

    /// <inheritdoc />
    public List<BuddyUser> GetFriends(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Buddy>().GetAllFriends(actor.UserId);
    }

    /// <inheritdoc />
    public List<BuddyUser> GetReceivedRequests(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Buddy>().GetReceivedRequests(actor.UserId);
    }

    /// <inheritdoc />
    public List<BuddyUser> GetSentRequests(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<Buddy>().GetSendRequests(actor.UserId);
    }
}
