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

namespace YAF.Tests.EfParity;

using Autofac;

using YAF.Core.Context;
using YAF.Core.Data;
using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Data.EF.Infrastructure;
using YAF.Data.EF.Stores;
using YAF.Tests.EfParity.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data.Stores;
using YAF.Types.Models;

/// <summary>
/// 50-11: the full-text search of PostgreSQL (the migration <c>FullTextSearch</c> and <see cref="EfFullTextSearchStore"/>)
/// on a forum installed on the EF engine. The results are compared as sets of posts, as the Lucene search finds
/// them: the readable forums, deleted and unapproved posts only for moderators, no deleted topics, no hidden content.
/// </summary>
[TestFixture]
[NonParallelizable]
public class FullTextSearchTests
{
    private static readonly DateTime Now = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    private string database;

    private ForumApplication forum;

    private IFullTextSearchStore store;

    private int forumA;

    private int forumB;

    private int fruitTopic;

    private int bananaTopic;

    private int deletedTopic;

    private int pieTopic;

    private int quickFox;

    private int lazyDog;

    private int unapproved;

    private int deleted;

    private int otherForum;

    private int inDeletedTopic;

    private int cinnamon;

    private int[] All => [this.forumA, this.forumB];

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        DatabaseServer.RequirePostgreSql("the database full-text search of 50-11 has only a PostgreSQL migration");

        this.database = DatabaseServer.Current.CreateDatabase("yaf_fts");

        var selector = new ParityForum.ParityEngineSelector { Engine = DataEngines.EF };

        this.forum = await ForumApplication.InstallAsync(
            this.database,
            builder => builder.RegisterInstance(selector).As<IDataEngineSelector>());

        var locator = BoardContext.Current;

        var admin = ParitySeed.Admin(locator).ID;

        var first = locator.GetRepository<Forum>().GetAll().OrderBy(f => f.ID).First();

        this.forumA = first.ID;
        this.forumB = locator.GetRepository<Forum>().Insert(
            new Forum { CategoryID = first.CategoryID, Name = "Other forum", SortOrder = 2, Flags = 0 });

        var topics = locator.GetRepository<Topic>();

        this.fruitTopic = topics.Insert(NewTopic(this.forumA, admin, "Apples and pears"));
        this.bananaTopic = topics.Insert(NewTopic(this.forumB, admin, "Bananas"));
        this.deletedTopic = topics.Insert(NewTopic(this.forumA, admin, "Apples deleted", flags: 8));
        this.pieTopic = topics.Insert(NewTopic(this.forumA, admin, "Apple pie recipe"));

        var messages = locator.GetRepository<Message>();

        this.quickFox = messages.Insert(NewPost(this.fruitTopic, admin, "The quick brown fox jumps", 16, 1));
        this.lazyDog = messages.Insert(
            NewPost(this.fruitTopic, admin, "A lazy dog sleeps [hide]secretword[/hide] in the [HIDE-THANKS=2]othersecret[/hide-thanks] sun", 16, 2));
        this.unapproved = messages.Insert(NewPost(this.fruitTopic, admin, "A brown bear, not approved yet", 0, 3));
        this.deleted = messages.Insert(NewPost(this.fruitTopic, admin, "A brown cow, deleted", 16 | 8, 4));
        this.otherForum = messages.Insert(NewPost(this.bananaTopic, admin, "Brown fox in the other forum", 16, 5));
        this.inDeletedTopic = messages.Insert(NewPost(this.deletedTopic, admin, "Brown leaves of a deleted topic", 16, 6));
        this.cinnamon = messages.Insert(NewPost(this.pieTopic, admin, "Baking with cinnamon", 16, 7));

        var tag = locator.GetRepository<Tag>().Insert(new Tag { BoardID = 1, TagName = "fruit" });
        locator.GetRepository<TopicTag>().Insert(new TopicTag { TopicID = this.fruitTopic, TagID = tag });

