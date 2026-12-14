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

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// Scheduled topics and timed sticky topics: a new topic is published later in the name of its author, a sticky topic
/// or announcement becomes a normal topic at a time.
/// </summary>
public interface IScheduledTopicService
{
    /// <summary>
    /// Checks if the actor publishes topics later in a forum: admins, moderators and members with the priority
    /// access (not guests).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="forumId">The forum.</param>
    /// <returns><c>true</c> if the actor schedules topics.</returns>
    Task<bool> CanScheduleAsync(IForumActor actor, int forumId);

    /// <summary>
    /// Schedules a new topic (checked like a new topic); the draft of the new topic is deleted.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="command">The new topic.</param>
    /// <param name="publishAt">When it is published (UTC, at least a minute from now).</param>
    /// <param name="priorityEnd">When a sticky topic or announcement becomes a normal topic (UTC), or <c>null</c>.</param>
    /// <returns>The scheduled topic.</returns>
    Task<ServiceResult<ScheduledTopic>> ScheduleAsync(IForumActor actor, NewTopicCommand command, DateTime publishAt, DateTime? priorityEnd);

    /// <summary>
    /// Gets the own scheduled topics with their forums, the next first.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <returns>The scheduled topics.</returns>
    Task<List<(ScheduledTopic Scheduled, Forum Forum)>> GetOwnScheduledAsync(IForumActor actor);

    /// <summary>
    /// Publishes an own scheduled topic now.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="id">The scheduled topic.</param>
    /// <returns>The new topic; fails when the member can't post in the forum anymore.</returns>
    Task<ServiceResult<Topic>> PublishNowAsync(IForumActor actor, int id);

    /// <summary>
    /// Makes an own scheduled topic the draft of a new topic again (to edit it).
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="id">The scheduled topic.</param>
    /// <returns>The forum of the draft.</returns>
    Task<ServiceResult<int>> EditAsDraftAsync(IForumActor actor, int id);

    /// <summary>
    /// Deletes an own scheduled topic.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="id">The scheduled topic.</param>
    /// <returns><c>true</c> if it was deleted.</returns>
    Task<bool> DeleteOwnAsync(IForumActor actor, int id);

    /// <summary>
    /// Sets when a sticky topic or announcement becomes a normal topic: with the priority access of the forum, for
    /// the own topic or as a moderator.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="priorityEnd">The time (UTC), <c>null</c> to keep the priority (also for a normal topic).</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> SetPriorityEndAsync(IForumActor actor, int topicId, DateTime? priorityEnd);

    /// <summary>
    /// Publishes the due scheduled topics (the background task).
    /// </summary>
    /// <param name="now">The time now (UTC).</param>
    /// <returns>The number of published topics.</returns>
    Task<int> PublishDueAsync(DateTime now);

    /// <summary>
    /// Makes the sticky topics and announcements whose time ended normal topics (the background task).
    /// </summary>
    /// <param name="now">The time now (UTC).</param>
    /// <returns>The number of topics.</returns>
    Task<int> EndPrioritiesAsync(DateTime now);
}
