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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The full-text search of the database on the EF engine (50-11): the SQL of the provider
/// (<see cref="IYafDbProvider.FullTextSearch"/>), the posts of the results read like the index feed.
/// </summary>
/// <param name="factory">The context factory.</param>
internal class EfFullTextSearchStore(IYafDbContextFactory factory) : IFullTextSearchStore
{
    /// <inheritdoc />
    public async Task<List<(int MessageId, int TopicId)>> FindMessagesAsync(
        string input,
        IReadOnlyCollection<int> readableForumIds,
        IReadOnlyCollection<int> moderatedForumIds,
        int limit)
    {
        await using var context = factory.CreateDbContext();

        var hits = await context.Database.SqlQueryRaw<SearchHit>(
                           Sql(context).FindMessages(context.Names),
                           input,
                           readableForumIds.ToArray(),
                           moderatedForumIds.ToArray(),
                           limit)
                       .ToListAsync();

        return hits.ConvertAll(h => (h.MessageId, h.TopicId));
    }

    /// <inheritdoc />
    public List<(int MessageId, int TopicId)> FindSimilarTopics(
        IReadOnlyList<string> words,
        IReadOnlyCollection<int> readableForumIds,
        IReadOnlyCollection<int> moderatedForumIds,
        int excludeTopicId,
        int limit)
    {
        using var context = factory.CreateDbContext();

        var sql = Sql(context);

        return context.Database.SqlQueryRaw<SearchHit>(
                sql.FindSimilarTopics(context.Names),
                sql.AnyWord(words),
                readableForumIds.ToArray(),
                moderatedForumIds.ToArray(),
                excludeTopicId,
                limit)
            .AsEnumerable().Select(h => (h.MessageId, h.TopicId)).ToList();
    }

    /// <inheritdoc />
    public int CountMessages(string input, int limit)
    {
        using var context = factory.CreateDbContext();

        return context.Database.SqlQueryRaw<int>(Sql(context).CountMessages(context.Names), input, limit)
            .AsEnumerable().Single();
    }

    /// <inheritdoc />
    public List<SearchMessage> GetSearchMessages(IReadOnlyCollection<int> messageIds)
    {
        using var context = factory.CreateDbContext();

        var ids = messageIds.ToArray();

        var query = from forum in context.Set<Forum>()
                    join topic in context.Set<Topic>() on forum.ID equals topic.ForumID
                    join message in context.Set<Message>() on topic.ID equals message.TopicID
                    join user in context.Set<User>() on message.UserID equals user.ID
                    where ids.Contains(message.ID)
                    select new { forum, topic, message, user };

        var rows = query.ToList();

        // the tags of the topics, as ITopicTagStore.ListAll gives them to the index feed
        var topicIds = rows.Select(r => r.topic.ID).Distinct().ToArray();

        var topicTags = (from topicTag in context.Set<TopicTag>()
                         join tag in context.Set<Tag>() on topicTag.TagID equals tag.ID
                         where topicIds.Contains(topicTag.TopicID)
                         select new { topicTag.TopicID, tag.TagName }).AsEnumerable().GroupBy(x => x.TopicID)
            .Select(g => new Tag { ID = g.Key, TagName = g.Select(t => t.TagName).ToDelimitedString(",") }).ToList();

        return rows.Select(q => new SearchMessage(Tuple.Create(q.forum, q.topic, q.message, q.user), topicTags)).ToList();
    }

    /// <summary>
    /// The SQL of the provider.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The SQL.</returns>
    private static IYafFullTextSearchSql Sql(YafDbContext context)
    {
        return context.Provider.FullTextSearch ?? throw new NotSupportedException(
                   $"The database search (BoardConfiguration:SearchProvider = Database) is not available for {context.Provider.ProviderName}: use the Lucene search.");
    }

    /// <summary>
    /// A row of the results.
    /// </summary>
    internal sealed class SearchHit
    {
        /// <summary>
        /// Gets or sets the post.
        /// </summary>
        public int MessageId { get; set; }

        /// <summary>
        /// Gets or sets the topic.
        /// </summary>
        public int TopicId { get; set; }
    }
}
