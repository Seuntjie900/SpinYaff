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
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The deleted topics and posts of the board (moved from the Restore page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class RecycleBinService : IRecycleBinService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RecycleBinService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public RecycleBinService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public List<PagedTopic> GetDeletedTopicsPaged(IForumActor admin, string filter, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Topic>().GetDeletedTopicsPaged(admin.BoardId, filter, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public List<PagedMessage> GetDeletedMessagesPaged(IForumActor admin, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Message>().GetDeletedMessagesPaged(admin.BoardId, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public async Task<bool> RestoreTopicAsync(IForumActor admin, int topicId)
    {
        var topic = await this.GetBoardTopicAsync(admin, topicId);

        if (topic is null)
        {
            return false;
        }

        var firstMessage = await this.GetRepository<Message>()
                               .GetSingleAsync(m => m.TopicID == topicId && m.Position == 0);

        if (firstMessage != null)
        {
            await this.GetRepository<Message>().RestoreAsync(topic.ForumID, topicId, firstMessage);
        }

        var flags = topic.TopicFlags;

        flags.IsDeleted = false;

        await this.GetRepository<Topic>().UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, t => t.ID == topicId);

        // the links of the moved topic in the old forums were deleted with it
        await this.GetRepository<Topic>().UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, t => t.TopicMovedID == topicId);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteTopicAsync(IForumActor admin, int topicId)
    {
        var topic = await this.GetBoardTopicAsync(admin, topicId);

        if (topic is null)
        {
            return false;
        }

        await this.GetRepository<Topic>().DeleteAsync(topic.ForumID, topicId, true);

        return true;
    }

    /// <inheritdoc />
    public async Task DeleteAllTopicsAsync(IForumActor admin, string filter)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var deletedTopics = await this.GetRepository<Topic>().GetDeletedTopicsAsync(admin.BoardId, filter);

        foreach (var x in deletedTopics.Select(x => x.Item2))
        {
            await this.GetRepository<Topic>().DeleteAsync(x.ForumID, x.ID, true);
        }
    }

    /// <inheritdoc />
    public async Task DeleteEmptyTopicsAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only the topics of the board
        var boardForums = this.GetRepository<Forum>().ListAll(admin.BoardId)
            .Where(f => f.Item2 != null).Select(f => f.Item2.ID).ToHashSet();

        var deletedTopics = await this.GetRepository<Topic>().GetAsync(t => (t.Flags & 8) == 8 && t.NumPosts.Equals(0));

        // the links of a deleted moved topic go with their topic (they are restored or erased with it)
        var targetIds = deletedTopics.Where(t => t.TopicMovedID.HasValue).Select(t => t.TopicMovedID.Value).Distinct().ToList();

        HashSet<int> deletedTargets = targetIds.Count == 0
                                 ? []
                                 : (await this.GetRepository<Topic>().GetAsync(t => targetIds.Contains(t.ID) && (t.Flags & 8) == 8))
                                 .Select(t => t.ID).ToHashSet();

        foreach (var topic in deletedTopics.Where(
                     t => boardForums.Contains(t.ForumID)
                          && (!t.TopicMovedID.HasValue || !deletedTargets.Contains(t.TopicMovedID.Value))))
        {
            await this.GetRepository<Topic>().DeleteAsync(topic.ForumID, topic.ID, true);
        }
    }

    /// <inheritdoc />
    public async Task<bool> RestorePostAsync(IForumActor admin, int messageId)
    {
        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);
        var topic = message is null ? null : await this.GetBoardTopicAsync(admin, message.TopicID);

        if (topic is null)
        {
            return false;
        }

        await this.GetRepository<Message>().RestoreAsync(topic.ForumID, topic.ID, message);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeletePostAsync(IForumActor admin, int messageId)
    {
        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);
        var topic = message is null ? null : await this.GetBoardTopicAsync(admin, message.TopicID);

        if (topic is null)
        {
            return false;
        }

        await this.GetRepository<Message>().DeleteAsync(topic.ForumID, topic.ID, message, true, string.Empty, true, true);

        return true;
    }

    /// <inheritdoc />
    public async Task DeleteAllPostsAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var messages = this.GetRepository<Message>().GetDeletedMessages(admin.BoardId);

        foreach (var x in messages)
        {
            await this.GetRepository<Message>().DeleteAsync(
                x.Item1.ID,
                x.Item3.TopicID,
                x.Item3,
                true,
                string.Empty,
                true,
                true);
        }
    }

    /// <summary>
    /// Gets a topic of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The topic, or null for a topic of another board.</returns>
    private async Task<Topic> GetBoardTopicAsync(IForumActor admin, int topicId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null)
        {
            return null;
        }

        var forum = await this.GetRepository<Forum>().GetByIdAsync(topic.ForumID);

        return forum != null && await this.GetRepository<Category>().ExistsAsync(
                   c => c.ID == forum.CategoryID && c.BoardID == admin.BoardId)
                   ? topic
                   : null;
    }
}
