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

namespace SpinYaff.Types.Interfaces.Services;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Objects.Commands.Posting;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The events of topics: a topic can carry an event (start, optional end, all day, location), members say "I'm
/// going", the Calendar page lists the events of the forums the member can read.
/// </summary>
public interface ITopicEventService
{
    /// <summary>
    /// Gets the event of a topic (the page of the topic checked the access).
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>The event, or <c>null</c>.</returns>
    TopicEvent GetEvent(int topicId);

    /// <summary>
    /// Gets the members who go to an event, the first first.
    /// </summary>
    /// <param name="eventId">The event.</param>
    /// <returns>The members.</returns>
    List<User> GetAttendees(int eventId);

    /// <summary>
    /// Saves the event of a topic (the topic starter or a moderator of the forum, not a guest); an input without
    /// "Add an event" removes it with its attendees. The times of the member are converted to UTC, the location is
    /// cut to 255 characters.
    /// </summary>
    /// <param name="actor">The topic starter or moderator.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="command">The fields of the event.</param>
    /// <param name="timeZone">The time zone of the member.</param>
    /// <returns>The result: the error of the fields (CALENDAR) warns.</returns>
    Task<ServiceResult> SaveAsync(IForumActor actor, int topicId, TopicEventCommand command, TimeZoneInfo timeZone);

    /// <summary>
    /// Says "I'm going" to the event of a topic, or takes it back: a member with the read access, the topic and
    /// forum not locked, the event did not end.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns><c>true</c> when the member goes now, <c>false</c> when not anymore, <c>null</c> when not
    /// allowed.</returns>
    Task<bool?> ToggleAttendanceAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Gets the event of a topic the actor can read (the calendar file).
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The event with its topic, or <c>null</c>.</returns>
    Task<(TopicEvent Event, Topic Topic)?> GetReadableEventAsync(IForumActor actor, int topicId);

    /// <summary>
    /// Gets the events between two times of the topics the actor can read (not deleted, not moved), the first first.
    /// </summary>
    /// <param name="actor">The reader.</param>
    /// <param name="from">The start (UTC).</param>
    /// <param name="to">The end (UTC).</param>
    /// <returns>The events with their topics and forums.</returns>
    Task<List<(TopicEvent Event, Topic Topic, Forum Forum)>> ListInRangeAsync(IForumActor actor, DateTime from, DateTime to);
}
