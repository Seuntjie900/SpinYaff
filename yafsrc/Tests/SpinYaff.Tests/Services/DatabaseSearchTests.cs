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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Tests.Services;

using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Autofac;

using Microsoft.Extensions.Logging;

using NSubstitute;

using SpinYaff.Core.BBCode;
using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Objects;

/// <summary>
/// 50-11: the <see cref="DatabaseSearch"/> service (the queries are the database's: an in-memory store here, the SQL of
/// PostgreSQL is tested in the EF parity tests). The scenarios of <see cref="LuceneSearchTests"/>: the access of the
/// user, the highlighting and formatting of the results, paging and grouping, the similar topics.
/// </summary>
[TestFixture]
[NonParallelizable]
public class DatabaseSearchTests
{
    private TestBoardContext board;

    private MemoryStore store;

    private ILogger<DatabaseSearch> logger;

    private int alice;

    private int forumA;

    private int forumB;

    private int hiddenForum;

    [SetUp]
    public void SetUp()
    {
        this.store = new MemoryStore();
        this.logger = Substitute.For<ILogger<DatabaseSearch>>();
        this.logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterInstance(this.store).As<IFullTextSearchStore>();
                b.RegisterInstance(this.logger).As<ILogger<DatabaseSearch>>();

                // the real formatting, it html encodes the message after the highlighting
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(_ => _ => new ProcessReplaceRules());
                b.RegisterType<BBCodeService>().As<IBBCodeService>();
                b.RegisterType<FormatMessage>().As<IFormatMessage>();
                b.RegisterType<BadWordReplace>().As<IBadWordReplace>();
                b.RegisterInstance(Substitute.For<IDateTimeService>()).As<IDateTimeService>();
            },
            useDatabase: true);

        this.board.BoardSettings.ShowRelativeTime = false;
        this.board.BoardSettings.ReturnSearchMax = 100;

        var db = this.board.Database;

        this.alice = db.AddUser("Alice");
        var eve = db.AddUser("Eve");

        var category = db.AddCategory();
        this.forumA = db.AddForum("Forum A", category);
        this.forumB = db.AddForum("Forum B", category);
        this.hiddenForum = db.AddForum("Staff", category);

        this.board.GrantAccess(this.alice, this.forumA);
        this.board.GrantAccess(this.alice, this.forumB);
        this.board.GrantAccess(eve, this.hiddenForum);
        this.board.LoginAs(this.alice);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The database keeps its index: the index methods do nothing, the index task skips")]
    public async Task The_Index_Is_The_Database_Test()
    {
        var search = this.NewSearch();

        search.HasOwnIndex.Should().BeFalse();
        search.ClearSearchIndex().Should().BeTrue();
        search.AddSearchIndexItem(Message(1, 10, this.forumA, "Topic", "text"));
        search.UpdateSearchIndexItem(Message(1, 10, this.forumA, "Topic", "text"));
        search.DeleteSearchIndexRecordByMessageId(1);
        search.DeleteSearchIndexRecordByTopicId(10);
        search.Optimize();
        await search.AddSearchIndexAsync([Message(1, 10, this.forumA, "Topic", "text")]);

        this.store.Messages.Should().BeEmpty();
    }

    [Test]
    [Description("A post can be found by its text, with the match highlighted")]
    public async Task Search_Test()
    {
        this.store.Add(Message(1, 10, this.forumA, "Database rocks", "the quick brown fox"));

        var (results, total) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        total.Should().Be(1);
        var hit = results.Single();
        hit.MessageId.Should().Be(1);
        hit.TopicId.Should().Be(10);
        hit.ForumId.Should().Be(this.forumA);
        hit.Message.Should().Contain("<mark>fox</mark>");
        hit.Topic.Should().Be("Database rocks");
        hit.ForumUrl.Should().Be($"/forum/{this.forumA}");
    }

    [Test]
    [Description("The forums the user can read and moderates go to the database, a forum filter keeps one")]
    public async Task Search_Passes_The_Access_Of_The_User_Test()
    {
        await this.NewSearch().SearchPagedAsync(0, "word", 0, 10);

        this.store.Readable.Should().BeEquivalentTo([this.forumA, this.forumB]);
        this.store.Moderated.Should().BeEmpty();

        await this.NewSearch().SearchPagedAsync(this.forumB, "word", 0, 10);

        this.store.Readable.Should().BeEquivalentTo([this.forumB]);

        this.store.Readable = null;

        (await this.NewSearch().SearchPagedAsync(this.hiddenForum, "word", 0, 10)).Item1.Should().BeEmpty();
        this.store.Readable.Should().BeNull("no readable forum: the database is not asked");
    }

    [Test]
    [Description("The highlighting of a match survives the BB code formatting of the message")]
    public async Task Highlight_In_Formatted_Message_Test()
    {
        this.store.Add(Message(1, 10, this.forumA, "Topic", "the [b]quick fox[/b] <script>"));

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        results.Single().Message.Should().Be("the <strong>quick <mark>fox</mark></strong> &lt;script&gt;");
    }

    [Test]
    [Description("A match in the url of a link stays a working link, only its text is highlighted")]
    public async Task Highlight_In_Link_Url_Test()
    {
        this.store.Add(Message(1, 10, this.forumA, "Topic", "[url=https://example.com/fox]the fox[/url]"));

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        var message = results.Single().Message;

        message.Should().Contain("href=\"https://example.com/fox\"").And.Contain("the <mark>fox</mark>");
        message.Should().NotContain("").And.NotContain("");
    }

    [Test]
    [Description("The words of the search are highlighted, not the excluded ones and not the operator or")]
    public async Task Highlight_Only_The_Searched_Words_Test()
    {
        this.store.Add(Message(1, 10, this.forumA, "Fox or Dog", "a fox, or a dog"));

        var hit = (await this.NewSearch().SearchPagedAsync(0, "Fox -dog or \"a fox\"", 0, 10)).Item1.Single();

        hit.Message.Should().Be("<mark>a</mark> <mark>fox</mark>, or <mark>a</mark> dog");
        hit.Topic.Should().Be("<mark>Fox</mark> or Dog");
    }

    [Test]
    [Description("A long post is cut to the fragments with a match")]
    public async Task Highlight_Fragments_Of_A_Long_Post_Test()
    {
        var filler = string.Join(" ", Enumerable.Repeat("filler", 40));

        this.store.Add(Message(1, 10, this.forumA, "Topic", $"start {filler} needle {filler} end"));

        var message = (await this.NewSearch().SearchPagedAsync(0, "needle", 0, 10)).Item1.Single().Message;

        message.Should().Contain("<mark>needle</mark>").And.NotContain("start").And.NotContain("end");
        message.Length.Should().BeLessThan(250);
    }

    [Test]
    [Description("Hidden content is never in a result")]
    public async Task Hidden_Content_Is_Not_In_A_Result_Test()
    {
        this.store.Add(Message(1, 10, this.forumA, "Hidden", "public introduction [hide-reply]secretingredient[/hide-reply] public end"));

        var (found, _) = await this.NewSearch().SearchPagedAsync(0, "introduction", 0, 10);

        found.Should().ContainSingle().Which.Message.Should().NotContain("secretingredient");
    }

    [Test]
    [Description("Results are ordered newest first and paged with a zero based page index")]
    public async Task Search_Paging_Test()
    {
        for (var i = 1; i <= 5; i++)
        {
            this.store.Add(Message(i, 100 + i, this.forumA, $"Topic {i}", "paged content"));
        }

        var (first, total) = await this.NewSearch().SearchPagedAsync(0, "paged", 0, 2);
        var (second, _) = await this.NewSearch().SearchPagedAsync(0, "paged", 1, 2);
        var (last, _) = await this.NewSearch().SearchPagedAsync(0, "paged", 2, 2);

        total.Should().Be(5);
        first.Select(r => r.MessageId).Should().Equal(5, 4);
        second.Select(r => r.MessageId).Should().Equal(3, 2);
        last.Select(r => r.MessageId).Should().Equal(1);
    }

    [Test]
    [Description("Grouped by topic each topic is one result (its latest matching post), counted and paged as one")]
    public async Task Search_Group_By_Topic_Test()
    {
        this.store.Add(Message(1, 100, this.forumA, "First topic", "grouped content"));
        this.store.Add(Message(2, 100, this.forumA, "First topic", "grouped content"));
        this.store.Add(Message(3, 101, this.forumA, "Second topic", "grouped content"));
        this.store.Add(Message(4, 100, this.forumA, "First topic", "grouped content"));

        var (posts, postsTotal) = await this.NewSearch().SearchPagedAsync(0, "grouped", 0, 10);

        postsTotal.Should().Be(4);
        posts.Select(r => r.MessageId).Should().Equal(4, 3, 2, 1);

        var (topics, topicsTotal) = await this.NewSearch().SearchPagedAsync(0, "grouped", 0, 10, groupByTopic: true);

        topicsTotal.Should().Be(2);
        topics.Select(r => r.MessageId).Should().Equal(4, 3);

        var (secondPage, _) = await this.NewSearch().SearchPagedAsync(0, "grouped", 1, 1, groupByTopic: true);

        secondPage.Select(r => r.MessageId).Should().Equal(3);
    }

    [Test]
    [Description("At most ReturnSearchMax results")]
    public async Task Search_Limit_Test()
    {
        this.board.BoardSettings.ReturnSearchMax = 2;

        for (var i = 1; i <= 3; i++)
        {
            this.store.Add(Message(i, 100 + i, this.forumA, $"Topic {i}", "limited content"));
        }

        var (results, total) = await this.NewSearch().SearchPagedAsync(0, "limited", 0, 10);

        total.Should().Be(2);
        results.Select(r => r.MessageId).Should().Equal(3, 2);
    }

    [TestCase("")]
    [TestCase("*")]
    [TestCase("?*")]
    [Description("A search of nothing (or only wildcards) does not ask the database")]
    public async Task Empty_Search_Test(string input)
    {
        (await this.NewSearch().SearchPagedAsync(0, input, 0, 10)).Item2.Should().Be(0);
        this.NewSearch().SearchSimilar(string.Empty, input).Should().BeEmpty();
        this.NewSearch().CountHits(input).Should().Be(0);

        this.store.Readable.Should().BeNull();
    }

    [Test]
    [Description("An error of the database is logged, the search has no results")]
    public async Task Search_Error_Is_Logged_Test()
    {
        this.store.Error = new NotSupportedException("no full-text search");

        (await this.NewSearch().SearchPagedAsync(0, "word", 0, 10)).Item1.Should().BeEmpty();
        this.NewSearch().SearchSimilar(string.Empty, "word", "Topic").Should().BeEmpty();

        this.logger.ReceivedWithAnyArgs(2).Log(default, default, default(object), default, default!);
    }

    [Test]
    [Description("The similar topics: the words of the title without the stop words, the topic shown left out")]
    public void Similar_Topics_Test()
    {
        this.store.Add(Message(1, 10, this.forumA, "Apples & pears", "text"));
        this.store.Add(Message(2, 11, this.forumB, "Apples", "text"));
        this.store.Add(Message(3, 7, this.forumA, "The apple of the eye", "text"));

        var similar = this.NewSearch().SearchSimilar("7", "The apples of the eye", "Topic");

        this.store.Words.Should().Equal("apples", "eye");
        this.store.ExcludedTopic.Should().Be(7);

        similar.Select(s => s.TopicId).Should().Equal(10, 11);
        similar[0].Topic.Should().Be("Apples &amp; pears");
        similar[0].TopicUrl.Should().Be(this.board.LinkBuilder.GetTopicLink(10, "Apples & pears"));
        similar[0].ForumName.Should().Be($"Forum {this.forumA}");

        this.store.Words = null;

        this.NewSearch().SearchSimilar("7", "The and of", "Topic").Should().BeEmpty();
        this.store.Words.Should().BeNull("only stop words: the database is not asked");
    }

    [Test]
    [Description("The number of posts with the words")]
    public void Count_Test()
    {
        this.store.Add(Message(1, 10, this.forumA, "Topic", "counted word"));
        this.store.Add(Message(2, 10, this.hiddenForum, "Topic", "counted"));

        this.NewSearch().CountHits("counted").Should().Be(2);
    }

    private static SearchMessage Message(int messageId, int topicId, int forumId, string topic, string text)
    {
        return new SearchMessage
               {
                   MessageId = messageId,
                   Message = text,
                   Flags = new MessageFlags { IsApproved = true }.BitValue,
                   Posted = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                   UserName = "Alice",
                   UserDisplayName = "Alice A.",
                   UserId = 1,
                   TopicId = topicId,
                   Topic = topic,
                   TopicTags = string.Empty,
                   ForumId = forumId,
                   ForumName = $"Forum {forumId}",
                   Description = string.Empty
               };
    }

    private DatabaseSearch NewSearch()
    {
        return new DatabaseSearch(this.board.Current.ServiceLocator);
    }

    /// <summary>
    /// The database in memory: all the words (whole words, any case) in the text or the subject, the readable forums,
    /// newest first.
    /// </summary>
    private sealed class MemoryStore : IFullTextSearchStore
    {
        public List<SearchMessage> Messages { get; } = [];

        public IReadOnlyCollection<int> Readable { get; set; }

        public IReadOnlyCollection<int> Moderated { get; set; }

        public IReadOnlyList<string> Words { get; set; }

        public int ExcludedTopic { get; set; }

        public Exception Error { get; set; }

        public void Add(SearchMessage message)
        {
            this.Messages.Add(message);
        }

        public Task<List<(int MessageId, int TopicId)>> FindMessagesAsync(
            string input,
            IReadOnlyCollection<int> readableForumIds,
            IReadOnlyCollection<int> moderatedForumIds,
            int limit)
        {
            this.Throw();

            this.Readable = readableForumIds;
            this.Moderated = moderatedForumIds;

            var words = Regex.Matches(input, @"\w+").Select(m => m.Value).ToList();

            return Task.FromResult<List<(int MessageId, int TopicId)>>(
                [.. this.Messages
                     .Where(m => readableForumIds.Contains(m.ForumId!.Value) &&
                                 (words.TrueForAll(w => Has(m.Message, w)) || words.TrueForAll(w => Has(m.Topic, w))))
                     .OrderByDescending(m => m.MessageId).Take(limit).Select(m => (m.MessageId, m.TopicId!.Value))]);
        }

        public List<(int MessageId, int TopicId)> FindSimilarTopics(
            IReadOnlyList<string> words,
            IReadOnlyCollection<int> readableForumIds,
            IReadOnlyCollection<int> moderatedForumIds,
            int excludeTopicId,
            int limit)
        {
            this.Throw();

            this.Words = words;
            this.ExcludedTopic = excludeTopicId;

            return [.. this.Messages
                       .Where(m => readableForumIds.Contains(m.ForumId!.Value) && m.TopicId != excludeTopicId &&
                                   words.Any(w => Has(m.Topic, w)))
                       .DistinctBy(m => m.TopicId).Take(limit).Select(m => (m.MessageId, m.TopicId!.Value))];
        }

        public int CountMessages(string input, int limit)
        {
            this.Throw();

            return Math.Min(limit, this.Messages.Count(m => Has(m.Message, input)));
        }

        public List<SearchMessage> GetSearchMessages(IReadOnlyCollection<int> messageIds)
        {
            return [.. this.Messages.Where(m => messageIds.Contains(m.MessageId))];
        }

        private static bool Has(string text, string word)
        {
            return Regex.IsMatch(text ?? string.Empty, $@"\b{Regex.Escape(word)}\b", RegexOptions.IgnoreCase);
        }

        private void Throw()
        {
            if (this.Error != null)
            {
                throw this.Error;
            }
        }
    }
}
