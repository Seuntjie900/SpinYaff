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
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;

using Autofac;

using Lucene.Net.Analysis.Standard;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Configuration;
using SpinYaff.Core.Context;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The search with the full-text search of the database (50-11, <c>BoardConfiguration:SearchProvider = Database</c>):
/// the database keeps its index up to date, so the index methods do nothing. The results are those of the Lucene
/// search as far as the database can: the same visibility, the newest posts first, the same fields of the results
/// and the matches highlighted in the same way.
/// </summary>
/// <remarks>
/// The search syntax is the web search syntax of the database (PostgreSQL <c>websearch_to_tsquery</c>): all the
/// words (Lucene: any of them), <c>"a phrase"</c>, <c>-word</c> and <c>or</c>; no fields, wildcards or fuzzy search.
/// All words must be in the text or all in the subject of the topic; the author and the tags are not searched.
/// </remarks>
/// <param name="serviceLocator">The service locator.</param>
internal class DatabaseSearch(IServiceLocator serviceLocator) : ISearch, IHaveServiceLocator
{
    /// <summary>
    /// The most fragments of a highlighted post (as the Lucene search).
    /// </summary>
    private const int MaxFragments = 20;

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public bool HasOwnIndex => false;

    /// <summary>
    /// Gets the full-text search store.
    /// </summary>
    private IFullTextSearchStore Store =>
        this.Get<IFullTextSearchStore>();

    /// <inheritdoc />
    public void Optimize()
    {
        // the database keeps the index
    }

    /// <inheritdoc />
    public bool ClearSearchIndex()
    {
        return true;
    }

    /// <inheritdoc />
    public void DeleteSearchIndexRecordByMessageId(int messageId)
    {
        // the database keeps the index
    }

    /// <inheritdoc />
    public void DeleteSearchIndexRecordByTopicId(int topicId)
    {
        // the database keeps the index
    }

