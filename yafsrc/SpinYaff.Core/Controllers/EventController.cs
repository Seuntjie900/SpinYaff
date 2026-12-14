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

namespace SpinYaff.Core.Controllers;

using System;
using System.Text;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Constants;

/// <summary>
/// The event card of a topic: "I'm going" and the calendar file (upstream YAF.NET 84ebda62ac).
/// </summary>
[EnableRateLimiting("fixed")]
[Route("[controller]")]
public class EventController : ForumBaseController
{
    /// <summary>
    /// Says "I'm going" to the event of the topic, or takes it back.
    /// </summary>
    /// <returns>The topic.</returns>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    [Route("Attend")]
    public async Task<IActionResult> Attend()
    {
        var topic = this.PageBoardContext.PageTopic;

        if (topic is null)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }

        var goes = await this.Get<ITopicEventService>().ToggleAttendanceAsync(this.Get<ICurrentForumUser>(), topic.ID);

        if (goes.HasValue)
        {
            this.PageBoardContext.SessionNotify(
                this.GetText("CALENDAR", goes.Value ? "ATTENDING_ADDED" : "ATTENDING_REMOVED"),
                MessageTypes.success);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new { t = topic.ID, name = topic.TopicName });
    }

    /// <summary>
    /// The calendar file (iCalendar) of the event of the topic.
    /// </summary>
    /// <returns>The file, or not found.</returns>
    [HttpGet]
    [AllowAnonymous]
    [Route("Ics")]
    public async Task<IActionResult> Ics()
    {
        var topic = this.PageBoardContext.PageTopic;

        if (topic is null || this.PageBoardContext.IsGuest && this.PageBoardContext.BoardSettings.RequireLogin)
        {
            return this.NotFound();
        }

        if (await this.Get<ITopicEventService>().GetReadableEventAsync(this.Get<ICurrentForumUser>(), topic.ID) is not
            { } readable)
        {
            return this.NotFound();
        }

        var name = this.Get<IBadWordReplace>().Replace(readable.Topic.TopicName);

        var url = this.Get<ILinkBuilder>().GetAbsoluteLink(ForumPages.Posts, new { t = topic.ID, name });

        var file = TopicEventHelper.ToICalendar(readable.Event, name, url, this.Request.Host.Host, DateTime.UtcNow);

        return this.File(Encoding.UTF8.GetBytes(file), "text/calendar; charset=utf-8", $"event-{topic.ID}.ics");
    }
}
