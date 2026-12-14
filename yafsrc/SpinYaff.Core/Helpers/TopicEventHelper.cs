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
namespace SpinYaff.Core.Helpers;

using System;
using System.Globalization;
using System.Text;


using SpinYaff.Types.InputModels;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// The event of a topic: the input of the forms, the dates in the time zone of the user and the iCalendar file.
/// An all-day event is stored as its days (midnight, no time zone), an event with times in UTC.
/// </summary>
public static class TopicEventHelper
{
    /// <summary>
    /// Checks the input; returns the tag of the CALENDAR text of the error or null.
    /// </summary>
    /// <param name="input">The input.</param>
    /// <returns>The tag or null.</returns>
    public static string Validate(TopicEventInputModel input)
    {
        if (input is not { AddEvent: true })
        {
            return null;
        }

        if (!input.Start.HasValue)
        {
            return "NEED_START";
        }

        if (input.End.HasValue && (input.AllDay
                                       ? input.End.Value.Date < input.Start.Value.Date
                                       : input.End.Value < input.Start.Value))
        {
            return "END_BEFORE_START";
        }

        return null;
    }

    /// <summary>
    /// The command of the service from the fields of the page.
    /// </summary>
    /// <param name="input">The fields of the event.</param>
    /// <returns>The command, or <c>null</c>.</returns>
    public static TopicEventCommand ToCommand(TopicEventInputModel input)
    {
        return input is null ? null : new TopicEventCommand(input.AddEvent, input.Start, input.End, input.AllDay, input.Location);
    }

    /// <summary>
    /// Gets the input of the edit page for a saved event (the times in the time zone of the user).
    /// </summary>
    /// <param name="topicEvent">The event or null.</param>
    /// <param name="timeZone">The time zone of the user.</param>
    /// <returns>The input.</returns>
    public static TopicEventInputModel ToInput(TopicEvent topicEvent, TimeZoneInfo timeZone)
    {
        if (topicEvent is null)
        {
            return new TopicEventInputModel();
        }

        DateTime? end = null;

        if (topicEvent.EndDate is { } endDate)
        {
            end = topicEvent.AllDay ? endDate.Date : ToUser(endDate, timeZone);
        }

        return new TopicEventInputModel {
                   AddEvent = true,
                   AllDay = topicEvent.AllDay,
                   Start = topicEvent.AllDay ? topicEvent.StartDate.Date : ToUser(topicEvent.StartDate, timeZone),
                   End = end,
                   Location = topicEvent.Location
               };
    }

    /// <summary>
    /// Gets the first and the last day of the event in the time zone of the user.
    /// </summary>
    /// <param name="topicEvent">The event.</param>
    /// <param name="timeZone">The time zone of the user.</param>
    /// <returns>The days.</returns>
    public static (DateTime First, DateTime Last) GetUserDays(TopicEvent topicEvent, TimeZoneInfo timeZone)
    {
        if (topicEvent.AllDay)
        {
            var first = topicEvent.StartDate.Date;

            return (first, topicEvent.EndDate is { } end && end.Date > first ? end.Date : first);
        }

        var start = ToUser(topicEvent.StartDate, timeZone);

        if (topicEvent.EndDate is not { } endDate)
        {
            return (start.Date, start.Date);
        }

        var last = ToUser(endDate, timeZone);

        // an event that ends at midnight ends the day before
        var lastDay = last.TimeOfDay == TimeSpan.Zero && last > start ? last.Date.AddDays(-1) : last.Date;

        return (start.Date, lastDay < start.Date ? start.Date : lastDay);
    }

    /// <summary>
    /// Checks if the current member can say "I'm going" (the event card): a member with the read access, the topic
    /// and forum are not locked, the event did not end. The service checks it again.
    /// </summary>
    /// <param name="context">The context of the page.</param>
    /// <param name="topicEvent">The event.</param>
    /// <param name="now">The time now (UTC).</param>
    /// <returns><c>true</c> if the member can attend.</returns>
    public static bool CanAttend(BoardContext context, TopicEvent topicEvent, DateTime now)
    {
        if (context.IsGuest || context.MembershipUser is null || !context.ForumReadAccess
            || context.PageTopic is not { } topic || topic.TopicFlags.IsDeleted || topic.TopicFlags.IsLocked
            || context.PageForum is { ForumFlags.IsLocked: true })
        {
            return false;
        }

        return GetEnd(topicEvent) > now;
    }

    /// <summary>
    /// Gets the end of the event (UTC; an all-day event ends after its last day, in the latest time zone, an event
    /// without end one hour after the start).
    /// </summary>
    /// <param name="topicEvent">The event.</param>
    /// <returns>The end.</returns>
    public static DateTime GetEnd(TopicEvent topicEvent)
    {
        if (topicEvent.AllDay)
        {
            var last = topicEvent.EndDate is { } end && end.Date > topicEvent.StartDate.Date ? end.Date : topicEvent.StartDate.Date;

            return DateTime.SpecifyKind(last.AddDays(1).AddHours(12), DateTimeKind.Utc);
        }

        return DateTime.SpecifyKind(topicEvent.EndDate ?? topicEvent.StartDate.AddHours(1), DateTimeKind.Utc);
    }

