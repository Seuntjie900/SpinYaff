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
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Web;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// The YAF Send Notification.
/// </summary>
internal class SendNotification : ISendNotification, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SendNotification"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public SendNotification(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets the board settings.
    /// </summary>
    /// <value>
    /// The board settings.
    /// </value>
    public BoardSettings BoardSettings => this.Get<BoardSettings>();

    /// <summary>
    /// Sends Notifications to Moderators that Message Needs Approval
    /// </summary>
    /// <param name="forumId">The forum id.</param>
    /// <param name="newMessageId">The new message id.</param>
    /// <param name="isSpamMessage">if set to <c>true</c> [is spam message].</param>
    public async Task ToModeratorsThatMessageNeedsApprovalAsync(int forumId, int newMessageId, bool isSpamMessage)
    {
        var template = isSpamMessage
                           ? "NOTIFICATION_ON_MODERATOR_SPAMMESSAGE_APPROVAL"
                           : "NOTIFICATION_ON_MODERATOR_MESSAGE_APPROVAL";

        var adminLink = this.Get<ILinkBuilder>().GetAbsoluteLink(ForumPages.Moderate_UnapprovedPosts, new {f = forumId});

        // the moderators of the forum (by id, the names are only unique per board): the mail, and the notification
        // list for the moderators who switch it on
        await this.Get<INotificationService>().SendAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.MessageNeedsApproval,
                    Recipients = RecipientSpec.ForumModerators(forumId),
                    Entity = new EntityRef("Forum.UnapprovedMessage", newMessageId.ToString(CultureInfo.InvariantCulture)),
                    Url = adminLink,
                    Payload = new { Title = await this.GetForumNameAsync(forumId) },
                    EmailTemplate = template,
                    EmailSubjectTag = template,
                    EmailUserName = true,
                    TemplateParams =
                        {
                            ["{adminlink}"] = adminLink,
                            ["{forumlink}"] = this.Get<ILinkBuilder>().ForumUrl
                        }
                });
    }

    /// <summary>
    /// Sends Notifications to Moderators that a Message was Reported
    /// </summary>
    /// <param name="pageForumId">
    /// The page Forum ID.
    /// </param>
    /// <param name="reportedMessageId">
    /// The reported message id.
    /// </param>
    /// <param name="reporter">
    /// The reporter.
    /// </param>
    /// <param name="reportText">
    /// The report Text.
    /// </param>
    public async Task ToModeratorsThatMessageWasReportedAsync(
        int pageForumId,
        int reportedMessageId,
        int reporter,
        string reportText)
    {
        try
        {
            var adminLink = this.Get<ILinkBuilder>().GetAbsoluteLink(
                ForumPages.Moderate_ReportedPosts,
                new {f = pageForumId});

            // the moderators of the forum (by id, the names are only unique per board): the mail, and the
            // notification list for the moderators who switch it on
            await this.Get<INotificationService>().SendAsync(
                new NotificationRequest
                    {
                        TypeKey = NotificationTypeKeys.MessageReported,
                        Recipients = RecipientSpec.ForumModerators(pageForumId),
                        FromUserId = reporter,
                        Entity = new EntityRef(
                            "Forum.ReportedMessage",
                            reportedMessageId.ToString(CultureInfo.InvariantCulture)),
                        Url = adminLink,
                        Payload = new { Title = await this.GetForumNameAsync(pageForumId) },
                        EmailUserName = true,
                        TemplateParams =
                            {
                                ["{reason}"] = reportText,
                                ["{reporter}"] = this.Get<IUserDisplayName>().GetNameById(reporter),
                                ["{adminlink}"] = adminLink
                            }
                    });
        }
        catch (Exception x)
        {
            // report exception to the forum's event log
            this.Get<ILogger<SendNotification>>().Error(
                x,
                $"Send Message Report Notification Error for UserID {BoardContext.Current.PageUserID}");
        }
    }


    /// <summary>
    /// The to watching users.
    /// </summary>
    /// <param name="messageId">
    ///     The message Id.
    /// </param>
    public Task ToWatchingUsersAsync(int messageId)
    {
        var message = this.GetRepository<Message>().GetMessage(messageId);

        return this.Get<ISendNotification>().ToWatchingUsersAsync(message);
    }

    /// <summary>
    /// The to watching users.
    /// </summary>
    /// <param name="message">
    ///     The new message.
    /// </param>
    /// <param name="newTopic">
    ///     Indicates if Post is New Topic or reply
    /// </param>
    /// The to watching users.
    public async Task ToWatchingUsersAsync(Message message, bool newTopic = false)
    {
        var boardName = this.BoardSettings.Name;

        // cleaned body as text, without hidden content (hide, hide-reply, hide-thanks, ...): it is only shown in the forum
        var bodyText = this.Get<IBadWordReplace>()
            .Replace(
                BBCodeHelper.StripBBCode(
                    HtmlTagHelper.StripHtml(
                        HtmlTagHelper.CleanHtmlString(
                            this.Get<IFormatMessage>().RemoveHiddenBBCodeContent(message.MessageText)))))
            .RemoveMultipleWhitespace();

        var topicLink = this.Get<ILinkBuilder>().GetAbsoluteLink(
            ForumPages.Post,
            new { m = message.ID, name = message.Topic.TopicName });

        // one notification: the notification list (users with the activity stream), the mail and the push
        // notifications; the watchers of the topic and of its forum who (still) can read the forum, without the poster
        var request = new NotificationRequest
                          {
                              TypeKey = newTopic
                                            ? NotificationTypeKeys.WatchForumReply
                                            : NotificationTypeKeys.WatchTopicReply,
                              Recipients = RecipientSpec.Union(
                                  RecipientSpec.TopicWatchers(message.TopicID),
                                  RecipientSpec.ForumWatchers(message.Topic.ForumID)),
                              ExcludeUserId = message.UserID,
                              FromUserId = message.UserID,
                              TopicId = message.TopicID,
                              MessageId = message.ID,
                              Url = topicLink,
                              TemplateParams =
                                  {
                                      ["{topic}"] =
                                          HttpUtility.HtmlDecode(
                                              this.Get<IBadWordReplace>().Replace(message.Topic.TopicName)),
                                      ["{postedby}"] = this.Get<IUserDisplayName>().GetNameById(message.UserID),
                                      ["{body}"] = bodyText,
                                      ["{bodytruncated}"] = bodyText.Truncate(160),
                                      ["{link}"] = topicLink,
                                      ["{subscriptionlink}"] = this.Get<ILinkBuilder>().GetAbsoluteLink(
                                          ForumPages.Profile_Subscriptions)
                                  },
                              PushContent = recipient =>
                                  {
                                      var subject = string.Format(
                                          this.Get<ILocalization>().GetText(
                                              "COMMON",
                                              "TOPIC_NOTIFICATION_SUBJECT",
                                              recipient.LanguageFile),
                                          boardName);

                                      var notification = this.Get<ISendPushNotification>().GetTopicNotification(
                                          message,
                                          newTopic,
                                          subject,
                                          topicLink,
                                          recipient.LanguageFile);

                                      // the unread notifications of the watched topics (with this one)
                                      notification.UnreadCount = this.GetRepository<Activity>()
                                          .GetUnreadWatchTopics(recipient.User.ID);

                                      return notification;
                                  }
                          };

        await this.Get<INotificationService>().SendAsync(request);
    }


    /// <summary>
    /// Send email to the Newly Created PageUser with
    /// his Account Info (Pass)
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="pass">
    ///     The pass.
    /// </param>
    /// <param name="templateName">
    ///     The template Name.
    /// </param>
    public Task SendRegistrationNotificationToUserAsync(
        AspNetUsers user,
        string pass,
        string templateName)
    {
        ArgumentNullException.ThrowIfNull(user);

        // the user of the forum may not exist yet: the address, in the language of the page (as before); an error is
        // thrown to the caller (as before)
        return this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.Created,
                    Recipients = RecipientSpec.Email(user.Email, user.UserName),
                    EmailTemplate = templateName,
                    ThrowOnFailure = true,
                    TemplateParams =
                        {
                            ["{user}"] = user.UserName, ["{email}"] = user.Email, ["{pass}"] = pass
                        }
                });
    }

    /// <summary>
    /// Sends notification that the PageUser was awarded with a Medal
    /// </summary>
    /// <param name="toUserId">To user id.</param>
    /// <param name="medalName">Name of the medal.</param>
    public async Task ToUserWithNewMedalAsync(int toUserId, string medalName)
    {
        await this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.MedalAwarded,
                    Recipients = RecipientSpec.User(toUserId),
                    TemplateParams = { ["{medalname}"] = medalName }
                });
    }

    /// <summary>
    /// Sends the role un assignment notification.
    /// </summary>
    /// <param name="user">The user (the mail is in the language of the user).</param>
    /// <param name="removedRoles">The removed roles.</param>
    public Task SendRoleUnAssignmentNotificationAsync(User user, List<string> removedRoles)
    {
        ArgumentNullException.ThrowIfNull(user);

        return this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.RoleUnassigned,
                    Recipients = RecipientSpec.User(user.ID),
                    EmailUserName = true,
                    TemplateParams =
                        {
                            ["{roles}"] = removedRoles.ToDelimitedString(","),
                            ["{forumname}"] = this.BoardSettings.Name
                        }
                });
    }

    /// <summary>
    /// Sends the role assignment notification.
    /// </summary>
    /// <param name="user">The user (the mail is in the language of the user).</param>
    /// <param name="addedRoles">The added roles.</param>
    public Task SendRoleAssignmentNotificationAsync(User user, List<string> addedRoles)
    {
        ArgumentNullException.ThrowIfNull(user);

        return this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.RoleAssigned,
                    Recipients = RecipientSpec.User(user.ID),
                    EmailUserName = true,
                    TemplateParams =
                        {
                            ["{roles}"] = addedRoles.ToDelimitedString(","),
                            ["{forumname}"] = this.BoardSettings.Name
                        }
                });
    }

    /// <summary>
    /// Sends a new user notification email to all emails in the NotificationOnUserRegisterEmailList
    /// Setting
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="userId">The user id.</param>
    public async Task SendRegistrationNotificationEmailAsync(AspNetUsers user, int userId)
    {
        if (this.BoardSettings.NotificationOnUserRegisterEmailList.IsNotSet())
        {
            return;
        }

        // the addresses of the board setting, in the language of the board
        var language = this.BoardSettings.Language;

        var recipients = this.BoardSettings.NotificationOnUserRegisterEmailList.Split(';')
            .Where(email => email.Trim().IsSet()).Select(email => RecipientSpec.Email(email.Trim(), null, language));

        await this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.RegisteredAdmin,
                    Recipients = RecipientSpec.Union([.. recipients]),
                    TemplateParams =
                        {
                            ["{adminlink}"] = this.Get<ILinkBuilder>().GetAbsoluteLink(
                                ForumPages.Admin_EditUser,
                                new {u = userId}),
                            ["{user}"] = user.UserName,
                            ["{email}"] = user.Email
                        }
                });
    }

    /// <summary>
    /// Sends a spam bot notification to admins.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="userId">The user id.</param>
    public async Task SendSpamBotNotificationToAdminsAsync(AspNetUsers user, int userId)
    {
        // the admin groups of the board (by the admin flag, the name can be changed)
        var adminGroupIds = this.GetRepository<Group>().List(boardId: BoardContext.Current.PageBoardID)
            .Where(group => group.GroupFlags.IsAdmin).Select(group => group.ID).ToList();

        var emails = new List<string>();

        foreach (var adminGroupId in adminGroupIds)
        {
            emails.AddRange(await this.GetRepository<User>().GroupEmailsAsync(adminGroupId));
        }

        // the addresses of the admins (as before without their language: the language of the page)
        await this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.SpamBotAdmin,
                    Recipients = RecipientSpec.Union([.. emails.Where(email => email.IsSet()).Select(email => RecipientSpec.Email(email))]),
                    TemplateParams =
                        {
                            ["{adminlink}"] = this.Get<ILinkBuilder>().GetAbsoluteLink(
                                ForumPages.Admin_EditUser,
                                new {u = userId}),
                            ["{user}"] = user.UserName,
                            ["{email}"] = user.Email
                        }
                });
    }

    /// <summary>
    /// Sends the user welcome notification.
    /// </summary>
    /// <param name="user">The user.</param>
    public async Task SendUserWelcomeNotificationAsync(User user)
    {
        if (this.BoardSettings.SendWelcomeNotificationAfterRegister.Equals(0))
        {
            return;
        }

        if (this.BoardSettings.AllowPrivateMessages
            && this.BoardSettings.SendWelcomeNotificationAfterRegister.Equals(2))
        {
            // the welcome as a private message of the host admin: the text of the mail
            var notifyUser = new TemplateEmail("NOTIFICATION_ON_WELCOME_USER")
                                 {
                                     TemplateParams = {["{user}"] = user.DisplayOrUserName()}
                                 };

            var emailBody = notifyUser.ProcessTemplate("NOTIFICATION_ON_WELCOME_USER_TEXT");

            var hostUsers = await this.GetRepository<User>()
                .GetAsync(u => u.BoardID == BoardContext.Current.PageBoardID && (u.Flags & 1) == 1);

            var hostUser = hostUsers.FirstOrDefault();

            if (hostUser != null)
            {
                await this.GetRepository<PrivateMessage>().InsertAsync(
                    new PrivateMessage
                        {
                            Created = DateTime.UtcNow,
                            Flags = 0,
                            FromUserId = hostUser.ID,
                            ToUserId = user.ID,
                            Body = emailBody
                        });
            }
        }
        else
        {
            // the address of the new user, in the language of the page (as before)
            await this.NotifyAsync(
                new NotificationRequest
                    {
                        TypeKey = NotificationTypeKeys.Welcome,
                        Recipients = RecipientSpec.Email(user.Email, user.DisplayOrUserName())
                    });
        }
    }

    /// <summary>
    /// Sends the verification email.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="email">The email.</param>
    /// <param name="userId">The user identifier.</param>
    /// <param name="newUsername">The new username.</param>
    public async Task SendVerificationEmailAsync(
        AspNetUsers user,
        string email,
        int userId,
        string newUsername = null)
    {
        var token = HttpUtility.UrlEncode(
            await this.Get<IAspNetUsersHelper>().GenerateEmailConfirmationResetTokenAsync(user),
            Encoding.UTF8);

        // save verification record...
        await this.GetRepository<CheckEmail>().SaveAsync(userId, token, user.Email);

        // the (new) address, in the language of the page (as before); an error is thrown to the caller (as before)
        await this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.Verify,
                    Recipients = RecipientSpec.Email(email, newUsername ?? user.UserName),
                    ThrowOnFailure = true,
                    TemplateParams =
                        {
                            ["{link}"] =
                                this.Get<ILinkBuilder>().GetAbsoluteLink(
                                    ForumPages.Account_Approve,
                                    new {code = token}),
                            ["{key}"] = token,
                            ["{username}"] = user.UserName
                        }
                });
    }

    /// <summary>
    /// Sends the user a suspension notification.
    /// </summary>
    /// <param name="suspendedUntil">The suspended until.</param>
    /// <param name="suspendReason">The suspend reason.</param>
    /// <param name="user">The user (the mail is in the language of the user).</param>
    public Task SendUserSuspensionNotificationAsync(
        DateTime suspendedUntil,
        string suspendReason,
        User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.Suspended,
                    Recipients = RecipientSpec.User(user.ID),
                    TemplateParams =
                        {
                            ["{suspendReason}"] = suspendReason,
                            ["{suspendedUntil}"] = suspendedUntil.ToString(CultureInfo.InvariantCulture),
                            ["{forumname}"] = this.BoardSettings.Name
                        }
                });
    }

    /// <summary>
    /// Sends the user a suspension notification.
    /// </summary>
    /// <param name="user">The user (the mail is in the language of the user).</param>
    public Task SendUserSuspensionEndedNotificationAsync(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.SuspensionEnded,
                    Recipients = RecipientSpec.User(user.ID),
                    TemplateParams = { ["{forumname}"] = this.BoardSettings.Name }
                });
    }

    /// <summary>
    /// The send password reset.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="token">
    ///     The token.
    /// </param>
    public Task SendPasswordResetAsync(AspNetUsers user, string token)
    {
        ArgumentNullException.ThrowIfNull(user);

        // the address of the user, in the language of the page (as before); an error is thrown to the caller (as before)
        return this.NotifyAsync(
            new NotificationRequest
                {
                    TypeKey = NotificationTypeKeys.PasswordReset,
                    Recipients = RecipientSpec.Email(user.Email, user.UserName),
                    ThrowOnFailure = true,
                    TemplateParams =
                        {
                            ["{link}"] = this.Get<ILinkBuilder>().GetAbsoluteLink(
                                ForumPages.Account_ResetPassword,
                                new {code = token}),
                            ["{forumname}"] = this.BoardSettings.Name,
                            ["{forumlink}"] = $"{this.Get<ILinkBuilder>().ForumUrl}"
                        }
                });
    }

    /// <summary>
    /// Sends a notification through the notification service (an error of a channel is logged, it does not fail the action
    /// the notification is sent for, unless the request says so).
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The task.</returns>
    private Task NotifyAsync(NotificationRequest request)
    {
        return this.Get<INotificationService>().SendAsync(request);
    }

    /// <summary>
    /// Gets the name of a forum (the title of the notification in the notification list).
    /// </summary>
    /// <param name="forumId">The forum.</param>
    /// <returns>The name, empty when the forum does not exist.</returns>
    private async Task<string> GetForumNameAsync(int forumId)
    {
        return (await this.GetRepository<Forum>().GetByIdAsync(forumId))?.Name ?? string.Empty;
    }
}
