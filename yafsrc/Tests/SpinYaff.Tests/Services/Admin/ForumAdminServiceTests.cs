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

namespace SpinYaff.Tests.Services.Admin;

using System.Linq;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// <see cref="ICategoryAdminService"/> and <see cref="IForumAdminService"/>: the categories and forums of the board.
/// </summary>
[TestFixture]
public class ForumAdminServiceTests : ServiceTestBase
{
    private ICategoryAdminService Categories => this.Resolve<ICategoryAdminService>();

    private IForumAdminService Forums => this.Resolve<IForumAdminService>();

    [Test]
    public async Task Categories_Of_The_Board()
    {
        var sortOrder = this.Categories.GetNextSortOrder(this.Actors.Admin);

        (await this.Categories.SaveAsync(this.Actors.Admin, new SaveCategoryCommand(null, "News", null, (short)sortOrder, true)))
            .Succeeded.Should().BeTrue();
        (await this.Categories.SaveAsync(this.Actors.Admin, new SaveCategoryCommand(null, "News", null, 1, true))).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_EDITCATEGORY", Tag = "MSG_CATEGORY_EXISTS" });

        var news = this.Categories.List(this.Actors.Admin).Single(c => c.Name == "News");

        news.SortOrder.Should().Be((short)sortOrder);
        this.Categories.GetNextSortOrder(this.Actors.Admin).Should().Be(sortOrder + 1);

        // the order of all categories of the board only
        var all = this.Categories.List(this.Actors.Admin).Select(c => c.ID).Reverse().ToList();

        (await this.Categories.SaveOrderAsync(this.Actors.Admin, all.Skip(1).ToList())).Should().BeFalse();
        (await this.Categories.SaveOrderAsync(this.Actors.Admin, all)).Should().BeTrue();
        this.Categories.List(this.Actors.Admin).First().ID.Should().Be(all[0]);

        int otherBoard;

        using (var db = this.Database.Open())
        {
            otherBoard = (int)db.Insert(new Category { BoardID = 2, Name = "Other", SortOrder = 1, Flags = 1 }, true);
        }

        this.Categories.IsBoardCategory(this.Actors.Admin, otherBoard).Should().BeFalse();
        (await this.Categories.DeleteAsync(this.Actors.Admin, otherBoard)).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Categories.DeleteAsync(this.Actors.Admin, news.ID)).Value.Should().Be("News");
        this.Categories.IsBoardCategory(this.Actors.Admin, news.ID).Should().BeFalse();
    }

    [Test]
    public async Task Save_A_Forum_With_The_Access_Of_The_Roles()
    {
        var categoryId = this.Database.AddCategory("Forums");
        var access = this.Forums.GetAccess(this.Actors.Admin, null, null);

        // a new forum gets all roles of the board
        access.Should().NotBeEmpty();

        (await this.Forums.SaveAsync(this.Actors.Admin, Command(null, 0, "New"))).Error.Should()
            .BeEquivalentTo(new { Page = "ADMIN_EDITFORUM", Tag = "MSG_CATEGORY" });

        var saved = await this.Forums.SaveAsync(this.Actors.Admin, Command(null, categoryId, " News ") with { Access = access });

        saved.Succeeded.Should().BeTrue();
        this.Forums.Get(this.Actors.Admin, saved.Value).Name.Should().Be("News");
        this.Forums.GetAccess(this.Actors.Admin, saved.Value, null).Select(a => a.GroupID).Should()
            .BeEquivalentTo(access.Select(a => a.GroupID));

        (await this.Forums.SaveAsync(this.Actors.Admin, Command(null, categoryId, "News"))).Error.Tag.Should()
            .Be("MSG_FORUMNAME_EXISTS");
        (await this.Forums.SaveAsync(this.Actors.Admin, Command(saved.Value, categoryId, "News") with { ParentId = saved.Value }))
            .Error.Tag.Should().Be("MSG_PARENT_SELF");

        var sub = (await this.Forums.SaveAsync(
                       this.Actors.Admin,
                       Command(null, categoryId, "Sub") with { ParentId = saved.Value })).Value;

        (await this.Forums.SaveAsync(this.Actors.Admin, Command(saved.Value, categoryId, "News") with { ParentId = sub }))
            .Error.Tag.Should().Be("MSG_CHILD_PARENT");
        this.Forums.GetSubForumCount(this.Actors.Admin, saved.Value).Should().Be(1);

        // the forums of one level only
        (await this.Forums.SaveOrderAsync(this.Actors.Admin, [sub, saved.Value])).Should().BeFalse();
        (await this.Forums.SaveOrderAsync(this.Actors.Admin, [saved.Value])).Should().BeTrue();
    }

    [Test]
    public async Task A_Forum_Is_Deleted_Only_With_Its_Name_Or_To_A_Forum_Of_The_Board()
    {
        var forumId = this.Database.AddForum("Old");

        int otherBoardForum;

        using (var db = this.Database.Open())
        {
            var category = (int)db.Insert(new Category { BoardID = 2, Name = "Other", SortOrder = 1, Flags = 1 }, true);
            otherBoardForum = (int)db.Insert(new Forum { CategoryID = category, Name = "Other", Description = "x", SortOrder = 1 }, true);
        }

        this.Forums.IsBoardForum(this.Actors.Admin, otherBoardForum).Should().BeFalse();

        (await this.Forums.DeleteAsync(this.Actors.Admin, otherBoardForum, false, 0, "Other")).Failure.Should()
            .Be(ServiceFailure.NotFound);
        (await this.Forums.DeleteAsync(this.Actors.Admin, forumId, true, otherBoardForum, null)).Error.Should()
            .BeEquivalentTo(new { Page = "ADMIN_DELETEFORUM", Tag = "NEW_FORUM_HELP" });

        var mismatch = await this.Forums.DeleteAsync(this.Actors.Admin, forumId, false, 0, "Ol");

        mismatch.Error.Tag.Should().Be("NAME_MISMATCH");
        mismatch.Severity.Should().Be(MessageTypes.danger);
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<CategoryAdminService>().As<ICategoryAdminService>().InstancePerLifetimeScope();
        builder.RegisterType<ForumAdminService>().As<IForumAdminService>().InstancePerLifetimeScope();
    }

    private static SaveForumCommand Command(int? id, int categoryId, string name)
    {
        return new SaveForumCommand(
            id,
            false,
            categoryId,
            null,
            name,
            "Description",
            1,
            false,
            false,
            false,
            false,
            null,
            false,
            null,
            null,
            null,
            null,
            []);
    }
}
