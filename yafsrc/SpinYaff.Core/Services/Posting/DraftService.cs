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

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The drafts of new topics and replies (upstream YAF.NET 368e55a89b).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class DraftService : IDraftService, IHaveServiceLocator
{
    /// <summary>
    /// The longest text of a draft when the board has no maximum post size.
    /// </summary>
    private const int MaxDraftLength = 1_000_000;

    /// <summary>
    /// Initializes a new instance of the <see cref="DraftService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public DraftService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public Draft GetTopicDraft(IForumActor actor, int forumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return null;
        }

        var userId = actor.UserId;

        return this.GetRepository<Draft>().Get(d => d.UserID == userId && d.ForumID == forumId && d.TopicID == null)
            .OrderByDescending(d => d.Updated).FirstOrDefault();
    }

    /// <inheritdoc />
    public Draft GetReplyDraft(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return null;
        }

        var userId = actor.UserId;

        return this.GetRepository<Draft>().Get(d => d.UserID == userId && d.TopicID == topicId)
            .OrderByDescending(d => d.Updated).FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<Draft> SaveAsync(IForumActor actor, int? forumId, int? topicId, DraftData data)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(data);

        if (actor.IsGuest || !topicId.HasValue && !forumId.HasValue)
        {
            return null;
        }

        var maxPostSize = this.Get<BoardSettings>().MaxPostSize;
        var maxLength = maxPostSize > 0 ? maxPostSize : MaxDraftLength;

        // the subject and the description only belong to a new topic
        var subject = topicId.HasValue ? null : Truncate(data.Subject, 100);
        var description = topicId.HasValue ? null : Truncate(data.Description, 255);
        var message = Truncate(data.Message, maxLength);

        var draft = topicId.HasValue
                        ? this.GetReplyDraft(actor, topicId.Value)
                        : this.GetTopicDraft(actor, forumId.Value);

        if (draft is null)
        {
            draft = new Draft
                    {
                        UserID = actor.UserId,
                        ForumID = topicId.HasValue ? null : forumId,
                        TopicID = topicId,
                        Subject = subject,
                        Description = description,
                        MessageText = message,
                        Updated = DateTime.UtcNow
                    };

            draft.ID = await this.GetRepository<Draft>().InsertAsync(draft);

            return draft;
        }

        draft.Subject = subject;
        draft.Description = description;
        draft.MessageText = message;
        draft.Updated = DateTime.UtcNow;

        await this.GetRepository<Draft>().UpdateAsync(draft);

        return draft;
    }

    /// <inheritdoc />
    public Task DeleteTopicDraftAsync(IForumActor actor, int forumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return Task.CompletedTask;
        }

        var userId = actor.UserId;

        return this.GetRepository<Draft>().DeleteAsync(d => d.UserID == userId && d.ForumID == forumId && d.TopicID == null);
    }

    /// <inheritdoc />
    public Task DeleteReplyDraftAsync(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return Task.CompletedTask;
        }

        var userId = actor.UserId;

        return this.GetRepository<Draft>().DeleteAsync(d => d.UserID == userId && d.TopicID == topicId);
    }

    /// <inheritdoc />
    public async Task<List<(Draft Draft, Forum Forum, Topic Topic)>> GetOwnDraftsAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return [];
        }

        var userId = actor.UserId;

        var drafts = (await this.GetRepository<Draft>().GetAsync(d => d.UserID == userId))
            .OrderByDescending(d => d.Updated).ToList();

        var topicIds = drafts.Where(d => d.TopicID.HasValue).Select(d => d.TopicID.Value).Distinct().ToList();

        var topics = topicIds.Count > 0
                         ? (await this.GetRepository<Topic>().GetAsync(t => topicIds.Contains(t.ID))).ToDictionary(t => t.ID)
                         : [];

        var forumIds = drafts.Where(d => d.ForumID.HasValue).Select(d => d.ForumID.Value)
            .Concat(topics.Values.Select(t => t.ForumID)).Distinct().ToList();

        var forums = forumIds.Count > 0
                         ? (await this.GetRepository<Forum>().GetAsync(f => forumIds.Contains(f.ID))).ToDictionary(f => f.ID)
                         : [];

        var list = new List<(Draft Draft, Forum Forum, Topic Topic)>();

        foreach (var draft in drafts)
        {
            if (draft.TopicID.HasValue)
            {
                // a reply: the topic (not deleted) and its forum
                if (topics.TryGetValue(draft.TopicID.Value, out var topic) && !topic.TopicFlags.IsDeleted
                    && forums.TryGetValue(topic.ForumID, out var topicForum))
                {
                    list.Add((draft, topicForum, topic));
                }
            }
            else if (draft.ForumID.HasValue && forums.TryGetValue(draft.ForumID.Value, out var forum))
            {
                list.Add((draft, forum, null));
            }
        }

        return list;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteOwnAsync(IForumActor actor, int draftId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return false;
        }

        var userId = actor.UserId;

        return await this.GetRepository<Draft>().DeleteAsync(d => d.ID == draftId && d.UserID == userId) > 0;
    }

    /// <summary>
    /// Cuts a text to a length.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="length">The length.</param>
    /// <returns>The text, at most <paramref name="length"/> characters long.</returns>
    private static string Truncate(string text, int length)
    {
        return text is not null && text.Length > length ? text[..length] : text;
    }
}