    /// <inheritdoc />
    public Task<bool> AddSearchIndexAsync(IEnumerable<SearchMessage> messageList)
    {
        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public void AddSearchIndexItem(SearchMessage message)
    {
        // the database keeps the index
    }

    /// <inheritdoc />
    public void UpdateSearchIndexItem(SearchMessage message, bool dispose = false)
    {
        // the database keeps the index
    }

    /// <inheritdoc />
    public int CountHits(string input)
    {
        return IsEmpty(input) ? 0 : this.Store.CountMessages(input, 1000);
    }

    /// <inheritdoc />
    public List<SearchMessage> SearchSimilar(string filter, string input, string fieldName = "")
    {
        if (IsEmpty(input))
        {
            return [];
        }

        try
        {
            // the words of the title, without the stop words of the Lucene search (any word: "the" would match
            // almost every topic)
            var words = Words(input).Where(w => !StandardAnalyzer.STOP_WORDS_SET.Contains(w)).ToList();

            if (words.Count == 0)
            {
                return [];
            }

            var (readable, moderated) = Access(this.GetRepository<VAccess>().GetUserAccess(BoardContext.Current.PageUserID));

            if (readable.Count == 0)
            {
                return [];
            }

            var hits = this.Store.FindSimilarTopics(
                words,
                readable,
                moderated,
                filter.IsSet() ? filter.ToType<int>() : 0,
                this.HitsLimit(1000));

            var messages = this.Load(hits);

            return [.. hits.Where(h => messages.ContainsKey(h.MessageId)).Select(h => this.MapSimilar(messages[h.MessageId]))];
        }
        catch (Exception exception)
        {
            this.Get<ILogger<DatabaseSearch>>().Error(exception, "Search Error");

            return [];
        }
    }

    /// <inheritdoc />
    public async Task<Tuple<List<SearchMessage>, int>> SearchPagedAsync(
        int forumId,
        string input,
        int pageIndex,
        int pageSize,
        string fieldName = "",
        bool groupByTopic = false)
    {
        if (!input.IsSet())
        {
            return new Tuple<List<SearchMessage>, int>([], 0);
        }

        try
        {
            return await this.SearchAsync(forumId, input, pageIndex, pageSize, groupByTopic);
        }
        catch (Exception exception)
        {
            this.Get<ILogger<DatabaseSearch>>().Error(exception, "Search Error");
        }

        return new Tuple<List<SearchMessage>, int>([], 0);
    }

    /// <inheritdoc />
    public async Task<Tuple<List<SearchMessage>, int>> SearchDefaultAsync(int forumId, string input, string fieldName = "")
    {
        return input.IsNotSet()
                   ? new Tuple<List<SearchMessage>, int>([], 0)
                   : await this.SearchAsync(forumId, input, 0, 1000, false);
    }

    /// <summary>
    /// Whether the search has nothing to look for (like the Lucene search: only wildcards).
    /// </summary>
    /// <param name="input">The input.</param>
    /// <returns>Whether the search is empty.</returns>
    private static bool IsEmpty(string input)
    {
        return input.IsNotSet() || input.Replace("*", string.Empty).Replace("?", string.Empty).IsNotSet();
    }

    /// <summary>
    /// The words of a text, in lower case, each once.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The words.</returns>
    private static List<string> Words(string text)
    {
        return [.. Regex.Matches(text, @"\w+", RegexOptions.None, Constants.RegexTimeout)
                   .Select(m => m.Value.ToLowerInvariant()).Distinct()];
    }

    /// <summary>
    /// The forums the user can read and the ones the user moderates.
    /// </summary>
    /// <param name="access">The access of the user.</param>
    /// <returns>The forum ids.</returns>
    private static (List<int> Readable, List<int> Moderated) Access(List<VAccess> access)
    {
        return ([.. access.Where(v => v.ReadAccess > 0).Select(v => v.ForumID).Distinct()],
                [.. access.Where(v => v.ModeratorAccess > 0).Select(v => v.ForumID).Distinct()]);
    }

    /// <summary>
    /// The words of the search that are highlighted: not the excluded ones (<c>-word</c>) and not <c>or</c>.
    /// </summary>
    /// <param name="input">The search.</param>
    /// <returns>The expression of the words, <see langword="null"/> for none.</returns>
    private static Regex Terms(string input)
    {
        var words = Regex.Matches(input, @"(?<![\w-])-\w+|\w+", RegexOptions.None, Constants.RegexTimeout)
            .Select(m => m.Value).Where(w => !w.StartsWith('-') && !w.Equals("or", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        return words.Count == 0
                   ? null
                   : new Regex(
                       $@"\b(?:{string.Join("|", words.Select(Regex.Escape))})\b",
                       RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                       Constants.RegexTimeout);
    }

    /// <summary>
    /// Marks the words of the search in a text (with the markers of the Lucene search). A long text is cut to the
    /// fragments with a match, like the fragments of the Lucene highlighter.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="terms">The words.</param>
    /// <param name="fragmentSize">The size of a fragment.</param>
    /// <returns>The text with the markers, or the text when nothing matches.</returns>
    private static string Highlight(string text, Regex terms, int fragmentSize)
    {
        if (terms == null || text.IsNotSet() || !terms.IsMatch(text))
        {
            return text;
        }

        if (text.Length <= fragmentSize)
        {
            return Mark(text, terms);
        }

        var fragments = new List<string>();
        var start = 0;

        while (start < text.Length && fragments.Count < MaxFragments)
        {
            // a fragment ends at a white space: a word is not cut
            var end = Math.Min(text.Length, start + fragmentSize);

            while (end < text.Length && !char.IsWhiteSpace(text[end]))
            {
                end++;
            }

            var fragment = text[start..end];

            if (terms.IsMatch(fragment))
            {
                fragments.Add(Mark(fragment, terms));
            }

            start = end;
        }

        return string.Join(" ... ", fragments);
    }

    /// <summary>
    /// Puts the markers around the words.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="terms">The words.</param>
    /// <returns>The text with the markers.</returns>
    private static string Mark(string text, Regex terms)
    {
        return terms.Replace(text, m => $"{Search.HighlightStart}{m.Value}{Search.HighlightEnd}");
    }

    /// <summary>
    /// The most results (<see cref="BoardSettings.ReturnSearchMax"/>), also the size of a fragment.
    /// </summary>
    /// <param name="pageSize">The size of the page, when the setting is 0.</param>
    /// <returns>The limit.</returns>
    private int HitsLimit(int pageSize)
    {
        var limit = this.Get<BoardSettings>().ReturnSearchMax;

        return limit == 0 ? pageSize : limit;
    }

    /// <summary>
    /// Searches the posts: the page of the results and the number of results.
    /// </summary>
    /// <param name="forumId">The forum, 0 for all.</param>
    /// <param name="input">The search.</param>
    /// <param name="pageIndex">The page.</param>
    /// <param name="pageSize">The size of the page.</param>
    /// <param name="groupByTopic">Only the latest matching post of each topic.</param>
    /// <returns>The results of the page and the number of results.</returns>
    private async Task<Tuple<List<SearchMessage>, int>> SearchAsync(
        int forumId,
        string input,
        int pageIndex,
        int pageSize,
        bool groupByTopic)
    {
        if (IsEmpty(input))
        {
            return new Tuple<List<SearchMessage>, int>([], 0);
        }

        var userAccess = await this.GetRepository<VAccess>().GetUserAccessAsync(BoardContext.Current.PageUserID);

        // filter forum
        if (forumId > 0)
        {
            userAccess = userAccess.FindAll(v => v.ForumID == forumId);
        }

        var (readable, moderated) = Access(userAccess);

        if (readable.Count == 0)
        {
            return new Tuple<List<SearchMessage>, int>([], 0);
        }

        var hitsLimit = this.HitsLimit(pageSize);

        // the newest posts first (as the Lucene search)
        var hits = await this.Store.FindMessagesAsync(input, readable, moderated, hitsLimit);

        if (groupByTopic)
        {
            hits = [.. hits.DistinctBy(h => h.TopicId)];
        }

        var page = hits.Skip(pageSize * pageIndex).Take(pageSize).ToList();

        var messages = this.Load(page);
        var terms = Terms(input);

        var results = new List<SearchMessage>();

        foreach (var hit in page.Where(h => messages.ContainsKey(h.MessageId)))
        {
            results.Add(await this.MapAsync(messages[hit.MessageId], terms, hitsLimit));
        }

        return new Tuple<List<SearchMessage>, int>(results, hits.Count);
    }

    /// <summary>
    /// The posts of the results.
    /// </summary>
    /// <param name="hits">The results.</param>
    /// <returns>The posts by id.</returns>
    private Dictionary<int, SearchMessage> Load(List<(int MessageId, int TopicId)> hits)
    {
        return hits.Count == 0
                   ? []
                   : this.Store.GetSearchMessages([.. hits.Select(h => h.MessageId)]).ToDictionary(m => m.MessageId);
    }

    /// <summary>
    /// A result of the search, as the Lucene search maps its documents: the text without the hidden content, the
    /// words of the search marked, formatted with the BB codes, the texts of the users html encoded.
    /// </summary>
    /// <param name="message">The post.</param>
    /// <param name="terms">The words of the search.</param>
    /// <param name="fragmentSize">The size of a fragment.</param>
    /// <returns>The result.</returns>
    private async Task<SearchMessage> MapAsync(SearchMessage message, Regex terms, int fragmentSize)
    {
        var text = this.Get<IFormatMessage>().RemoveHiddenBBCodeContent(message.Message ?? string.Empty);

        var formattedMessage = await this.Get<IFormatMessage>().FormatMessageWithAllBBCodesAsync(
            Highlight(text, terms, fragmentSize),
            message.MessageId,
            message.UserId ?? 0);

        var topic = message.Topic ?? string.Empty;
        var encodedTopic = HttpUtility.HtmlEncode(topic);

        string posted;

        // the time is stored in the invariant culture (not the one of the browser, e.g. German could not read it)
        if (DateTime.TryParse(
                message.Posted,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var postedDateTime))
        {
            posted = this.Get<BoardSettings>().ShowRelativeTime
                         ? postedDateTime.ToRelativeTime()
                         : this.Get<IDateTimeService>().Format(DateTimeFormat.BothTopic, postedDateTime);
        }
        else
        {
            posted = message.Posted;
        }

        return new SearchMessage
                   {
                       MessageId = message.MessageId,
                       Message = Search.ReplaceHighlightMarkers(formattedMessage),
                       Flags = message.Flags,
                       Posted = posted,
                       UserName = HttpUtility.HtmlEncode(Author(message)),
                       UserId = message.UserId,
                       TopicId = message.TopicId,
                       Topic = Search.ReplaceHighlightMarkers(Highlight(encodedTopic, terms, int.MaxValue)),
                       TopicTags = HttpUtility.HtmlEncode(message.TopicTags ?? string.Empty),
                       ForumId = message.ForumId,
                       Description = HttpUtility.HtmlEncode(message.Description ?? topic),
                       TopicUrl = this.Get<ILinkBuilder>().GetTopicLink(message.TopicId ?? 0, topic),
                       MessageUrl = this.Get<ILinkBuilder>().GetMessageLink(topic, message.MessageId),
                       ForumUrl = this.Get<ILinkBuilder>().GetForumLink(message.ForumId ?? 0, message.ForumName ?? string.Empty),
                       UserDisplayName = HttpUtility.HtmlEncode(message.UserDisplayName ?? string.Empty),
                       ForumName = HttpUtility.HtmlEncode(message.ForumName ?? string.Empty),
                       UserStyle = this.UserStyle(message.UserStyle),
                       UserUrl = this.UserUrl(message)
                   };
    }

    /// <summary>
    /// A similar topic, as the Lucene search maps its documents.
    /// </summary>
    /// <param name="message">A post of the topic.</param>
    /// <returns>The result.</returns>
    private SearchMessage MapSimilar(SearchMessage message)
    {
        var topic = message.Topic ?? string.Empty;

        // the results are shown with javascript (innerHTML), the texts of the users are html encoded
        return new SearchMessage
                   {
                       Topic = HttpUtility.HtmlEncode(topic),
                       TopicId = message.TopicId,
                       TopicUrl = this.Get<ILinkBuilder>().GetTopicLink(message.TopicId ?? 0, topic),
                       Posted = message.Posted,
                       UserId = message.UserId,
                       UserName = HttpUtility.HtmlEncode(Author(message)),
                       UserDisplayName = HttpUtility.HtmlEncode(message.UserDisplayName ?? string.Empty),
                       ForumName = message.ForumName ?? string.Empty,
                       ForumUrl = this.Get<ILinkBuilder>().GetForumLink(message.ForumId ?? 0, message.ForumName ?? string.Empty),
                       UserStyle = message.UserStyle ?? string.Empty
                   };
    }

    /// <summary>
    /// The name of the author (the Lucene field <c>Author</c>).
    /// </summary>
    /// <param name="message">The post.</param>
    /// <returns>The name.</returns>
    private static string Author(SearchMessage message)
    {
        return message.UserName ?? message.UserDisplayName ?? string.Empty;
    }

    /// <summary>
    /// The (html encoded) style of the name of the author, like the user links of the board.
    /// </summary>
    /// <param name="style">The style of the author.</param>
    /// <returns>The style for the style attribute, or an empty string.</returns>
    private string UserStyle(string style)
    {
        return style.IsSet() && this.Get<BoardSettings>().UseStyledNicks
                   ? HttpUtility.HtmlEncode(this.Get<IStyleTransform>().Decode(style))
                   : string.Empty;
    }

    /// <summary>
    /// The link to the profile of the author of a result (none for a guest).
    /// </summary>
    /// <param name="message">The post.</param>
    /// <returns>The profile link, or an empty string.</returns>
    private string UserUrl(SearchMessage message)
    {
        if (message.UserId is not > 0 || message.UserId == BoardContext.Current.GuestUserID)
        {
            return string.Empty;
        }

        var name = this.Get<BoardSettings>().EnableDisplayName ? message.UserDisplayName ?? string.Empty : Author(message);

        return this.Get<ILinkBuilder>().GetUserProfileLink(message.UserId ?? 0, name);
    }
}
