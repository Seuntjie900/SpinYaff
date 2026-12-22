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

namespace SpinYaff.Core.Services;

using System;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Models;

/// <summary>
///     YAF Read Tracking Methods
/// </summary>
internal class ReadTrackCurrentUser : IReadTrackCurrentUser, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReadTrackCurrentUser" /> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ReadTrackCurrentUser(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    ///     Gets the last visit.
    /// </summary>
    public DateTime LastRead
    {
        get
        {
            DateTime? lastRead = null;

            if (this.UseDatabaseReadTracking)
            {
                var lastForumRead = this.GetRepository<ForumReadTracking>().Get(t => t.UserID == this.CurrentUserId).MaxBy(t => t.LastAccessDate);

                var lastTopicRead = this.GetRepository<TopicReadTracking>().Get(t => t.UserID == this.CurrentUserId).MaxBy(t => t.LastAccessDate);

                if (lastForumRead != null && lastTopicRead != null)
                {
                    lastRead = lastForumRead.LastAccessDate > lastTopicRead.LastAccessDate ? lastForumRead.LastAccessDate : lastTopicRead.LastAccessDate;
                }
                else
                {
                    if (lastForumRead != null)
                    {
                        lastRead = lastForumRead.LastAccessDate;
                    }
                    else
                    {
                        if (lastTopicRead != null)
                        {
                            lastRead = lastTopicRead.LastAccessDate;
                        }
                    }
                }
            }
            else
            {
                lastRead = this.SessionService.LastVisit;
            }

            return lastRead ?? DateTimeHelper.SqlDbMinTime();
        }
    }

    /// <summary>
    /// Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    ///     Gets the current user id.
    /// </summary>
    protected int CurrentUserId => BoardContext.Current.PageUserID;

    /// <summary>
    ///     Gets a value indicating whether this user is guest.
    /// </summary>
    /// <value>
    ///     <c>true</c> if this user is guest; otherwise, <c>false</c>.
    /// </value>
    protected bool IsGuest => BoardContext.Current.IsGuest;

    /// <summary>
    /// Gets a value indicating whether [use database read tracking].
    /// </summary>
    /// <value>
    ///   <c>true</c> if [use database read tracking]; otherwise, <c>false</c>.
    /// </value>
    protected bool UseDatabaseReadTracking => BoardContext.Current.BoardSettings.UseReadTrackingByDatabase && !this.IsGuest;

    /// <summary>
    /// Gets the session service of the request (resolved once, it has the lifetime of the request like this
    /// service; the forum index reads the last visit for every forum).
    /// </summary>
    private ISessionService SessionService => field ??= this.Get<ISessionService>();

    /// <summary>
    ///     The get forum read.
    /// </summary>
    /// <param name="forumId">The forum ID of the Forum</param>
    /// <param name="readTimeOverride">The read Time Override.</param>
    /// <returns>
    ///     Returns the DateTime object from the Forum ID.
    /// </returns>
    public DateTime GetForumRead(int forumId, DateTime? readTimeOverride)
    {
        DateTime? readTime;

        if (this.UseDatabaseReadTracking)
        {
            readTime = readTimeOverride ?? this.GetRepository<ForumReadTracking>().LastRead(this.CurrentUserId, forumId);
        }
        else
        {
            readTime = this.GetSessionForumRead(forumId) ?? this.LastRead;
        }

        return readTime ?? DateTimeHelper.SqlDbMinTime();
    }

    /// <summary>
    ///     The get topic read.
    /// </summary>
    /// <param name="topicId">The topicID you wish to find the DateTime object for.</param>
    /// <param name="readTimeOverride">The read Time Override.</param>
    /// <returns>
    ///     Returns the DateTime object from the topicID.
    /// </returns>
    public DateTime GetTopicRead(int topicId, DateTime? readTimeOverride)
    {
        DateTime? readTime;

        if (this.UseDatabaseReadTracking)
        {
            readTime = readTimeOverride ?? this.GetRepository<TopicReadTracking>().LastRead(this.CurrentUserId, topicId);
        }
        else
        {
            readTime = this.GetSessionTopicRead(topicId) ?? this.LastRead;
        }

        return readTime ?? DateTimeHelper.SqlDbMinTime();
    }

    /// <summary>
    /// Gets the time the user last opened the topic itself (not the read time of its forum or of the last visit).
    /// </summary>
    /// <param name="topicId">The topic id.</param>
    /// <returns>
    /// The read time, <see langword="null"/> when the user is a guest or never opened the topic.
    /// </returns>
    public DateTime? GetTopicVisit(int topicId)
    {
        if (this.IsGuest)
        {
            return null;
        }

        return this.UseDatabaseReadTracking
                   ? this.GetRepository<TopicReadTracking>().LastRead(this.CurrentUserId, topicId)
                   : this.GetSessionTopicRead(topicId);
    }

    /// <summary>
    ///     The set forum read.
    /// </summary>
    /// <param name="forumId">The forum ID of the Forum</param>
    public void SetForumRead(int forumId)
    {
        if (this.UseDatabaseReadTracking)
        {
            this.GetRepository<ForumReadTracking>().AddOrUpdate(this.CurrentUserId, forumId);
        }
        else
        {
            this.SessionService.SetForumRead(forumId, DateTime.UtcNow);
        }
    }

    /// <summary>
    ///     The set topic read.
    /// </summary>
    /// <param name="topicId">The topic id to mark read.</param>
    public void SetTopicRead(int topicId)
    {
        if (this.UseDatabaseReadTracking)
        {
            this.GetRepository<TopicReadTracking>().AddOrUpdate(this.CurrentUserId, topicId);
        }
        else
        {
            this.SessionService.SetTopicRead(topicId, DateTime.UtcNow);
        }
    }

    /// <summary>
    ///     Gets the session forum read.
    /// </summary>
    /// <param name="forumId">The forum id.</param>
    /// <returns>
    ///     The get session forum read.
    /// </returns>
    private DateTime? GetSessionForumRead(int forumId)
    {
        var forumReadHashtable = this.SessionService.ForumRead;

        if (forumReadHashtable != null && forumReadHashtable.ContainsKey(forumId))
        {
            return forumReadHashtable[forumId].ToType<DateTime>();
        }

        return null;
    }

    /// <summary>
    ///     Gets the session topic read.
    /// </summary>
    /// <param name="topicId">The topic id.</param>
    /// <returns>
    ///     The get session topic read.
    /// </returns>
    private DateTime? GetSessionTopicRead(int topicId)
    {
        var topicReadHashtable = this.SessionService.TopicRead;

        if (topicReadHashtable != null && topicReadHashtable.ContainsKey(topicId))
        {
            return topicReadHashtable[topicId].ToType<DateTime>();
        }

        return null;
    }

    /// <inheritdoc />
    public void SetTopicUnread(int forumId, int topicId, DateTime readTime)
    {
        if (this.IsGuest)
        {
            return;
        }

        // a topic is read until the later time of the topic and of its forum
        var forumRead = this.GetForumRead(forumId, null);

        if (forumRead > readTime)
        {
            // the other topics with posts between the two times were read with the forum, they stay read
            var keepRead = this.GetRepository<Topic>()
                .Get(t => t.ForumID == forumId && t.ID != topicId && t.LastPosted > readTime && t.LastPosted <= forumRead)
                .Select(t => t.ID)
                .ToList();

            if (this.UseDatabaseReadTracking)
            {
                this.GetRepository<TopicReadTracking>().KeepRead(this.CurrentUserId, keepRead, forumRead);
                this.GetRepository<ForumReadTracking>().SetLastRead(this.CurrentUserId, forumId, readTime);
            }
            else
            {
                keepRead.Where(id => this.GetTopicRead(id, null) < forumRead).ToList()
                    .ForEach(id => this.SessionService.SetTopicRead(id, forumRead));

                this.SessionService.SetForumRead(forumId, readTime);
            }
        }

        if (this.UseDatabaseReadTracking)
        {
            this.GetRepository<TopicReadTracking>().SetLastRead(this.CurrentUserId, topicId, readTime);
        }
        else
        {
            this.SessionService.SetTopicRead(topicId, readTime);
        }
    }

    /// <inheritdoc />
    public async Task<bool> MarkTopicUnreadAsync(int forumId, int topicId, int? messageId)
    {
        var messages = this.GetRepository<Message>();

        DateTime readTime;

        if (messageId.HasValue)
        {
            var message = await messages.GetByIdAsync(messageId.Value);

            if (message is null || message.TopicID != topicId)
            {
                return false;
            }

            // the posts before it stay read (posts of the same second: MySQL saves whole seconds)
            readTime = await messages.GetPostedTimeAsync(topicId, message.Posted) ?? message.Posted.AddSeconds(-1);
        }
        else
        {
            var first = await messages.GetPostedTimeAsync(topicId, null);

            if (first is null)
            {
                return false;
            }

            readTime = first.Value.AddSeconds(-1);
        }

        this.SetTopicUnread(forumId, topicId, readTime);

        return true;
    }
}
