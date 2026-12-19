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

using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// The YAF Activity Stream.
/// </summary>
internal class ActivityStream : IActivityStream, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ActivityStream"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public ActivityStream(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; protected set; }

    /// <summary>
    /// Adds the New Topic to the PageUser's ActivityStream
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    public void AddTopicToStream(User user, int topicId, int messageId, string topicTitle, string message)
    {
        var flags = new ActivityFlags { CreatedTopic = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               TypeKey = SpinYaff.Core.Notifications.ActivityTypeResolver.MapFromFlags(flags.BitValue),
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = user.ID,
                               Notification = false,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));
    }

    /// <summary>
    /// Adds the Reply to the PageUser's ActivityStream
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    public void AddReplyToStream(User user, int topicId, int messageId, string topicTitle, string message)
    {
        var flags = new ActivityFlags { CreatedReply = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               TypeKey = SpinYaff.Core.Notifications.ActivityTypeResolver.MapFromFlags(flags.BitValue),
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = user.ID,
                               Notification = false,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));
    }

    /// <summary>
    /// Adds the New Watch Topic to the PageUser's ActivityStream
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="fromUserId">
    /// The from PageUser Id.
    /// </param>
    public void AddWatchTopicToStream(User user, int topicId, int messageId, string topicTitle, string message, int fromUserId)
    {
        var flags = new ActivityFlags { WatchForumReply = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               TypeKey = SpinYaff.Core.Notifications.ActivityTypeResolver.MapFromFlags(flags.BitValue),
                               FromUserID = fromUserId,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = user.ID,
                               Notification = true,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));

        // the notification count of the user is in the cached lazy data (it was cached for up to 10 minutes)
        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.ActiveUserLazyData, user.ID));
    }

    /// <summary>
    /// Adds the Watch Reply to the PageUser's ActivityStream
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="fromUserId">
    /// The from PageUser Id.
    /// </param>
    public void AddWatchReplyToStream(User user, int topicId, int messageId, string topicTitle, string message, int fromUserId)
    {
        var flags = new ActivityFlags { WatchTopicReply = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               TypeKey = SpinYaff.Core.Notifications.ActivityTypeResolver.MapFromFlags(flags.BitValue),
                               FromUserID = fromUserId,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = user.ID,
                               Notification = true,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));

        // the notification count of the user is in the cached lazy data (it was cached for up to 10 minutes)
        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.ActiveUserLazyData, user.ID));
    }

    /// <summary>
    /// Add Mention to Users Stream
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="fromUserId">
    /// The from user id.
    /// </param>
    public void AddMentionToStream(int userId, int topicId, int messageId, int fromUserId)
    {
        this.Notify(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.Mention,
                    Recipients = RecipientSpec.User(userId),
                    FromUserId = fromUserId,
                    TopicId = topicId,
                    MessageId = messageId
                });
    }

    /// <summary>
    /// Add Quoting to Users Stream
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="fromUserId">
    /// The from user id.
    /// </param>
    public void AddQuotingToStream(int userId, int topicId, int messageId, int fromUserId)
    {
        this.Notify(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.Quote,
                    Recipients = RecipientSpec.User(userId),
                    FromUserId = fromUserId,
                    TopicId = topicId,
                    MessageId = messageId
                });
    }

    /// <summary>
    /// The add thanks received to stream.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="fromUserId">
    /// The from user id.
    /// </param>
    public void AddThanksReceivedToStream(int userId, int topicId, int messageId, int fromUserId)
    {
        this.Notify(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.ThanksReceived,
                    Recipients = RecipientSpec.User(userId),
                    FromUserId = fromUserId,
                    TopicId = topicId,
                    MessageId = messageId
                });
    }

    /// <summary>
    /// The add thanks given to stream.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="fromUserId">
    /// The from user id.
    /// </param>
    public void AddThanksGivenToStream(int userId, int topicId, int messageId, int fromUserId)
    {
        var flags = new ActivityFlags { GivenThanks = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               TypeKey = SpinYaff.Core.Notifications.ActivityTypeResolver.MapFromFlags(flags.BitValue),
                               FromUserID = fromUserId,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = userId,
                               Notification = false,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);
    }

    /// <summary>
    /// Adds the become friends to stream.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="fromUserId">From user identifier.</param>
    public void AddBecomeFriendsToStream(int userId, int fromUserId)
    {
        // not an alert: stored as read, like before
        this.Notify(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.BecameFriends,
                    Recipients = RecipientSpec.User(userId),
                    FromUserId = fromUserId
                });
    }

    /// <summary>
    /// Adds the notification of an unlocked achievement.
    /// </summary>
    /// <param name="user">The user who has unlocked the achievement.</param>
    /// <param name="achievementId">The achievement id.</param>
    public void AddAchievementToStream(User user, int achievementId)
    {
        ArgumentNullException.ThrowIfNull(user);

        this.Notify(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.AchievementUnlocked,
                    Recipients = RecipientSpec.User(user.ID),
                    AchievementId = achievementId
                });
    }

    /// <summary>
    /// Sends a notification of the forum through the notification service (the methods of the stream are
    /// synchronous).
    /// </summary>
    /// <param name="request">The request.</param>
    private void Notify(NotificationRequest request)
    {
        this.Get<INotificationService>().SendAsync(request).GetAwaiter().GetResult();
    }
}