    /// <summary>
    /// Formats the time of the event for the user (dates of an all-day event, otherwise the times in the
    /// time zone of the user).
    /// </summary>
    /// <param name="topicEvent">The event.</param>
    /// <returns>The text.</returns>
    public static string FormatWhen(TopicEvent topicEvent)
    {
        var dateTime = BoardContext.Current.Get<IDateTimeService>();

        if (topicEvent.AllDay)
        {
            var first = dateTime.FormatCalendarDate(topicEvent.StartDate.Date);

            return topicEvent.EndDate is { } end && end.Date > topicEvent.StartDate.Date
                       ? $"{first} – {dateTime.FormatCalendarDate(end.Date)}"
                       : first;
        }

        var timeZone = BoardContext.Current.TimeZoneInfoUser;
        var start = $"{dateTime.FormatCalendarDate(ToUser(topicEvent.StartDate, timeZone).Date)}, {FormatTime(topicEvent.StartDate)}";

        if (topicEvent.EndDate is not { } endDate)
        {
            return start;
        }

        var days = GetUserDays(topicEvent, timeZone);

        return days.First == days.Last
                   ? $"{start} – {FormatTime(endDate)}"
                   : $"{start} – {dateTime.FormatCalendarDate(ToUser(endDate, timeZone).Date)}, {FormatTime(endDate)}";
    }

    /// <summary>
    /// Formats the time (hours and minutes) of a UTC time in the time zone and the culture of the user.
    /// </summary>
    /// <param name="utc">The time (UTC).</param>
    /// <returns>The text.</returns>
    public static string FormatTime(DateTime utc)
    {
        return ToUser(utc, BoardContext.Current.TimeZoneInfoUser)
            .ToString("t", BoardContext.Current.Get<ILocalization>().Culture);
    }

    /// <summary>
    /// Creates the iCalendar file (RFC 5545) of the event; long lines are folded at 75 UTF-8 octets.
    /// </summary>
    /// <param name="topicEvent">The event.</param>
    /// <param name="summary">The subject of the topic.</param>
    /// <param name="url">The address of the topic.</param>
    /// <param name="host">The host name (for the id of the event).</param>
    /// <param name="now">The time of the file (UTC).</param>
    /// <returns>The file.</returns>
    public static string ToICalendar(TopicEvent topicEvent, string summary, string url, string host, DateTime now)
    {
        var builder = new StringBuilder();

        void Line(string line)
        {
            // lines are folded at 75 octets (UTF-8, the next line starts with a space that counts),
            // a character (e.g. an emoji of two chars) is never split
            var octets = 0;
            var i = 0;

            while (i < line.Length)
            {
                var length = char.IsHighSurrogate(line[i]) && i + 1 < line.Length && char.IsLowSurrogate(line[i + 1])
                                 ? 2
                                 : 1;
                var size = Encoding.UTF8.GetByteCount(line.AsSpan(i, length));

                if (octets + size > 75)
                {
                    builder.Append("\r\n ");
                    octets = 1;
                }

                builder.Append(line, i, length);
                octets += size;
                i += length;
            }

            builder.Append("\r\n");
        }

        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:-//YAF.NET//Forum Events//EN");
        Line("CALSCALE:GREGORIAN");
        Line("METHOD:PUBLISH");
        Line("BEGIN:VEVENT");
        Line($"UID:topic-{topicEvent.TopicID.ToString(CultureInfo.InvariantCulture)}@{host}");
        Line($"DTSTAMP:{FormatUtc(now)}");

        if (topicEvent.AllDay)
        {
            // the end of an all-day event is the day after the last day
            var last = topicEvent.EndDate is { } end && end.Date > topicEvent.StartDate.Date ? end.Date : topicEvent.StartDate.Date;

            // the gregorian date (the persian culture wrote the persian year)
            Line($"DTSTART;VALUE=DATE:{topicEvent.StartDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}");
            Line($"DTEND;VALUE=DATE:{last.AddDays(1).ToString("yyyyMMdd", CultureInfo.InvariantCulture)}");
        }
        else
        {
            Line($"DTSTART:{FormatUtc(topicEvent.StartDate)}");

            if (topicEvent.EndDate is { } end)
            {
                Line($"DTEND:{FormatUtc(end)}");
            }
        }

        Line($"SUMMARY:{EscapeText(summary)}");

        if (!string.IsNullOrWhiteSpace(topicEvent.Location))
        {
            Line($"LOCATION:{EscapeText(topicEvent.Location)}");
        }

        Line($"DESCRIPTION:{EscapeText(url)}");
        Line($"URL:{url}");
        Line("END:VEVENT");
        Line("END:VCALENDAR");

        return builder.ToString();
    }

    /// <summary>
    /// Escapes a text value of iCalendar.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The escaped text.</returns>
    public static string EscapeText(string text)
    {
        return (text ?? string.Empty).Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,")
            .Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", string.Empty);
    }

    private static string FormatUtc(DateTime dateTime)
    {
        return DateTime.SpecifyKind(dateTime, DateTimeKind.Utc).ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
    }

    private static DateTime ToUser(DateTime utc, TimeZoneInfo timeZone)
    {
        return TrimSeconds(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), timeZone ?? TimeZoneInfo.Utc));
    }

    private static DateTime TrimSeconds(DateTime dateTime)
    {
        return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, dateTime.Minute, 0, dateTime.Kind);
    }
}
