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

using ServiceStack.OrmLite;

using YAF.Core.Extensions;
using YAF.Data.EF.Infrastructure;
using YAF.Tests.EfParity.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Models;

/// <summary>
/// 50-06: every generic operation (<c>IEntityStore</c>, <c>IKeyedEntityStore</c>) gives the same result, rows and
/// repository events with the EF stores as with the OrmLite stores.
/// </summary>
[TestFixture]
[NonParallelizable]
public class GenericStoreParityTests
{
    private ParityForum parity;

    private int albumId;

    private int imageId;

    private static int BoardId => 1;

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.parity = await ParityForum.CreateAsync(
            "yaf_generic",
            locator =>
            {
                var tags = locator.GetRepository<Tag>();

                foreach (var name in new[] { "alpha", "beta", "gamma", "delta", "epsilon" })
                {
                    tags.Insert(new Tag { BoardID = BoardId, TagName = name });
                }

                var bans = locator.GetRepository<BannedIP>();

                bans.Insert(new BannedIP { BoardID = BoardId, Mask = "10.0.0.1", Since = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), Reason = "spam" });
                bans.Insert(new BannedIP { BoardID = BoardId, Mask = "10.0.0.2", Since = new DateTime(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc), Reason = null });

                var admin = locator.GetRepository<User>().GetSingle(u => u.Name == ForumApplication.AdminName);

                this.albumId = locator.GetRepository<UserAlbum>().Insert(
                    new UserAlbum { UserID = admin.ID, Title = "Holidays", Updated = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc) });
                this.imageId = locator.GetRepository<UserAlbumImage>().Insert(
                    new UserAlbumImage
                    {
                        AlbumID = this.albumId,
                        Caption = "Beach",
                        FileName = "beach.jpg",
                        Bytes = 1234,
                        ContentType = "image/jpeg",
                        Uploaded = new DateTime(2026, 3, 4, 5, 6, 8, DateTimeKind.Utc)
                    });

