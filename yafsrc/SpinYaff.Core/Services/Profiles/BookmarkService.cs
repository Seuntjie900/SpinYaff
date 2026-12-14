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

namespace SpinYaff.Core.Services.Profiles;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;

/// <summary>
/// The bookmarked posts of the members (upstream YAF.NET 25432c704c).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class BookmarkService : IBookmarkService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BookmarkService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public BookmarkService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public HashSet<int> GetTopicBookmarks(IForumActor actor, int topicId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return [];
        }

        var userId = actor.UserId;

        var bookmarked = this.GetRepository<Bookmark>().Get(b => b.UserID == userId).Select(b => b.MessageID).ToList();

        if (bookmarked.Count == 0)
        {
            return [];
        }

        // only the posts of the topic
        return [.. this.GetRepository<Message>().Get(m => m.TopicID == topicId && bookmarked.Contains(m.ID)).Select(m => m.ID)];
    }

    /// <inheritdoc />
    public async Task<bool?> ToggleAsync(IForumActor actor, int messageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return null;
        }

        var userId = actor.UserId;
        var repository = this.GetRepository<Bookmark>();

        if (await repository.DeleteAsync(b => b.UserID == userId && b.MessageID == messageId) > 0)
        {
            return false;
        }

        // a new bookmark only for a post the member can read
        if (!await this.Get<IForumAccessService>().CanReadMessageAsync(actor, messageId))
        {
            return null;
        }

        await repository.InsertAsync(new Bookmark { UserID = userId, MessageID = messageId, Created = DateTime.UtcNow });

        return true;
    }

    /// <inheritdoc />
    public Task SetNoteAsync(IForumActor actor, int bookmarkId, string note)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return Task.CompletedTask;
        }

        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        if (note is { Length: > 255 })
        {
            note = note[..255];
        }

        var userId = actor.UserId;

        return this.GetRepository<Bookmark>().UpdateOnlyAsync(
            () => new Bookmark { Note = note },
            b => b.ID == bookmarkId && b.UserID == userId);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteOwnAsync(IForumActor actor, int bookmarkId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return false;
        }

        var userId = actor.UserId;

        return await this.GetRepository<Bookmark>().DeleteAsync(b => b.ID == bookmarkId && b.UserID == userId) > 0;
    }

    /// <inheritdoc />
    public async Task<List<(Bookmark Bookmark, Message Message, Topic Topic, Forum Forum, User Author)>> GetOwnBookmarksAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest)
        {
            return [];
        }

        var userId = actor.UserId;

        var bookmarks = (await this.GetRepository<Bookmark>().GetAsync(b => b.UserID == userId))
            .OrderByDescending(b => b.Created).ToList();

        if (bookmarks.Count == 0)
        {
            return [];
        }

        var messageIds = bookmarks.Select(b => b.MessageID).ToList();
        var messages = (await this.GetRepository<Message>().GetAsync(m => messageIds.Contains(m.ID))).ToDictionary(m => m.ID);

        var topicIds = messages.Values.Select(m => m.TopicID).Distinct().ToList();
        var topics = (await this.GetRepository<Topic>().GetAsync(t => topicIds.Contains(t.ID))).ToDictionary(t => t.ID);

        var forumIds = topics.Values.Select(t => t.ForumID).Distinct().ToList();
        var forums = (await this.GetRepository<Forum>().GetAsync(f => forumIds.Contains(f.ID))).ToDictionary(f => f.ID);

        var authorIds = messages.Values.Select(m => m.UserID).Distinct().ToList();
        var authors = (await this.GetRepository<User>().GetAsync(u => authorIds.Contains(u.ID))).ToDictionary(u => u.ID);

        var access = this.Get<IForumAccessService>();
        var moderated = (await access.GetForumIdsWithRightAsync(actor, ForumRight.Moderate)).ToHashSet();

        var list = new List<(Bookmark Bookmark, Message Message, Topic Topic, Forum Forum, User Author)>();

        foreach (var bookmark in bookmarks)
        {
            if (!messages.TryGetValue(bookmark.MessageID, out var message)
                || !topics.TryGetValue(message.TopicID, out var topic)
                || !forums.TryGetValue(topic.ForumID, out var forum)
                || !authors.TryGetValue(message.UserID, out var author))
            {
                continue;
            }

            // the post can (still) be read; a post of a deleted topic only for moderators
            if (!await access.CanReadMessageAsync(actor, message, forum.ID)
                || topic.TopicFlags.IsDeleted && !moderated.Contains(forum.ID))
            {
                continue;
            }

            list.Add((bookmark, message, topic, forum, author));
        }

        return list;
    }
}
