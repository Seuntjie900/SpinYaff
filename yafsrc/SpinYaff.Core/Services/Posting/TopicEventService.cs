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

using SpinYaff.Core.Helpers;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Constants;
using SpinYaff.Types.InputModels;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// The events of topics (upstream YAF.NET 84ebda62ac).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class TopicEventService : ITopicEventService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TopicEventService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public TopicEventService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public TopicEvent GetEvent(int topicId)
    {
        return this.GetRepository<TopicEvent>().Get(e => e.TopicID == topicId).FirstOrDefault();
    }

    /// <inheritdoc />
    public List<User> GetAttendees(int eventId)
    {
        var attendees = this.GetRepository<EventAttendee>().Get(a => a.TopicEventID == eventId)
            .OrderBy(a => a.Created).ThenBy(a => a.ID).ToList();

        var userIds = attendees.Select(a => a.UserID).ToList();

        if (userIds.Count == 0)
        {
            return [];
        }

        var users = this.GetRepository<User>().Get(u => userIds.Contains(u.ID)).ToDictionary(u => u.ID);

        return [.. attendees.Where(a => users.ContainsKey(a.UserID)).Select(a => users[a.UserID])];
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SaveAsync(IForumActor actor, int topicId, TopicEventCommand command, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var input = command is null
                        ? null
                        : new TopicEventInputModel
                              {
                                  AddEvent = command.AddEvent,
                                  Start = command.Start,
                                  End = command.End,
                                  AllDay = command.AllDay,
                                  Location = command.Location
                              };

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null || actor.IsGuest)
        {
            return ServiceResult.AccessDenied();
        }

        // the topic starter or a moderator of the forum (like the subject of the topic)
        if (topic.UserID != actor.UserId && !actor.IsAdmin
                                         && !await this.Get<IForumAccessService>().CanModerateAsync(actor, topic.ForumID))
        {
            return ServiceResult.AccessDenied();
        }

        if (TopicEventHelper.Validate(input) is { } error)
        {
            return ServiceResult.Fail("CALENDAR", error);
        }

        if (input is not { AddEvent: true, Start: not null })
        {
            await this.DeleteEventAsync(topicId);

            return ServiceResult.Ok();
        }

        DateTime start;
        DateTime? end;

        if (input.AllDay)
        {
            start = DateTime.SpecifyKind(input.Start.Value.Date, DateTimeKind.Utc);
            end = input.End.HasValue && input.End.Value.Date > start
                      ? DateTime.SpecifyKind(input.End.Value.Date, DateTimeKind.Utc)
                      : null;
        }
        else
        {
            start = DateTimeHelper.UserTimeToUtc(TrimSeconds(input.Start.Value), timeZone);
            end = input.End.HasValue ? DateTimeHelper.UserTimeToUtc(TrimSeconds(input.End.Value), timeZone) : null;

            if (end <= start)
            {
                end = null;
            }
        }

        var location = HtmlTagHelper.StripHtml(input.Location ?? string.Empty).Trim();

        if (location.Length > 255)
        {
            location = location[..255];
        }

        var events = this.GetRepository<TopicEvent>();
        var topicEvent = this.GetEvent(topicId) ?? new TopicEvent { TopicID = topicId };

        topicEvent.StartDate = start;
        topicEvent.EndDate = end;
        topicEvent.AllDay = input.AllDay;
        topicEvent.Location = location.Length == 0 ? null : location;

        if (topicEvent.ID == 0)
        {
            await events.InsertAsync(topicEvent);
        }
        else
        {
            await events.UpdateAsync(topicEvent);
        }

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<bool?> ToggleAttendanceAsync(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return null;
        }

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);
        var forum = topic is null ? null : await this.GetRepository<Forum>().GetByIdAsync(topic.ForumID);
        var topicEvent = topic is null ? null : this.GetEvent(topicId);

        if (topicEvent is null || topic.TopicFlags.IsDeleted || topic.TopicFlags.IsLocked || forum.ForumFlags.IsLocked
            || TopicEventHelper.GetEnd(topicEvent) <= DateTime.UtcNow
            || !await this.Get<IForumAccessService>().HasRightAsync(actor, topic.ForumID, ForumRight.Read))
        {
            return null;
        }

        var eventId = topicEvent.ID;
        var userId = actor.UserId;
        var attendees = this.GetRepository<EventAttendee>();

        if (await attendees.DeleteAsync(a => a.TopicEventID == eventId && a.UserID == userId) > 0)
        {
            return false;
        }

        await attendees.InsertAsync(new EventAttendee { TopicEventID = eventId, UserID = userId, Created = DateTime.UtcNow });

        return true;
    }

    /// <inheritdoc />
    public async Task<(TopicEvent Event, Topic Topic)?> GetReadableEventAsync(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null || topic.TopicFlags.IsDeleted
                          || !await this.Get<IForumAccessService>().HasRightAsync(actor, topic.ForumID, ForumRight.Read))
        {
            return null;
        }

        var topicEvent = this.GetEvent(topicId);

        return topicEvent is null ? null : (topicEvent, topic);
    }

    /// <inheritdoc />
    public async Task<List<(TopicEvent Event, Topic Topic, Forum Forum)>> ListInRangeAsync(IForumActor actor, DateTime from, DateTime to)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var events = await this.GetRepository<TopicEvent>().GetAsync(
                         e => e.StartDate < to && (e.EndDate == null ? e.StartDate : e.EndDate) >= from);

        if (events.Count == 0)
        {
            return [];
        }

        var readable = (await this.Get<IForumAccessService>().GetForumIdsWithRightAsync(actor, ForumRight.Read)).ToHashSet();

        var topicIds = events.Select(e => e.TopicID).ToList();

        var topics = (await this.GetRepository<Topic>().GetAsync(
                          t => topicIds.Contains(t.ID) && (t.Flags & 8) != 8 && t.TopicMovedID == null && t.LastPosted != null))
            .Where(t => readable.Contains(t.ForumID)).ToDictionary(t => t.ID);

        var forumIds = topics.Values.Select(t => t.ForumID).Distinct().ToList();

        var forums = forumIds.Count == 0
                         ? []
                         : (await this.GetRepository<Forum>().GetAsync(f => forumIds.Contains(f.ID))).ToDictionary(f => f.ID);

        return
        [
            .. events.Where(e => topics.ContainsKey(e.TopicID)).OrderBy(e => e.StartDate).ThenBy(e => e.ID)
                .Select(e => (e, topics[e.TopicID], forums[topics[e.TopicID].ForumID]))
        ];
    }

    /// <summary>
    /// Deletes the event of a topic with its attendees.
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>A task.</returns>
    private async Task DeleteEventAsync(int topicId)
    {
        var topicEvent = this.GetEvent(topicId);

        if (topicEvent is null)
        {
            return;
        }

        var eventId = topicEvent.ID;

        await this.GetRepository<EventAttendee>().DeleteAsync(a => a.TopicEventID == eventId);
        await this.GetRepository<TopicEvent>().DeleteAsync(e => e.ID == eventId);
    }

    /// <summary>
    /// The time without seconds (the fields have minutes).
    /// </summary>
    /// <param name="dateTime">The time.</param>
    /// <returns>The time without seconds.</returns>
    private static DateTime TrimSeconds(DateTime dateTime)
    {
        return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, dateTime.Minute, 0, dateTime.Kind);
    }
}
