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

namespace SpinYaff.Data.EF;

/// <summary>
/// The SQL of the full-text search of a provider (50-11): the database keeps the index of the posts and topics (an EF
/// migration of the provider). Each query takes its values as the parameters <c>{0}</c>, <c>{1}</c>, ... (EF
/// <c>SqlQueryRaw</c>) and returns the columns <c>MessageId</c> and <c>TopicId</c>, or <c>Value</c> for a count.
/// </summary>
public interface IYafFullTextSearchSql
{
    /// <summary>
    /// The posts whose text or topic subject matches the search, newest first. Parameters: <c>{0}</c> the search
    /// (web search syntax), <c>{1}</c> the readable forums (int[]), <c>{2}</c> the moderated forums (int[]),
    /// <c>{3}</c> the most posts.
    /// </summary>
    /// <param name="names">The names of the forum.</param>
    /// <returns>The SQL.</returns>
    string FindMessages(YafDbNames names);

    /// <summary>
    /// The topics whose subject has one of the words, best match first, with their first visible post. Parameters:
    /// <c>{0}</c> the words (<see cref="AnyWord"/>), <c>{1}</c> the readable forums, <c>{2}</c> the moderated forums,
    /// <c>{3}</c> the topic left out, <c>{4}</c> the most topics.
    /// </summary>
    /// <param name="names">The names of the forum.</param>
    /// <returns>The SQL.</returns>
    string FindSimilarTopics(YafDbNames names);

    /// <summary>
    /// The number of posts whose text matches the search. Parameters: <c>{0}</c> the search, <c>{1}</c> the highest
    /// number counted.
    /// </summary>
    /// <param name="names">The names of the forum.</param>
    /// <returns>The SQL.</returns>
    string CountMessages(YafDbNames names);

    /// <summary>
    /// The value of the words parameter of <see cref="FindSimilarTopics"/>: any of the words.
    /// </summary>
    /// <param name="words">The words.</param>
    /// <returns>The parameter value.</returns>
    string AnyWord(System.Collections.Generic.IReadOnlyList<string> words);
}
