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
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The experts of the forums (upstream YAF.NET d5bdb7e518). The answers and reactions of all forums are computed at once
/// and cached for an hour; accepting or removing an answer forgets them.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ForumExpertsService(IServiceLocator serviceLocator) : IForumExpertsService, IHaveServiceLocator
{
    /// <summary>
    /// The cache key of the expertise of the members.
    /// </summary>
    private const string CacheKey = "ForumExpertise";

    /// <summary>
    /// The flag of an accepted answer.
    /// </summary>
    private const int AnswerFlag = 1024;

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public IReadOnlyList<ForumExpertise> GetExperts(int forumId)
    {
        return [.. this.GetAll().Where(e => e.ForumID == forumId && e.Score >= ForumExpertise.MinScore)
                   .OrderByDescending(e => e.Score).ThenByDescending(e => e.Answers).ThenBy(e => e.UserID)
                   .Take(ForumExpertise.MaxExperts)];
    }

    /// <inheritdoc />
    public ForumExpertise GetExpert(int forumId, int userId)
    {
        return this.GetExperts(forumId).FirstOrDefault(e => e.UserID == userId);
    }

    /// <inheritdoc />
    public IReadOnlyList<ForumExpert> GetExpertMembers(int forumId)
    {
        var experts = this.GetExperts(forumId);

        if (experts.Count == 0)
        {
            return [];
        }

        var userIds = experts.Select(e => e.UserID).ToList();
        var users = this.GetRepository<User>().Get(u => userIds.Contains(u.ID)).ToDictionary(u => u.ID);

        return [.. experts.Where(e => users.ContainsKey(e.UserID)).Select(e => new ForumExpert(users[e.UserID], e))];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ForumKnownFor>> GetKnownForAsync(IForumActor reader, int userId)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var known = this.GetAll().Where(e => e.UserID == userId && e.Score >= ForumExpertise.MinScore).ToList();

        if (known.Count == 0)
        {
            return [];
        }

        var readable = (await this.Get<IForumAccessService>().GetForumIdsWithRightAsync(reader, ForumRight.Read)).ToHashSet();

        var shown = known.Where(e => readable.Contains(e.ForumID)).OrderByDescending(e => e.Score).ThenBy(e => e.ForumID)
            .Take(ForumExpertise.MaxExperts).ToList();

        var forumIds = shown.Select(e => e.ForumID).ToList();
        var forums = forumIds.Count == 0
                         ? []
                         : (await this.GetRepository<Forum>().GetAsync(f => forumIds.Contains(f.ID))).ToDictionary(f => f.ID);

        return [.. shown.Where(e => forums.ContainsKey(e.ForumID)).Select(
                   e => new ForumKnownFor(forums[e.ForumID], e, this.GetExpert(e.ForumID, e.UserID) is not null))];
    }

    /// <inheritdoc />
    public void Reset()
    {
        this.Get<IDataCache>().Remove(CacheKey);
    }

    /// <inheritdoc />
    public IReadOnlyList<ForumExpertise> Compute(DateTime now)
    {
        var since = now.AddDays(-ForumExpertise.Days);

        // the accepted answers of the 12 months (approved, not deleted)
        var answers = this.GetRepository<Message>().Get(
            m => m.Posted >= since && (m.Flags & AnswerFlag) == AnswerFlag && (m.Flags & 16) == 16 && (m.Flags & 8) != 8);

        // the reactions of other members of the 12 months
        var reactions = this.GetRepository<Thanks>().Get(r => r.ThanksDate >= since && r.ThanksFromUserID != r.ThanksToUserID);

        var reactionMessageIds = reactions.Select(r => r.MessageID).Distinct().ToList();

        var reactionMessages = reactionMessageIds.Count == 0
                                   ? []
                                   : this.GetRepository<Message>().Get(
                                       m => reactionMessageIds.Contains(m.ID) && (m.Flags & 16) == 16 && (m.Flags & 8) != 8);

        var messages = answers.Concat(reactionMessages).DistinctBy(m => m.ID).ToDictionary(m => m.ID);

        // the visible topics of the posts (not moved, not deleted)
        var topicIds = messages.Values.Select(m => m.TopicID).Distinct().ToList();

        var topics = topicIds.Count == 0
                         ? []
                         : this.GetRepository<Topic>().Get(
                             t => topicIds.Contains(t.ID) && t.TopicMovedID == null && (t.Flags & 8) != 8).ToDictionary(t => t.ID);

        // the members that count (no guests, no deleted members)
        var userIds = messages.Values.Select(m => m.UserID).Distinct().ToList();

        var members = userIds.Count == 0
                          ? []
                          : this.GetRepository<User>().Get(u => userIds.Contains(u.ID) && (u.Flags & 4) != 4 && (u.Flags & 32) != 32)
                              .Select(u => u.ID).ToHashSet();

        // an answer counts when it is the answer of the topic and isn't the own topic of the member
        var answerCounts = answers
            .Where(m => members.Contains(m.UserID) && topics.TryGetValue(m.TopicID, out var t) && t.AnswerMessageId == m.ID
                        && t.UserID != m.UserID)
            .GroupBy(m => (topics[m.TopicID].ForumID, m.UserID))
            .ToDictionary(g => g.Key, g => g.Count());

        // a reaction counts when it is a reaction to the post of the member
        var reactionCounts = reactions
            .Where(r => messages.TryGetValue(r.MessageID, out var m) && m.UserID == r.ThanksToUserID && members.Contains(m.UserID)
                        && topics.ContainsKey(m.TopicID))
            .GroupBy(r => (topics[messages[r.MessageID].TopicID].ForumID, messages[r.MessageID].UserID))
            .ToDictionary(g => g.Key, g => g.Count());

        return [.. answerCounts.Keys.Union(reactionCounts.Keys).Select(
                   k => new ForumExpertise(
                       k.UserID,
                       k.ForumID,
                       answerCounts.GetValueOrDefault(k),
                       reactionCounts.GetValueOrDefault(k)))];
    }

    /// <summary>
    /// Gets the expertise of the members in all forums (cached for an hour).
    /// </summary>
    /// <returns>The expertise.</returns>
    private List<ForumExpertise> GetAll()
    {
        return this.Get<IDataCache>().GetOrSet(CacheKey, () => this.Compute(DateTime.UtcNow).ToList(), TimeSpan.FromHours(1));
    }
}
