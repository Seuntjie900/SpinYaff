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

namespace SpinYaff.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Linq;
using System.ComponentModel;
using System.Threading.Tasks;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Objects;

/// <summary>
/// The queries of the search (50-11).
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface ISearchQuery
{
    /// <summary>
    /// Only Get Number of Search Results (Hits)
    /// </summary>
    /// <param name="input">
    /// The input.
    /// </param>
    /// <returns>
    /// The <see cref="int"/>.
    /// </returns>
    int CountHits(string input);

    /// <summary>
    /// Searches for similar words
    /// </summary>
    /// <param name="filter">
    /// The filter.
    /// </param>
    /// <param name="input">
    /// The input.
    /// </param>
    /// <param name="fieldName">
    /// Name of the field.
    /// </param>
    /// <returns>
    /// Returns the list of search results.
    /// </returns>
    List<SearchMessage> SearchSimilar(string filter, string input, string fieldName = "");

    /// <summary>
    /// Searches for similar words, at most the given number of results (upstream YAF.NET 8410e19c33).
    /// </summary>
    /// <param name="filter">The filter.</param>
    /// <param name="input">The input.</param>
    /// <param name="fieldName">Name of the field.</param>
    /// <param name="maxResults">The maximum number of results.</param>
    /// <returns>The results.</returns>
    List<SearchMessage> SearchSimilar(string filter, string input, string fieldName, int maxResults) =>
        [.. this.SearchSimilar(filter, input, fieldName).Take(maxResults)];

    /// <summary>
    /// Searches the paged.
    /// </summary>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="input">The input.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <param name="fieldName">Name of the field.</param>
    /// <param name="groupByTopic">Only return the latest matching post of each topic.</param>
    /// <returns>
    /// Returns the search results
    /// </returns>
    Task<Tuple<List<SearchMessage>, int>> SearchPagedAsync(
        int forumId,
        string input,
        int pageIndex,
        int pageSize,
        string fieldName = "",
        bool groupByTopic = false);

    /// <summary>
    /// Searches the default.
    /// </summary>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="input">The input.</param>
    /// <param name="fieldName">Name of the field.</param>
    /// <returns>
    /// Returns the search results
    /// </returns>
    Task<Tuple<List<SearchMessage>, int>> SearchDefaultAsync(int forumId, string input, string fieldName = "");

    /// <summary>
    /// Searches the messages and returns a page of the results, in the order of the search (upstream YAF.NET
    /// 8363c88129; the provider may sort by relevance and correct misspelled words).
    /// </summary>
    /// <param name="searchTopic">The search.</param>
    /// <returns>The messages of the page and the number of hits the current user can see.</returns>
    async Task<SearchGridDataSet> SearchAsync(SearchTopic searchTopic)
    {
        var (messages, total) = await this.SearchPagedAsync(
            searchTopic.ForumId,
            searchTopic.SearchTerm,
            searchTopic.Page,
            searchTopic.PageSize,
            groupByTopic: searchTopic.SearchType == SearchResultType.Topics);

        return new SearchGridDataSet
               {
                   PageNumber = searchTopic.Page,
                   TotalRecords = total,
                   PageSize = searchTopic.PageSize,
                   SearchResults = messages
               };
    }
}