        this.store = new EfFullTextSearchStore(locator.Get<IYafDbContextFactory>());
    }

    [OneTimeTearDown]
    public async Task DropAsync()
    {
        if (this.forum != null)
        {
            await this.forum.DisposeAsync();
        }

        DatabaseServer.Current.ClearPools();
        DatabaseServer.Current.DropDatabase(this.database);
    }

    [Test]
    public async Task A_Word_Finds_The_Visible_Posts_Of_The_Readable_Forums()
    {
        (await this.FindAsync("brown", this.All)).Should().BeEquivalentTo([this.quickFox, this.otherForum]);
        (await this.FindAsync("brown", [this.forumA])).Should().BeEquivalentTo([this.quickFox]);
        (await this.FindAsync("BROWN", [this.forumB])).Should().BeEquivalentTo([this.otherForum]);
        (await this.FindAsync("brown", [])).Should().BeEmpty();
    }

    [Test]
    public async Task Moderators_Find_The_Deleted_And_Unapproved_Posts_Of_Their_Forums_But_No_Deleted_Topic()
    {
        (await this.FindAsync("brown", this.All, [this.forumA])).Should()
            .BeEquivalentTo([this.quickFox, this.unapproved, this.deleted, this.otherForum]);
    }

    [Test]
    public async Task All_Words_Phrases_Exclusions_And_Or()
    {
        (await this.FindAsync("quick fox", this.All)).Should().BeEquivalentTo([this.quickFox]);
        (await this.FindAsync("quick dog", this.All)).Should().BeEmpty();
        (await this.FindAsync("\"quick brown\"", this.All)).Should().BeEquivalentTo([this.quickFox]);
        (await this.FindAsync("\"brown quick\"", this.All)).Should().BeEmpty();
        (await this.FindAsync("brown -quick", this.All)).Should().BeEquivalentTo([this.otherForum]);
        (await this.FindAsync("cinnamon or lazy", this.All)).Should().BeEquivalentTo([this.cinnamon, this.lazyDog]);
    }

    [Test]
    public async Task The_Subject_Of_The_Topic_Is_Searched()
    {
        (await this.FindAsync("pears", this.All)).Should().BeEquivalentTo([this.quickFox, this.lazyDog]);
        (await this.FindAsync("pears", this.All, [this.forumA])).Should()
            .BeEquivalentTo([this.quickFox, this.lazyDog, this.unapproved, this.deleted]);
    }

    [Test]
    public async Task Hidden_Content_Is_Not_Found()
    {
        (await this.FindAsync("secretword", this.All, this.All)).Should().BeEmpty();
        (await this.FindAsync("othersecret", this.All, this.All)).Should().BeEmpty();
        (await this.FindAsync("sun", this.All)).Should().BeEquivalentTo([this.lazyDog]);
    }

    [Test]
    public async Task The_Newest_Posts_Come_First_Up_To_The_Limit()
    {
        var hits = await this.store.FindMessagesAsync("brown or pears", this.All, [], 2);

        hits.Should().Equal((this.otherForum, this.bananaTopic), (this.lazyDog, this.fruitTopic));
    }

    [Test]
    public void Similar_Topics_Have_One_Of_The_Words_In_Their_Subject()
    {
        var similar = this.store.FindSimilarTopics(["apples", "bananas"], this.All, [], 0, 10);

        similar.Select(s => s.TopicId).Should().BeEquivalentTo([this.fruitTopic, this.bananaTopic]);
        similar.Should().Contain((this.quickFox, this.fruitTopic), "the first visible post of the topic");

        this.store.FindSimilarTopics(["apples", "bananas"], this.All, [], this.fruitTopic, 10).Select(s => s.TopicId)
            .Should().Equal(this.bananaTopic);
        this.store.FindSimilarTopics(["pie", "o'brien"], [this.forumA], [], 0, 10).Select(s => s.TopicId)
            .Should().Equal(this.pieTopic);
        this.store.FindSimilarTopics(["apple"], this.All, [], 0, 10).Select(s => s.TopicId)
            .Should().Equal([this.pieTopic], "no stemming: apple is not apples");
    }

    [Test]
    public void The_Count_Is_Of_Every_Post_With_The_Word()
    {
        this.store.CountMessages("brown", 1000).Should().Be(5);
        this.store.CountMessages("brown", 2).Should().Be(2);
        this.store.CountMessages("nothing", 1000).Should().Be(0);
    }

    [Test]
    public void The_Posts_Of_The_Results_Are_Read_Like_The_Index_Feed()
    {
        var messages = this.store.GetSearchMessages([this.quickFox, this.otherForum]);

        messages.Select(m => m.MessageId).Should().BeEquivalentTo([this.quickFox, this.otherForum]);

        var fox = messages.Single(m => m.MessageId == this.quickFox);

        fox.Message.Should().Be("The quick brown fox jumps");
        fox.Topic.Should().Be("Apples and pears");
        fox.TopicId.Should().Be(this.fruitTopic);
        fox.ForumId.Should().Be(this.forumA);
        fox.TopicTags.Should().Be("fruit");
        fox.UserName.Should().Be(ForumApplication.AdminName);
        fox.Posted.Should().Be("2026-12-04T12:01:00Z");

        messages.Single(m => m.MessageId == this.otherForum).TopicTags.Should().BeNull();
    }

    private static Topic NewTopic(int forumId, int userId, string subject, int flags = 0)
    {
        return new Topic { ForumID = forumId, UserID = userId, Posted = Now, TopicName = subject, Flags = flags, NumPosts = 1 };
    }

    private static Message NewPost(int topicId, int userId, string text, int flags, int minutes)
    {
        return new Message
               {
                   TopicID = topicId,
                   UserID = userId,
                   Posted = Now.AddMinutes(minutes),
                   IP = "127.0.0.1",
                   Flags = flags,
                   Position = minutes,
                   MessageText = text
               };
    }

    private async Task<List<int>> FindAsync(string input, int[] readable, int[] moderated = null)
    {
        return [.. (await this.store.FindMessagesAsync(input, readable, moderated ?? [], 1000)).Select(h => h.MessageId)];
    }
}
