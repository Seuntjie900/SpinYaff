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

namespace SpinYaff.Tests.Services.Posting;

using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Autofac;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Flags;
using SpinYaff.Types.InputModels;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The events of topics (upstream YAF.NET TopicEventTests: the helper tests as they are, the database tests on the
/// service).
/// </summary>
[TestFixture]
public class TopicEventServiceTests : ServiceTestBase
{
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    private ITopicEventService Service => this.Resolve<ITopicEventService>();

    [Test]
    [Description("The input is checked: a start is needed, the end must not be before the start (all day: the days)")]
    public void Validate_Test()
    {
        TopicEventHelper.Validate(new TopicEventInputModel()).Should().BeNull("without the switch nothing is checked");
        TopicEventHelper.Validate(new TopicEventInputModel { AddEvent = true }).Should().Be("NEED_START");

        var start = new DateTime(2026, 12, 18, 19, 0, 0, DateTimeKind.Unspecified);

        TopicEventHelper.Validate(new TopicEventInputModel { AddEvent = true, Start = start, End = start.AddHours(-1) })
            .Should().Be("END_BEFORE_START");
        TopicEventHelper.Validate(new TopicEventInputModel { AddEvent = true, Start = start, End = start.AddHours(-1), AllDay = true })
            .Should().BeNull("all day: the same day");
        TopicEventHelper.Validate(new TopicEventInputModel { AddEvent = true, Start = start, End = start.AddHours(3) })
            .Should().BeNull();
    }

    [Test]
    [Description("The days of an event in the time zone of the user and its end")]
    public void User_Days_And_End_Test()
    {
        var late = new TopicEvent { StartDate = new DateTime(2026, 12, 18, 23, 30, 0, DateTimeKind.Utc), EndDate = new DateTime(2026, 12, 19, 23, 0, 0, DateTimeKind.Utc) };

        TopicEventHelper.GetUserDays(late, Berlin).Should().Be((new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Unspecified)),
            "23:30 UTC is the next day in Berlin, the end at midnight belongs to the day before");
        TopicEventHelper.GetUserDays(late, TimeZoneInfo.Utc).Should().Be((new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Unspecified)));

        var allDay = new TopicEvent { AllDay = true, StartDate = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc), EndDate = new DateTime(2026, 12, 26, 0, 0, 0, DateTimeKind.Utc) };

        TopicEventHelper.GetUserDays(allDay, Berlin).Should().Be((new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 26, 0, 0, 0, DateTimeKind.Unspecified)), "the days do not move");
        TopicEventHelper.GetEnd(allDay).Should().Be(new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc));
        TopicEventHelper.GetEnd(new TopicEvent { StartDate = late.StartDate }).Should().Be(late.StartDate.AddHours(1), "no end: one hour");
    }

    [Test]
    [Description("The iCalendar file: UTC times, all-day dates with the day after the last day, escaped text, folded lines")]
    public void ICalendar_Test()
    {
        var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var timed = new TopicEvent
        {
            TopicID = 5,
            StartDate = new DateTime(2026, 12, 18, 18, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2026, 12, 18, 21, 30, 0, DateTimeKind.Utc),
            Location = "Town hall; room 1, floor 2"
        };

        var file = TopicEventHelper.ToICalendar(timed, "Meetup", "https://forum.example/topic/5/meetup", "forum.example", now);

        file.Should().StartWith("BEGIN:VCALENDAR\r\nVERSION:2.0\r\n");
        file.Should().Contain("UID:topic-5@forum.example\r\n");
        file.Should().Contain("DTSTAMP:20261203T100000Z\r\n");
        file.Should().Contain("DTSTART:20261218T180000Z\r\nDTEND:20261218T213000Z\r\n");
        file.Should().Contain(@"LOCATION:Town hall\; room 1\, floor 2" + "\r\n");
        file.Should().EndWith("END:VEVENT\r\nEND:VCALENDAR\r\n");

        var allDay = new TopicEvent { TopicID = 6, AllDay = true, StartDate = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc) };

        file = TopicEventHelper.ToICalendar(allDay, new string('x', 100), "u", "h", now);

        file.Should().Contain("DTSTART;VALUE=DATE:20261224\r\nDTEND;VALUE=DATE:20261225\r\n");
        file.Should().NotContain("LOCATION");
        file.Split("\r\n").Should().OnlyContain(line => line.Length <= 75, "long lines are folded");
        file.Should().Contain("SUMMARY:" + new string('x', 67) + "\r\n " + new string('x', 33) + "\r\n");
    }

    [Test]
    [Description("Lines with non-ASCII characters are folded at 75 octets and an emoji is not split (it was folded at 75 characters)")]
    public void ICalendar_Folds_Octets_Test()
    {
        var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var allDay = new TopicEvent { TopicID = 6, AllDay = true, StartDate = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc) };
        var summary = "Weihnachtsfeier " + string.Concat(Enumerable.Repeat("äöü😀", 30));

        var file = TopicEventHelper.ToICalendar(allDay, summary, "u", "h", now);

        file.Split("\r\n").Should().OnlyContain(line => Encoding.UTF8.GetByteCount(line) <= 75, "lines have at most 75 octets");
        file.Should().NotContain("�");
        Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(file)).Should().Be(file, "no surrogate pair is split");

        // unfolded the text is complete
        file.Replace("\r\n ", string.Empty).Should().Contain($"SUMMARY:{summary}\r\n");
    }

    [Test]
    [Description("Times are saved in UTC (from the time zone of the user), all-day events as their days; the edit page gets the user times back")]
    public async Task Save_And_Load_Test()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);
        var start = new DateTime(2026, 12, 18, 19, 0, 0, DateTimeKind.Unspecified);

        (await this.Service.SaveAsync(
             this.Actors.Member,
             topic,
             TopicEventHelper.ToCommand(new TopicEventInputModel { AddEvent = true, Start = start, End = start.AddHours(2), Location = " <b>Town hall</b> " }),
             Berlin)).Succeeded.Should().BeTrue();

        var saved = this.Service.GetEvent(topic);

        saved.StartDate.Should().Be(new DateTime(2026, 12, 18, 18, 0, 0, DateTimeKind.Utc));
        saved.EndDate.Should().Be(new DateTime(2026, 12, 18, 20, 0, 0, DateTimeKind.Utc));
        saved.Location.Should().Be("Town hall");

        var input = TopicEventHelper.ToInput(saved, Berlin);

        input.AddEvent.Should().BeTrue();
        input.Start.Should().Be(start);
        input.End.Should().Be(start.AddHours(2));

        await this.Service.SaveAsync(
            this.Actors.Member,
            topic,
            TopicEventHelper.ToCommand(new TopicEventInputModel { AddEvent = true, AllDay = true, Start = start, End = start.AddDays(2) }),
            Berlin);

        saved = this.Service.GetEvent(topic);

        saved.AllDay.Should().BeTrue();
        saved.StartDate.Should().Be(new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc));
        saved.EndDate.Should().Be(new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));

        await this.Service.SaveAsync(this.Actors.Member, topic, TopicEventHelper.ToCommand(new TopicEventInputModel()), Berlin);

        this.Service.GetEvent(topic).Should().BeNull("without the switch the event is removed");
    }

    [Test]
    [Description("Only the topic starter and the moderators save the event; a wrong input is refused")]
    public async Task Save_Access_And_Validation_Test()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);
        var input = TopicEventHelper.ToCommand(new TopicEventInputModel { AddEvent = true, Start = DateTime.UtcNow.AddDays(1) });

        (await this.Service.SaveAsync(this.Actors.Member, topic, input, Berlin)).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Service.SaveAsync(this.Actors.Guest, topic, input, Berlin)).Failure.Should().Be(ServiceFailure.AccessDenied);

        var wrong = await this.Service.SaveAsync(this.Actors.Moderator, topic, TopicEventHelper.ToCommand(new TopicEventInputModel { AddEvent = true }), Berlin);

        wrong.Succeeded.Should().BeFalse();
        wrong.Error.Tag.Should().Be("NEED_START");

        (await this.Service.SaveAsync(this.Actors.Moderator, topic, input, Berlin)).Succeeded.Should().BeTrue();
    }

    [Test]
    [Description("An end before the start is no end, the location is cut to the column (255 characters)")]
    public async Task Save_End_Before_Start_And_Long_Location_Test()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);
        var start = new DateTime(2026, 12, 18, 19, 0, 0, DateTimeKind.Unspecified);

        await this.Service.SaveAsync(
            this.Actors.Member,
            topic,
            TopicEventHelper.ToCommand(new TopicEventInputModel { AddEvent = true, Start = start, End = start, Location = new string('l', 300) }),
            TimeZoneInfo.Utc);

        var saved = this.Service.GetEvent(topic);

        saved.EndDate.Should().BeNull();
        saved.Location.Should().HaveLength(255);
    }

    [Test]
    [Description("A member goes to the event and not anymore; the list is in the order of the members; not for guests, ended events and locked topics")]
    public async Task Attendees_Test()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);

        await this.Service.SaveAsync(this.Actors.Member, topic, TopicEventHelper.ToCommand(new TopicEventInputModel { AddEvent = true, Start = DateTime.UtcNow.AddDays(2) }), TimeZoneInfo.Utc);

        var eventId = this.Service.GetEvent(topic).ID;

        (await this.Service.ToggleAttendanceAsync(this.Actors.Moderator, topic)).Should().BeTrue();
        (await this.Service.ToggleAttendanceAsync(this.Actors.Member, topic)).Should().BeTrue();
        (await this.Service.ToggleAttendanceAsync(this.Actors.Guest, topic)).Should().BeNull();

        this.Service.GetAttendees(eventId).Select(u => u.ID).Should().Equal(this.Actors.ModeratorId, this.Actors.MemberId);

        (await this.Service.ToggleAttendanceAsync(this.Actors.Moderator, topic)).Should().BeFalse();
        this.Service.GetAttendees(eventId).Select(u => u.ID).Should().Equal(this.Actors.MemberId);

        await this.Resolve<IRepository<Topic>>().UpdateOnlyAsync(() => new Topic { Flags = (int)TopicFlags.Flags.IsLocked }, t => t.ID == topic);

        (await this.Service.ToggleAttendanceAsync(this.Actors.Member, topic)).Should().BeNull("the topic is locked");

        var ended = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);

        await this.Service.SaveAsync(this.Actors.Member, ended, TopicEventHelper.ToCommand(new TopicEventInputModel { AddEvent = true, Start = DateTime.UtcNow.AddDays(-2) }), TimeZoneInfo.Utc);

        (await this.Service.ToggleAttendanceAsync(this.Actors.Member, ended)).Should().BeNull("the event ended");
    }

    [Test]
    [Description("The calendar lists the events of the time from forums the user can read, not deleted topics or events of other times")]
    public async Task List_In_Range_Test()
    {
        var hiddenForum = this.Database.AddForum("Hidden");
        var start = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

        var visible = this.AddEventTopic(this.Actors.ForumId, start);
        var deleted = this.AddEventTopic(this.Actors.ForumId, start, t => t.Flags |= 8);
        var hidden = this.AddEventTopic(hiddenForum, start);
        var later = this.AddEventTopic(this.Actors.ForumId, start.AddMonths(2));

        var list = await this.Service.ListInRangeAsync(this.Actors.Member, start.AddDays(-3), start.AddDays(3));

        list.Select(e => e.Topic.ID).Should().Equal(visible);
        list[0].Forum.ID.Should().Be(this.Actors.ForumId);

        (await this.Service.GetReadableEventAsync(this.Actors.Member, hidden)).Should().BeNull();
        (await this.Service.GetReadableEventAsync(this.Actors.Member, deleted)).Should().BeNull();
        (await this.Service.GetReadableEventAsync(this.Actors.Member, later)).Should().NotBeNull();
    }

    [Test]
    [Description("Erasing a topic deletes its event and attendees; merging moves it to the other topic when that has none")]
    public async Task Erase_And_Merge_Test()
    {
        var start = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        var erased = this.AddEventTopic(this.Actors.ForumId, start);
        var erasedEvent = this.Service.GetEvent(erased).ID;

        await this.Resolve<IRepository<EventAttendee>>().InsertAsync(new EventAttendee { TopicEventID = erasedEvent, UserID = this.Actors.MemberId, Created = DateTime.UtcNow });

        await this.Resolve<IRepository<Topic>>().DeleteAsync(this.Actors.ForumId, erased, true);

        this.Service.GetEvent(erased).Should().BeNull();
        (await this.Resolve<IRepository<EventAttendee>>().GetAsync(a => a.TopicEventID == erasedEvent)).Should().BeEmpty();

        var source = this.AddEventTopic(this.Actors.ForumId, start);
        var target = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Target");

        this.Database.AddMessage(source, this.Actors.MemberId, "source post");
        this.Database.AddMessage(target, this.Actors.MemberId, "target post");

        (await this.Resolve<ITopicMergeService>().MergeAsync(this.Actors.Moderator, source, target, false, 1)).Succeeded.Should().BeTrue();

        this.Service.GetEvent(target).Should().NotBeNull("the event goes with the merged topic");
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context
    }

    private int AddEventTopic(int forumId, DateTime start, Action<Topic> configure = null)
    {
        var topic = this.Database.AddTopic(
            forumId,
            this.Actors.MemberId,
            $"Event {Guid.NewGuid():N}",
            t =>
                {
                    t.LastPosted = start.AddDays(-10);
                    configure?.Invoke(t);
                });

        this.Resolve<IRepository<TopicEvent>>().Insert(new TopicEvent { TopicID = topic, StartDate = start });

        return topic;
    }
}
