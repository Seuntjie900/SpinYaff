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

namespace YAF.Tests.Services.Admin;

using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Autofac;

using ServiceStack.OrmLite;

using YAF.Core.Services.Admin;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// <see cref="IWordListAdminService"/>, <see cref="ITagAdminService"/> and <see cref="IProfileDefinitionAdminService"/>:
/// the word lists, tags and custom profile fields of the board.
/// </summary>
[TestFixture]
public class WordListAdminServiceTests : ServiceTestBase
{
    private IWordListAdminService Words => this.Resolve<IWordListAdminService>();

    [Test]
    public async Task Spam_And_Replace_Words()
    {
        int spam, replace;

        using (var db = this.Database.Open())
        {
            spam = (int)db.Insert(new SpamWords { BoardID = TestDatabase.BoardId, SpamWord = "casino" }, true);
            db.Insert(new SpamWords { BoardID = TestDatabase.BoardId, SpamWord = "pills" });
            db.Insert(new SpamWords { BoardID = 2, SpamWord = "casino2" });
            replace = (int)db.Insert(new ReplaceWords { BoardID = TestDatabase.BoardId, BadWord = "bad", GoodWord = "good" }, true);
            db.Insert(new ReplaceWords { BoardID = 2, BadWord = "other", GoodWord = "word" });
        }

        var found = this.Words.GetSpamWordsPaged(this.Actors.Admin, "casi", 0, 10);

        found.Items.Should().ContainSingle().Which.ID.Should().Be(spam);
        found.TotalRows.Should().Be(1);
        this.Words.GetSpamWordsPaged(this.Actors.Admin, null, 0, 10).TotalRows.Should().Be(2);

        Encoding.UTF8.GetString(await this.Words.ExportSpamWordsAsync(this.Actors.Admin))
            .Should().Contain("<SpamWord>casino</SpamWord>").And.NotContain("casino2");
        Encoding.UTF8.GetString(await this.Words.ExportReplaceWordsAsync(this.Actors.Admin))
            .Should().Contain("<BadWord>bad</BadWord>").And.NotContain("other");

        (await this.Words.GetReplaceWordsAsync(this.Actors.Admin)).Should().ContainSingle();
        this.Words.GetReplaceWord(this.Actors.Admin, replace).GoodWord.Should().Be("good");

        await this.Words.DeleteSpamWordAsync(this.Actors.Admin, spam);
        await this.Words.DeleteReplaceWordAsync(this.Actors.Admin, replace);

        this.Words.GetSpamWord(this.Actors.Admin, spam).Should().BeNull();
        (await this.Words.GetReplaceWordsAsync(this.Actors.Admin)).Should().BeEmpty();
    }

    [Test]
    public async Task Tags_Of_The_Board()
    {
        var tags = this.Resolve<ITagAdminService>();
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);

        int news, other;

        using (var db = this.Database.Open())
        {
            news = (int)db.Insert(new Tag { BoardID = TestDatabase.BoardId, TagName = "news" }, true);
            db.Insert(new Tag { BoardID = TestDatabase.BoardId, TagName = "help" });
            other = (int)db.Insert(new Tag { BoardID = 2, TagName = "newsletter" }, true);
            db.Insert(new TopicTag { TagID = news, TopicID = topic });
        }

        var (list, usageCounts) = await tags.ListAsync(this.Actors.Admin, " new ", 0, 10);

        list.Items.Should().ContainSingle().Which.ID.Should().Be(news);
        list.TotalRows.Should().Be(1);
        usageCounts[news].Should().Be(1);

        (await tags.DeleteAsync(this.Actors.Admin, other)).Should().BeFalse();
        (await tags.DeleteAsync(this.Actors.Admin, news)).Should().BeTrue();

        using (var db = this.Database.Open())
        {
            db.Exists<TopicTag>(t => t.TagID == news).Should().BeFalse();
        }

        (await tags.ListAsync(this.Actors.Admin, null, 0, 10)).Tags.TotalRows.Should().Be(1);
    }

    [Test]
    public async Task Custom_Profile_Fields_Of_The_Board()
    {
        var definitions = this.Resolve<IProfileDefinitionAdminService>();

        int city, other;

        using (var db = this.Database.Open())
        {
            city = (int)db.Insert(
                new ProfileDefinition { BoardID = TestDatabase.BoardId, Name = "City", DataType = "Text", Length = 50, DefaultValue = string.Empty },
                true);
            other = (int)db.Insert(
                new ProfileDefinition { BoardID = 2, Name = "Other", DataType = "Text", Length = 50, DefaultValue = string.Empty },
                true);
            db.Insert(new ProfileCustom { ProfileDefinitionID = city, UserID = this.Actors.MemberId, Value = "Berlin" });
        }

        var (list, usageCounts) = await definitions.ListAsync(this.Actors.Admin);

        list.Select(d => d.ID).Should().Equal(city);
        usageCounts[city].Should().Be(1);
        definitions.Get(this.Actors.Admin, other).Should().BeNull();

        (await definitions.DeleteAsync(this.Actors.Admin, other)).Should().BeFalse();
        (await definitions.DeleteAsync(this.Actors.Admin, city)).Should().BeTrue();

        using var db2 = this.Database.Open();

        db2.Exists<ProfileCustom>(c => c.ProfileDefinitionID == city).Should().BeFalse();
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<WordListAdminService>().As<IWordListAdminService>().InstancePerLifetimeScope();
        builder.RegisterType<TagAdminService>().As<ITagAdminService>().InstancePerLifetimeScope();
        builder.RegisterType<ProfileDefinitionAdminService>().As<IProfileDefinitionAdminService>().InstancePerLifetimeScope();
    }
}