                return Task.CompletedTask;
            });
    }

    [OneTimeTearDown]
    public async Task DisposeAsync()
    {
        if (this.parity != null)
        {
            await this.parity.DisposeAsync();
        }
    }

    [Test]
    public async Task Reads()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().Get(t => t.TagName.StartsWith("e") || t.TagName == "beta"))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetAsync(t => Sql.In(t.TagName, new[] { "alpha", "gamma" })))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetAsync(t => Sql.In(t.ID, new List<int> { 2, 4, 99 })))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetSingle(t => t.TagName == "gamma"))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetSingleAsync(t => t.TagName == "none"))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetAll().OrderBy(t => t.ID).ToList())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().GetAllAsync())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().Count(t => t.TagName.Contains('a')))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().CountAsync(t => t.BoardID == BoardId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().Exists(t => t.TagName == "delta"))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().ExistsAsync(t => t.TagName == "zeta"))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetByIds(new[] { 1, 3, 5 }).OrderBy(t => t.ID).ToList())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetByBoardId().OrderBy(t => t.ID).ToList())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().GetByBoardIdAsync())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetPaged(t => t.BoardID == BoardId, 1, 2))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetPagedAsync(t => t.BoardID == BoardId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetById(3))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().GetByIdAsync(42))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbumImage>().GetById(this.imageId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbumImage>().GetByIdAsync(this.imageId, true))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().TableExists())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbum>().TableExistsAsync())).ShouldBeTheSame();
    }

    /// <summary>
    /// OrmLite compares with SQL null semantics: <c>Reason != "spam"</c> leaves out the ban without a reason. A null
    /// value is <c>IS NULL</c>/<c>IS NOT NULL</c> (<see cref="OrmLiteNullSemanticsInterceptor"/>).
    /// </summary>
    [Test]
    public async Task Null_Semantics()
    {
        string none = null;
        var spam = "spam";

        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().GetAsync(b => b.Reason != "spam"))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().GetAsync(b => b.Reason != spam))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().GetAsync(b => !(b.Reason == spam)))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().GetAsync(b => b.Reason != none))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().GetAsync(b => b.Reason == none))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().GetAsync(b => b.Reason != null))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().CountAsync(b => b.Reason != b.Mask))).ShouldBeTheSame();

        var rows = await this.parity.RunAsync(l => l.GetRepository<BannedIP>().GetAsync(b => b.Reason != "spam"));

        rows.OrmLite.Result.Should().BeEmpty("OrmLite leaves out the null reason");
    }

    [Test]
    public async Task Inserts()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().Insert(new Tag { BoardID = BoardId, TagName = "zeta" }), "Tag"))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 var tag = new Tag { BoardID = BoardId, TagName = "eta" };
                 var id = await l.GetRepository<Tag>().InsertAsync(tag);

                 return (id, tag.ID);
             },
             "Tag")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().Insert(new Tag { BoardID = BoardId, TagName = "theta" }, false), "Tag"))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<Tag>().BulkInsert([new Tag { BoardID = BoardId, TagName = "iota" }, new Tag { BoardID = BoardId, TagName = "kappa" }]);

                 return true;
             },
             "Tag")).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<BannedIP>().BulkInsertAsync(
                     [new BannedIP { BoardID = BoardId, Mask = "10.0.0.3", Since = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc) }]);

                 return true;
             },
             "BannedIP")).ShouldBeTheSame();

        // a column with a default value (Flags: 1) gets the value of the entity, also the default of its type
        (await this.parity.RunAsync(
             l => l.GetRepository<Category>().Insert(new Category { BoardID = BoardId, Name = "No flags", SortOrder = 3, Flags = 0 }),
             "Category")).ShouldBeTheSame();

        // a reference is not written (OrmLite does not write references)
        (await this.parity.RunAsync(
             l => l.GetRepository<UserAlbumImage>().Insert(
                 new UserAlbumImage
                 {
                     AlbumID = this.albumId,
                     FileName = "new.png",
                     Uploaded = new DateTime(2026, 6, 7, 8, 9, 10, DateTimeKind.Utc),
                     UserAlbum = new UserAlbum { ID = this.albumId, Title = "changed", Updated = DateTime.UtcNow }
                 }),
             "UserAlbumImage",
             "UserAlbum")).ShouldBeTheSame();
    }

    [Test]
    public async Task Updates()
    {
        (await this.parity.RunAsync(
             l =>
             {
                 var tag = l.GetRepository<Tag>().GetById(2);
                 tag.TagName = "BETA";

                 return l.GetRepository<Tag>().Update(tag);
             },
             "Tag")).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l => l.GetRepository<BannedIP>().UpdateAsync(
                 new BannedIP { ID = 1, BoardID = BoardId, Mask = "10.0.0.9", Since = new DateTime(2026, 7, 8, 9, 10, 11, DateTimeKind.Utc) }),
             "BannedIP")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().Update(new Tag { ID = 77, BoardID = BoardId, TagName = "missing" }), "Tag"))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(
             l => l.GetRepository<BannedIP>().UpdateOnly(() => new BannedIP { Reason = "updated", UserID = null }, b => b.Mask.StartsWith("10.")),
             "BannedIP")).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l => l.GetRepository<Tag>().UpdateOnlyAsync(() => new Tag { TagName = "all" }),
             "Tag")).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l => l.GetRepository<User>().UpdateAdd(() => new User { NumPosts = 3, Points = -2 }, u => u.Name == ForumApplication.AdminName),
             "User")).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l => l.GetRepository<UserAlbumImage>().UpdateAddAsync(() => new UserAlbumImage { Downloads = 1, Caption = "seen" }),
             "UserAlbumImage")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().UpsertAsync(new Tag { ID = 4, BoardID = BoardId, TagName = "DELTA" }), "Tag"))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().UpsertAsync(new Tag { BoardID = BoardId, TagName = "lambda" }), "Tag"))
            .ShouldBeTheSame();
    }

    [Test]
    public async Task Upserts()
    {
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<Registry>().Upsert(
                     new Registry { BoardID = BoardId, Name = "parity", Value = "1" },
                     r => r.Name == "parity" && r.BoardID == BoardId);
                 l.GetRepository<Registry>().Upsert(
                     new Registry { BoardID = BoardId, Name = "parity", Value = "2" },
                     r => r.Name == "parity" && r.BoardID == BoardId);
                 l.GetRepository<Registry>().Upsert(
                     new Registry { BoardID = null, Name = "version", Value = "0" },
                     r => r.Name == "version" && r.BoardID == null);

                 return true;
             },
             "Registry")).ShouldBeTheSame();
    }

    [Test]
    public async Task Deletes()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().Delete(t => t.TagName.EndsWith("a")), "Tag")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().DeleteAsync(t => t.TagName == "none"), "Tag")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<BannedIP>().DeleteAll(), "BannedIP")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().DeleteById(5), "Tag")).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Tag>().DeleteByIdAsync(55), "Tag")).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<Tag>().DeleteByIdsAsync([1, 2, 99]);

                 return true;
             },
             "Tag")).ShouldBeTheSame();
    }
}
