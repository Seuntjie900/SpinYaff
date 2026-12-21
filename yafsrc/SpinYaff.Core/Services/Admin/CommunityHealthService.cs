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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.Linq;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The health of the community of a board (upstream YAF.NET e38c98feb8): how the board did in a period compared with
/// the period before.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class CommunityHealthService(IServiceLocator serviceLocator) : ICommunityHealthService, IHaveServiceLocator
{
    /// <summary>
    /// The topics waiting for a reply that are shown.
    /// </summary>
    private const int WaitingTopics = 10;

    /// <summary>
    /// The lapsing members that are shown.
    /// </summary>
    private const int LapsingMembers = 20;

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <summary>
    /// Gets the bucket of the age of a topic.
    /// </summary>
    /// <param name="days">The age in days.</param>
    /// <returns>The index of the bucket.</returns>
    public static int Bucket(double days)
    {
        for (var i = 0; i < CommunityHealthReport.AgeBuckets.Count; i++)
        {
            if (days < CommunityHealthReport.AgeBuckets[i])
            {
                return i;
            }
        }

        return CommunityHealthReport.AgeBuckets.Count;
    }

    /// <summary>
    /// Gets the median of times.
    /// </summary>
    /// <param name="times">The times.</param>
    /// <returns>The median, or <see langword="null"/> without times.</returns>
    public static TimeSpan? Median(IReadOnlyList<TimeSpan> times)
    {
        if (times.Count == 0)
        {
            return null;
        }

        var sorted = times.OrderBy(t => t).ToList();
        var middle = sorted.Count / 2;

        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    /// <inheritdoc />
    public CommunityHealthReport GetReport(IForumActor admin, int days, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var boardId = admin.BoardId;
        var start = now.AddDays(-days);
        var previousStart = start.AddDays(-days);

        // the forums of the board
        var categoryIds = this.GetRepository<Category>().Get(c => c.BoardID == boardId).Select(c => c.ID).ToList();

        var forums = this.GetRepository<Forum>().Get(f => categoryIds.Contains(f.CategoryID)).ToDictionary(f => f.ID);

        var forumIds = forums.Keys.ToList();

        var guests = this.GetRepository<User>()
            .Get(u => u.BoardID == boardId && (u.Flags & 4) == 4).Select(u => u.ID).ToHashSet();

        // the visible topics of the board, the new topics of both periods and the ones without a reply
        var topics = this.GetRepository<Topic>().Get(
            t => forumIds.Contains(t.ForumID) && t.TopicMovedID == null && (t.Flags & 8) != 8
                 && (t.Posted >= previousStart || t.NumPosts == 1));

        // the visible posts of both periods in the topics of the board
        var periodPosts = this.GetRepository<Message>().Get(
            m => m.Posted >= previousStart && (m.Flags & 16) == 16 && (m.Flags & 8) != 8);

        var postTopicIds = periodPosts.Select(p => p.TopicID).Distinct().ToList();

        var boardTopicIds = postTopicIds.Count == 0
                                ? []
                                : this.GetRepository<Topic>().Get(t => postTopicIds.Contains(t.ID) && forumIds.Contains(t.ForumID))
                                    .Select(t => t.ID).ToHashSet();

        var posts = periodPosts.Where(p => boardTopicIds.Contains(p.TopicID)).ToList();

        // the first reply of another member to each topic
        var starters = topics.ToDictionary(t => t.ID, t => t.UserID);

        var firstReplies = posts.Where(p => p.Position > 0 && starters.TryGetValue(p.TopicID, out var starter) && starter != p.UserID)
            .GroupBy(p => p.TopicID)
            .ToDictionary(g => g.Key, g => g.Min(p => p.Posted));

        var newMembers = this.GetRepository<User>()
            .Get(u => u.BoardID == boardId && u.Joined >= previousStart && (u.Flags & 4) != 4 && (u.Flags & 32) != 32);

        PeriodHealth Period(DateTime from, DateTime to)
        {
            var periodTopics = topics.Where(t => t.Posted >= from && t.Posted < to).ToList();
            var postsOfPeriod = posts.Where(p => p.Posted >= from && p.Posted < to).ToList();
            var replyTimes = ReplyTimes(periodTopics, firstReplies);

            return new PeriodHealth(
                periodTopics.Count,
                postsOfPeriod.Count(p => p.Position > 0),
                postsOfPeriod.Where(p => !guests.Contains(p.UserID)).Select(p => p.UserID).Distinct().Count(),
                newMembers.Count(u => u.Joined >= from && u.Joined < to),
                replyTimes.Count,
                replyTimes.Count(time => time <= TimeSpan.FromDays(1)),
                Median(replyTimes));
        }

        var current = Period(start, now.AddSeconds(1));
        var previous = Period(previousStart, start);

        // the open topics without a reply, by age
        var unansweredTopics = topics
            .Where(t => t.NumPosts == 1 && !t.TopicFlags.IsLocked && forums.ContainsKey(t.ForumID) && t.Posted <= now)
            .ToList();

        var unanswered = new int[CommunityHealthReport.AgeBuckets.Count + 1];

        unansweredTopics.ForEach(t => unanswered[Bucket((now - t.Posted).TotalDays)]++);

        var waiting = unansweredTopics.Where(t => t.Posted >= start).OrderBy(t => t.Posted).Take(WaitingTopics).ToList();

        // the forums
        var forumHealth = topics.Where(t => t.Posted >= start && forums.ContainsKey(t.ForumID))
            .GroupBy(t => t.ForumID)
            .Select(
                g =>
                    {
                        var replyTimes = ReplyTimes(g, firstReplies);

                        return new ForumHealth(forums[g.Key], g.Count(), replyTimes.Count, Median(replyTimes));
                    })
            .OrderByDescending(f => f.Topics).ThenBy(f => f.Forum.Name)
            .ToList();

        // the regulars of the period before who did not post in the period
        var postedNow = posts.Where(p => p.Posted >= start).Select(p => p.UserID).ToHashSet();

        var regulars = posts.Where(p => p.Posted < start && !guests.Contains(p.UserID) && !postedNow.Contains(p.UserID))
            .GroupBy(p => p.UserID)
            .Where(g => g.Count() >= CommunityHealthReport.RegularPosts)
            .Select(g => (UserID: g.Key, Posts: g.Count(), LastPost: g.Max(p => p.Posted)))
            .OrderByDescending(r => r.Posts).ThenByDescending(r => r.LastPost)
            .Take(LapsingMembers)
            .ToList();

        var regularIds = regulars.Select(r => r.UserID).ToList();

        var users = regularIds.Count == 0
                        ? []
                        : this.GetRepository<User>().Get(u => regularIds.Contains(u.ID)).Where(u => !u.UserFlags.IsDeleted)
                            .ToDictionary(u => u.ID);

        var lapsing = regulars.Where(r => users.ContainsKey(r.UserID))
            .Select(r => new LapsingMember(users[r.UserID], r.Posts, r.LastPost))
            .ToList();

        return new CommunityHealthReport(days, current, previous, unanswered, waiting, forumHealth, lapsing);
    }

    /// <summary>
    /// The times to the first reply of other members.
    /// </summary>
    /// <param name="topics">The topics.</param>
    /// <param name="firstReplies">The first replies by topic.</param>
    /// <returns>The times.</returns>
    private static List<TimeSpan> ReplyTimes(IEnumerable<Topic> topics, Dictionary<int, DateTime> firstReplies)
    {
        return [.. topics.Where(t => firstReplies.ContainsKey(t.ID)).Select(t => firstReplies[t.ID] - t.Posted)];
    }
}
