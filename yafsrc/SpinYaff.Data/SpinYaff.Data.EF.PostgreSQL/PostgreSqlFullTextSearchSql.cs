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

namespace SpinYaff.Data.EF.PostgreSQL;

using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The full-text search of PostgreSQL (50-11): the generated <c>tsvector</c> columns <c>SearchVector</c> of the posts
/// (their text without the hidden content) and of the topics (their subject), with GIN indexes (migration
/// <c>FullTextSearch</c>). The text search configuration is <c>simple</c>: no stemming and no stop words, the same for
/// every language of a board.
/// </summary>
internal sealed class PostgreSqlFullTextSearchSql : IYafFullTextSearchSql
{
    /// <summary>
    /// The text search configuration of the columns and the queries.
    /// </summary>
    public const string Configuration = "simple";

    /// <inheritdoc />
    public string FindMessages(YafDbNames names)
    {
        return $$"""
                SELECT m."MessageID" AS "MessageId", m."TopicID" AS "TopicId"
                FROM {{Table(names, "Message")}} m
                JOIN {{Table(names, "Topic")}} t ON t."TopicID" = m."TopicID"
                CROSS JOIN websearch_to_tsquery('{{Configuration}}', {0}) q
                WHERE (m."SearchVector" @@ q OR t."SearchVector" @@ q)
                  AND {{Visible("m", "t")}}
                ORDER BY m."MessageID" DESC
                LIMIT {3}
                """;
    }

    /// <inheritdoc />
    public string FindSimilarTopics(YafDbNames names)
    {
        return $$"""
                SELECT x."MessageId", x."TopicId"
                FROM (
                    SELECT DISTINCT ON (t."TopicID") m."MessageID" AS "MessageId", t."TopicID" AS "TopicId",
                           ts_rank(t."SearchVector", q) AS "Rank"
                    FROM {{Table(names, "Topic")}} t
                    CROSS JOIN to_tsquery('{{Configuration}}', {0}) q
                    JOIN {{Table(names, "Message")}} m ON m."TopicID" = t."TopicID"
                    WHERE t."SearchVector" @@ q AND t."TopicID" <> {3}
                      AND {{Visible("m", "t")}}
                    ORDER BY t."TopicID", m."MessageID") x
                ORDER BY x."Rank" DESC, x."TopicId" DESC
                LIMIT {4}
                """;
    }

    /// <inheritdoc />
    public string CountMessages(YafDbNames names)
    {
        return $$"""
                SELECT COUNT(*)::int AS "Value"
                FROM (SELECT 1 FROM {{Table(names, "Message")}} m
                      WHERE m."SearchVector" @@ websearch_to_tsquery('{{Configuration}}', {0})
                      LIMIT {1}) x
                """;
    }

    /// <inheritdoc />
    public string AnyWord(IReadOnlyList<string> words)
    {
        // each word a quoted lexeme (no operators of the input), any of them
        return string.Join(" | ", words.Select(w => $"'{w.Replace("\\", @"\\").Replace("'", "''")}'"));
    }

    /// <summary>
    /// The posts a user can see (the rules of the Lucene search): the forums of <c>{1}</c>, deleted and unapproved
    /// posts only in the forums of <c>{2}</c>, no deleted or moved topics.
    /// </summary>
    /// <param name="message">The alias of the posts.</param>
    /// <param name="topic">The alias of the topics.</param>
    /// <returns>The condition.</returns>
    private static string Visible(string message, string topic)
    {
        return $$"""
                {{topic}}."ForumID" = ANY({1}) AND ({{topic}}."Flags" & 8) = 0 AND {{topic}}."TopicMovedID" IS NULL
                  AND (({{message}}."Flags" & 24) = 16 OR {{topic}}."ForumID" = ANY({2}))
                """;
    }

    /// <summary>
    /// The quoted name of a table, with its schema.
    /// </summary>
    /// <param name="names">The names of the forum.</param>
    /// <param name="modelName">The model name.</param>
    /// <returns>The name.</returns>
    private static string Table(YafDbNames names, string modelName)
    {
        var table = $"\"{names.Table(modelName)}\"";

        return names.Schema == null ? table : $"\"{names.Schema}\".{table}";
    }
}
