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

namespace SpinYaff.Core.Services.Posting;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Services.Actors;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// Scheduled topics and timed sticky topics (upstream YAF.NET 5f1fe5b0c6). A scheduled topic is published through
/// <see cref="IPostingService.CreateTopicAsync"/> in the name of its author: the same checks, approval, notifications
/// and points as a new topic.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ScheduledTopicService : IScheduledTopicService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ScheduledTopicService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ScheduledTopicService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<bool> CanScheduleAsync(IForumActor actor, int forumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return false;
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, forumId);

        return actor.IsAdmin || rights.Moderate || rights.Priority;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ScheduledTopic>> ScheduleAsync(
        IForumActor actor,
        NewTopicCommand command,
        DateTime publishAt,
        DateTime? priorityEnd)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        if (!await this.CanScheduleAsync(actor, command.ForumId))
        {
            return ServiceResult<ScheduledTopic>.From(ServiceResult.AccessDenied());
        }

        var validation = this.Get<IPostingService>().ValidateNewTopic(actor, command);

        if (!validation.Result.Succeeded)
        {
            return ServiceResult<ScheduledTopic>.From(validation.Result);
        }

        if (publishAt <= DateTime.UtcNow.AddMinutes(1))
        {
            return ServiceResult<ScheduledTopic>.From(ServiceResult.Fail("POSTTOPIC", "PUBLISH_AT_PAST"));
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, command.ForumId);
        var isModerator = actor.IsAdmin || rights.Moderate;

        var priority = rights.Priority ? (short)Math.Clamp(command.Priority, 0, 2) : (short)0;
        var subject = HtmlTagHelper.StripHtml(command.Subject).Trim();
        var description = HtmlTagHelper.StripHtml(command.Description ?? string.Empty);
        var styles = HtmlTagHelper.StripHtml(command.Styles ?? string.Empty);

        // the styles of the title only for admins and moderators, when the board uses them
        string stylesSave = null;

        if (this.Get<BoardSettings>().UseStyledTopicTitles && isModerator)
        {
            stylesSave = styles.Length > 255 ? styles[..255] : styles;
        }

        var scheduled = new ScheduledTopic
                            {
                                UserID = actor.UserId,
                                ForumID = command.ForumId,
                                Subject = subject.Length > 100 ? subject[..100] : subject,
                                Description = description.Length > 255 ? description[..255] : description,
                                Styles = stylesSave,

                                // the text of the editor: the post is saved (with its code blocks encoded) when it
                                // is published
                                MessageText = command.Body,
                                Priority = priority,
                                PriorityEnd = priority > 0 ? priorityEnd : null,
                                Tags = command.Tags.IsSet() && command.Tags.Length <= 255 ? command.Tags : null,
                                Persistent = isModerator && command.Persistent,
                                Watch = command.Watch,
                                IP = actor.IpAddress,
                                PublishAt = publishAt,
                                Created = DateTime.UtcNow,

                                // the version of the product the topic applies to (upstream YAF.NET bd7208e134)
                                Version = ProductVersions.Find(
                                    command.Version,
                                    (await this.GetRepository<Forum>().GetByIdAsync(command.ForumId))?.Versions)
                            };

        scheduled.ID = await this.GetRepository<ScheduledTopic>().InsertAsync(scheduled);

        await this.Get<IDraftService>().DeleteTopicDraftAsync(actor, command.ForumId);

        return ServiceResult.Ok(scheduled);
    }

    /// <inheritdoc />
    public async Task<List<(ScheduledTopic Scheduled, Forum Forum)>> GetOwnScheduledAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return [];
        }

        var userId = actor.UserId;

        var list = await this.GetRepository<ScheduledTopic>().GetAsync(s => s.UserID == userId);

        var forumIds = list.Select(s => s.ForumID).Distinct().ToList();

        var forums = forumIds.Count == 0
                         ? []
                         : (await this.GetRepository<Forum>().GetAsync(f => forumIds.Contains(f.ID))).ToDictionary(f => f.ID);

        return
        [
            .. list.Where(s => forums.ContainsKey(s.ForumID)).OrderBy(s => s.PublishAt).ThenBy(s => s.ID)
                .Select(s => (s, forums[s.ForumID]))
        ];
    }

    /// <inheritdoc />
    public async Task<ServiceResult<Topic>> PublishNowAsync(IForumActor actor, int id)
    {
        var scheduled = await this.GetOwnAsync(actor, id);

        if (scheduled is null)
        {
            return ServiceResult<Topic>.From(ServiceResult.NotFound());
        }

        var topic = await this.PublishAsync(scheduled);

        return topic is null
                   ? ServiceResult<Topic>.From(ServiceResult.Fail("DRAFTS", "PUBLISH_FAILED"))
                   : ServiceResult.Ok(topic);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> EditAsDraftAsync(IForumActor actor, int id)
    {
        var scheduled = await this.GetOwnAsync(actor, id);

        if (scheduled is null)
        {
            return ServiceResult<int>.From(ServiceResult.NotFound());
        }

        await this.Get<IDraftService>().SaveAsync(
            actor,
            scheduled.ForumID,
            null,
            new DraftData { Subject = scheduled.Subject, Description = scheduled.Description, Message = scheduled.MessageText });

        await this.GetRepository<ScheduledTopic>().DeleteAsync(s => s.ID == scheduled.ID);

        return ServiceResult.Ok(scheduled.ForumID);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteOwnAsync(IForumActor actor, int id)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var userId = actor.UserId;

        return !actor.IsGuest
               && await this.GetRepository<ScheduledTopic>().DeleteAsync(s => s.ID == id && s.UserID == userId) > 0;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SetPriorityEndAsync(IForumActor actor, int topicId, DateTime? priorityEnd)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null)
        {
            return ServiceResult.NotFound();
        }

        var rights = await this.Get<IForumAccessService>().GetRightsAsync(actor, topic.ForumID);

        // the priority access, and the own topic or the actor moderates the forum (like the subject of the topic)
        if (actor.IsGuest || !rights.Priority || topic.UserID != actor.UserId && !rights.Moderate && !actor.IsAdmin)
        {
            return ServiceResult.AccessDenied();
        }

        DateTime? end = topic.Priority > 0 ? priorityEnd : null;

        await this.GetRepository<Topic>().UpdateOnlyAsync(() => new Topic { PriorityEnd = end }, t => t.ID == topicId);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<int> PublishDueAsync(DateTime now)
    {
        var due = await this.GetRepository<ScheduledTopic>().GetAsync(s => s.PublishAt <= now);

        var count = 0;

        foreach (var scheduled in due.OrderBy(s => s.PublishAt).ThenBy(s => s.ID))
        {
            // the topic of a suspended user waits until the suspension is over
            var user = await this.GetRepository<User>().GetByIdAsync(scheduled.UserID);

            if (user?.Suspended > now)
            {
                continue;
            }

            count += await this.PublishAsync(scheduled) is null ? 0 : 1;
        }

        return count;
    }

    /// <inheritdoc />
    public Task<int> EndPrioritiesAsync(DateTime now)
    {
        return this.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic { Priority = 0, PriorityEnd = null },
            t => t.PriorityEnd != null && t.PriorityEnd <= now);
    }

    /// <summary>
    /// Gets an own scheduled topic.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="id">The scheduled topic.</param>
    /// <returns>The scheduled topic, or <c>null</c>.</returns>
    private async Task<ScheduledTopic> GetOwnAsync(IForumActor actor, int id)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return null;
        }

        var userId = actor.UserId;

        return (await this.GetRepository<ScheduledTopic>().GetAsync(s => s.ID == id && s.UserID == userId)).FirstOrDefault();
    }

    /// <summary>
    /// Publishes a scheduled topic in the name of its author (the row is removed first: only one task publishes
    /// it). A topic the author can't post anymore is dropped and logged.
    /// </summary>
    /// <param name="scheduled">The scheduled topic.</param>
    /// <returns>The new topic, or <c>null</c>.</returns>
    private async Task<Topic> PublishAsync(ScheduledTopic scheduled)
    {
        if (await this.GetRepository<ScheduledTopic>().DeleteAsync(s => s.ID == scheduled.ID) == 0)
        {
            return null;
        }

        var logger = this.Get<ILogger<ScheduledTopicService>>();

        var user = await this.GetRepository<User>().GetByIdAsync(scheduled.UserID);
        var author = user is null || user.UserFlags.IsDeleted ? null : this.Get<IForumActorFactory>().ForUser(user.ID, user.BoardID);

        if (author is null || author.IsGuest)
        {
            logger.Warn(
                "{0}",
                $"The scheduled topic \"{scheduled.Subject}\" of the user {scheduled.UserID} was not published: the user does not exist anymore.");

            return null;
        }

        var result = await this.Get<IPostingService>().CreateTopicAsync(
                         WithAddress(author, scheduled.IP ?? user.IP),
                         new NewTopicCommand(
                             scheduled.ForumID,
                             scheduled.Subject,
                             scheduled.Description,
                             scheduled.Styles,
                             scheduled.MessageText,
                             scheduled.Priority,
                             scheduled.Persistent,
                             scheduled.Watch,
                             null,
                             scheduled.Tags,
                             scheduled.Version),
                         new PostingOptions { SkipFloodCheck = true });

        if (!result.Succeeded)
        {
            logger.Warn(
                "{0}",
                $"The scheduled topic \"{scheduled.Subject}\" of the user {scheduled.UserID} was not published: {result.Failure} {result.Error?.Tag}.");

            return null;
        }

        var topic = result.Value.Topic;

        if (topic.Priority > 0 && scheduled.PriorityEnd.HasValue)
        {
            var priorityEnd = scheduled.PriorityEnd;

            await this.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { PriorityEnd = priorityEnd },
                t => t.ID == topic.ID);
        }

        logger.Info($"The scheduled topic \"{scheduled.Subject}\" of the user {user.ID} was published (topic {topic.ID}).");

        return topic;
    }

    /// <summary>
    /// The author with the address the topic was scheduled from (a post needs one).
    /// </summary>
    /// <param name="author">The author.</param>
    /// <param name="ipAddress">The address.</param>
    /// <returns>The author.</returns>
    private static IForumActor WithAddress(IForumActor author, string ipAddress)
    {
        return new ForumActor
                   {
                       BoardId = author.BoardId,
                       UserId = author.UserId,
                       User = author.User,
                       IsGuest = author.IsGuest,
                       IsAdmin = author.IsAdmin,
                       IsHostAdmin = author.IsHostAdmin,
                       IsModeratorInAnyForum = author.IsModeratorInAnyForum,
                       IpAddress = ipAddress.IsSet() ? ipAddress : "127.0.0.1",
                       DisplayName = author.DisplayName
                   };
    }
}
