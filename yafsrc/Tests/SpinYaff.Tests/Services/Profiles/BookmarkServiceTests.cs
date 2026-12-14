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

namespace SpinYaff.Tests.Services.Profiles;

using System;
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// The bookmarked posts of the members (upstream YAF.NET 25432c704c, BookmarkRepositoryTests).
/// </summary>
[TestFixture]
public class BookmarkServiceTests : ServiceTestBase
{
    private int topic;

    private int first;

    private int second;

    private IBookmarkService Bookmarks => this.Resolve<IBookmarkService>();

    [SetUp]
    public void SetUpBookmarks()
    {
        this.topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);
        this.first = this.Database.AddMessage(this.topic, this.Actors.ModeratorId, "first post");
        this.second = this.Database.AddMessage(this.topic, this.Actors.ModeratorId, "second post");
    }

    [Test]
    [Description("The button adds a bookmark, a second click removes it; other members have their own")]
    public async Task Toggle_Adds_And_Removes_Test()
    {
        (await this.Bookmarks.ToggleAsync(this.Actors.Member, this.first)).Should().BeTrue();
        (await this.Bookmarks.ToggleAsync(this.Actors.Moderator, this.first)).Should().BeTrue();

        this.Bookmarks.GetTopicBookmarks(this.Actors.Member, this.topic).Should().BeEquivalentTo([this.first]);

        (await this.Bookmarks.ToggleAsync(this.Actors.Member, this.first)).Should().BeFalse();

        this.Bookmarks.GetTopicBookmarks(this.Actors.Member, this.topic).Should().BeEmpty();
        this.Bookmarks.GetTopicBookmarks(this.Actors.Moderator, this.topic).Should().BeEquivalentTo([this.first]);
    }

    [Test]
    [Description("Guests have no bookmarks, a post the member can't read is not bookmarked")]
    public async Task Guest_And_Unreadable_Post_Test()
    {
        (await this.Bookmarks.ToggleAsync(this.Actors.Guest, this.first)).Should().BeNull();

        var hiddenForum = this.Database.AddForum("Hidden");
        var hiddenTopic = this.Database.AddTopic(hiddenForum, this.Actors.ModeratorId);
        var hiddenPost = this.Database.AddMessage(hiddenTopic, this.Actors.ModeratorId);

        (await this.Bookmarks.ToggleAsync(this.Actors.Member, hiddenPost)).Should().BeNull();
        (await this.Bookmarks.ToggleAsync(this.Actors.Member, 999999)).Should().BeNull();
    }

    [Test]
    [Description("The list has the newest bookmark first with the topic, forum and author; the note is saved and cut")]
    public async Task List_And_Note_Test()
    {
        await this.Bookmarks.ToggleAsync(this.Actors.Member, this.first);
        await this.Bookmarks.ToggleAsync(this.Actors.Member, this.second);

        await this.Resolve<IRepository<Bookmark>>().UpdateOnlyAsync(
            () => new Bookmark { Created = DateTime.UtcNow.AddHours(-1) },
            b => b.MessageID == this.first);

        var list = await this.Bookmarks.GetOwnBookmarksAsync(this.Actors.Member);

        list.Select(b => b.Message.ID).Should().Equal(this.second, this.first);
        list.Should().OnlyContain(b => b.Topic.ID == this.topic && b.Forum.ID == this.Actors.ForumId && b.Author.ID == this.Actors.ModeratorId);

        await this.Bookmarks.SetNoteAsync(this.Actors.Member, list[0].Bookmark.ID, $"  {new string('n', 300)}  ");
        await this.Bookmarks.SetNoteAsync(this.Actors.Moderator, list[1].Bookmark.ID, "not my bookmark");

        list = await this.Bookmarks.GetOwnBookmarksAsync(this.Actors.Member);

        list[0].Bookmark.Note.Should().HaveLength(255);
        list[1].Bookmark.Note.Should().BeNull();
    }

    [Test]
    [Description("A member removes only an own bookmark")]
    public async Task Delete_Own_Bookmark_Only_Test()
    {
        await this.Bookmarks.ToggleAsync(this.Actors.Member, this.first);

        var bookmark = (await this.Bookmarks.GetOwnBookmarksAsync(this.Actors.Member)).Single().Bookmark;

        (await this.Bookmarks.DeleteOwnAsync(this.Actors.Moderator, bookmark.ID)).Should().BeFalse();
        (await this.Bookmarks.DeleteOwnAsync(this.Actors.Member, bookmark.ID)).Should().BeTrue();
        (await this.Bookmarks.GetOwnBookmarksAsync(this.Actors.Member)).Should().BeEmpty();
    }

    [Test]
    [Description("Erasing a topic removes the bookmarks of its posts")]
    public async Task Erase_Topic_Deletes_Bookmarks_Test()
    {
        await this.Bookmarks.ToggleAsync(this.Actors.Member, this.first);

        await this.Resolve<IRepository<Topic>>().DeleteAsync(this.Actors.ForumId, this.topic, true);

        (await this.Resolve<IRepository<Bookmark>>().GetAsync(b => b.UserID == this.Actors.MemberId)).Should().BeEmpty();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context
    }
}
