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

using HtmlProperties;

namespace SpinYaff.Core.Controllers;

using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.BasePages;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Notifications;

/// <summary>
/// The Notifications controller.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class NotifyController : ForumBaseController
{
    /// <summary>
    /// Gets the paged attachments.
    /// </summary>
    /// <param name="pagedResults">
    /// The paged Results.
    /// </param>
    /// <returns>
    /// Returns the Attachment List as Grid Data Set
    /// </returns>
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GridDataSet))]
    [HttpPost("GetNotifications")]
    public async Task<ActionResult<GridDataSet>> GetNotifications([FromBody] PagedResults pagedResults)
    {
        // the values come from the client
        var pageSize = System.Math.Clamp(pagedResults.PageSize, 1, 100);
        var pageNumber = System.Math.Max(pagedResults.PageNumber, 0);

        // the notifications of another user and of the unlocked achievements, with their topic
        var (notifications, totalRecords) = await this.Get<IUserNotificationService>().GetNotificationPageAsync(
                                                this.Get<ICurrentForumUser>(),
                                                pageNumber,
                                                pageSize);

        var achievements = notifications.Exists(n => n.Item1.ActivityFlags.UnlockedAchievement)
                               ? this.Get<IAchievementService>().GetBoardAchievements(this.PageBoardContext.PageBoardID)
                                   .ToDictionary(a => a.ID)
                               : [];

        // the notifications of the types without activity flags (e.g. of extensions), shown by their type
        var rendered = new Dictionary<int, RenderedNotification>();

        foreach (var activity in notifications.Select(n => n.Item1).Where(a => a.Flags == 0 && a.TypeKey is not null))
        {
            rendered[activity.ID] = await this.Get<INotificationRenderService>().RenderAsync(activity, NotificationView.Dropdown);
        }

        var attachmentItems = new List<AttachmentItem>();

        // the topic name is shown: only topics the user can (still) read
        var readableForums = (await this.Get<IForumAccessService>().GetForumIdsWithRightAsync(
                                  this.Get<ICurrentForumUser>(),
                                  ForumRight.Read)).ToHashSet();

        notifications.ForEach(
            notification =>
                {
                    var activity = notification.Item1;
                    var topic = notification.Item2;

                    var messageHolder = new HtmlContentBuilder();

                    var iconLabel = new TagBuilder(HtmlTag.Span);

                    iconLabel.AddCssClass("fa-stack");

                    var message = string.Empty;
                    var icon = string.Empty;

                    // the browser updates the relative time
                    var created = activity.Created.ToTimeAgoHtml(
                        this.Get<IDateTimeService>().FormatDateTime(activity.Created),
                        this.PageBoardContext.BoardSettings.ShowRelativeTime);

                    if (activity.ActivityFlags.UnlockedAchievement)
                    {
                        // the achievement could have been deleted in the meantime
                        if (activity.AchievementID.HasValue
                            && achievements.TryGetValue(activity.AchievementID.Value, out var achievement))
                        {
                            attachmentItems.Add(
                                new AttachmentItem
                                {
                                    FileName = this.RenderAchievementNotification(achievement, created)
                                });
                        }

                        return;
                    }

                    if (rendered.TryGetValue(activity.ID, out var custom))
                    {
                        // null when the type is not registered (anymore)
                        if (custom is not null)
                        {
                            attachmentItems.Add(new AttachmentItem { FileName = this.RenderCustomNotification(custom, created) });
                        }

                        return;
                    }

                    if (topic is null || !activity.MessageID.HasValue || topic.TopicFlags.IsDeleted
                        || !readableForums.Contains(topic.ForumID))
                    {
                        // the topic was deleted or moved to a forum the user can't read in the meantime
                        return;
                    }

                    // the whole item is the link, the topic name is only highlighted
                    var topicLink = new TagBuilder(HtmlTag.Span);

                    topicLink.AddCssClass("fw-semibold");
                    topicLink.InnerHtml.AppendHtml("<i class=\"fas fa-comments me-1\"></i>");
                    topicLink.InnerHtml.AppendHtml(this.HtmlEncode(topic.TopicName));

                    // the messages are html, user names are user input
                    var name = this.HtmlEncode(this.Get<IUserDisplayName>().GetNameById(activity.FromUserID.Value));

                    if (activity.ActivityFlags.ReceivedThanks)
                    {
                        icon = "heart";
                        message = this.GetTextFormatted(
                            "RECEIVED_THANKS_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    if (activity.ActivityFlags.WasMentioned)
                    {
                        icon = "at";
                        message = this.GetTextFormatted(
                            "WAS_MENTIONED_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    if (activity.ActivityFlags.WasQuoted)
                    {
                       icon = "quote-left";
                        message = this.GetTextFormatted(
                            "WAS_QUOTED_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    if (activity.ActivityFlags.WatchForumReply)
                    {
                        icon = "layer-group";
                        message = this.GetTextFormatted(
                            "WATCH_FORUM_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    if (activity.ActivityFlags.WatchTopicReply)
                    {
                        icon = "comment";
                        message = this.GetTextFormatted(
                            "WATCH_TOPIC_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    var notify = activity.Notification ? "text-success" : "text-secondary";

                    iconLabel.InnerHtml.AppendHtml($"""
                                                    <i class="fas fa-circle fa-stack-2x {notify}"></i>
                                                                                            <i class="fas fa-{icon} fa-stack-1x fa-inverse"></i>
                                                    """);

                    var link = this.Get<ILinkBuilder>().GetLink(
                        ForumPages.Post,
                        new { m = activity.MessageID.Value, name = topic.TopicName });

                    messageHolder.AppendHtml($"""
                                              <a href="{link}" class="dropdown-item text-wrap">
                                                  <div class="d-flex">
                                                      <div class="flex-shrink-0 me-2">{iconLabel.RenderToString()}</div>
                                                      <div class="flex-grow-1">
                                                          <p class="mb-1 small">{message}</p>
                                                          <p class="mb-0 small text-body-secondary"><i class="fas fa-clock me-1"></i>{created}</p>
                                                      </div>
                                                  </div>
                                              </a>
                                              """);

                    var attachment = new AttachmentItem
                    {
                                             FileName = messageHolder.RenderToString()
                                         };

                    attachmentItems.Add(attachment);
                });

        return this.Ok(
                new GridDataSet
                    {
                        PageNumber = pageNumber,
                        TotalRecords = totalRecords,
                        PageSize = pageSize,
                        AttachmentList = attachmentItems
                    });
    }

    /// <summary>
    /// Renders a notification of a type without activity flags (e.g. of an extension).
    /// </summary>
    /// <param name="notification">The notification as its type shows it.</param>
    /// <param name="created">The time of the notification.</param>
    /// <returns>The dropdown item.</returns>
    private string RenderCustomNotification(RenderedNotification notification, string created)
    {
        // without a link of its own: the notification page
        var link = notification.Url ?? this.Get<ILinkBuilder>().GetLink(ForumPages.Notification);

        return $"""
                <a href="{this.HtmlEncode(link)}" class="dropdown-item text-wrap">
                    <div class="d-flex">
                        <div class="flex-shrink-0 me-2"><span class="fa-stack"><i class="fas fa-circle fa-stack-2x text-success"></i><i class="fas fa-{this.HtmlEncode(notification.Icon)} fa-stack-1x fa-inverse"></i></span></div>
                        <div class="flex-grow-1">
                            <p class="mb-1 small">{notification.Html}</p>
                            <p class="mb-0 small text-body-secondary"><i class="fas fa-clock me-1"></i>{created}</p>
                        </div>
                    </div>
                </a>
                """;
    }

    /// <summary>
    /// Renders the notification of an unlocked achievement (the link to the achievements of the user).
    /// </summary>
    /// <param name="achievement">The achievement.</param>
    /// <param name="created">The time the achievement was unlocked.</param>
    /// <returns>The dropdown item.</returns>
    private string RenderAchievementNotification(Achievement achievement, string created)
    {
        var name = new TagBuilder(HtmlTag.Span);

        name.AddCssClass("fw-semibold");
        name.InnerHtml.AppendHtml($"<i class=\"fas fa-{achievement.Icon} me-1\"></i>");
        name.InnerHtml.AppendHtml(this.HtmlEncode(this.Get<IAchievementService>().GetName(achievement)));

        var message = string.Format(
            this.Get<ILocalization>().GetText("NOTIFICATION", "UNLOCKED_ACHIEVEMENT_MSG"),
            name.RenderToString());

        var link = this.Get<ILinkBuilder>().GetLink(ForumPages.MyAchievements);

        return $"""
                <a href="{link}" class="dropdown-item text-wrap">
                    <div class="d-flex">
                        <div class="flex-shrink-0 me-2"><span class="fa-stack"><i class="fas fa-circle fa-stack-2x text-warning"></i><i class="fas fa-trophy fa-stack-1x fa-inverse"></i></span></div>
                        <div class="flex-grow-1">
                            <p class="mb-1 small">{message}</p>
                            <p class="mb-0 small text-body-secondary"><i class="fas fa-clock me-1"></i>{created}</p>
                        </div>
                    </div>
                </a>
                """;
    }
}