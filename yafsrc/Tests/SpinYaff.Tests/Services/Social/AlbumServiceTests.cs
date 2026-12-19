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

namespace SpinYaff.Tests.Services.Social;

using System.Collections.Generic;
using System.IO;
using System.Linq.Expressions;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

using NSubstitute;


using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The album methods of <see cref="IAlbum"/> (the Album, Albums and EditAlbumImages pages).
/// </summary>
[TestFixture]
public class AlbumServiceTests : ServiceTestBase
{
    private string webRoot;

    private IAlbum Albums => this.Resolve<IAlbum>();

    private string UploadFolder => Path.Combine(this.webRoot, this.Resolve<BoardFolders>().Uploads);

    [SetUp]
    public void SetUp()
    {
        this.Board.BoardSettings.EnableAlbum = true;
        this.Board.BoardSettings.AlbumImagesSizeMax = 0;

        // one album with two images
        using var db = this.Database.Open();

        db.UpdateOnly(() => new Rank { UsrAlbums = 1, UsrAlbumImages = 2 }, r => r.ID == TestDatabase.RankId);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(this.webRoot))
        {
            Directory.Delete(this.webRoot, true);
        }
    }

    [Test]
    public async Task Upload_Creates_An_Album_And_Keeps_The_Limits()
    {
        var (albumId, result) = await this.Albums.UploadImagesAsync(
            this.Actors.Member,
            null,
            "<My> album",
            [Image("image.jpg"), Image("image.jpg")]);

        result.Succeeded.Should().BeTrue();
        albumId.Should().NotBeNull();

        var album = this.Albums.GetOwnAlbum(this.Actors.Member, albumId.Value);

        // stored html encoded, the second image with the same name gets a number
        album.Value.Album.Title.Should().Be("&lt;My&gt; album");
        album.Value.Images.Select(i => i.FileName).Should().BeEquivalentTo("image.jpg", "image (2).jpg");
        File.Exists(Path.Combine(this.UploadFolder, $"{this.Actors.MemberId}.{albumId}.image (2).jpg.yafalbum")).Should().BeTrue();

        this.Board.Events.OfType<UpdateUserEvent>().Should().Contain(e => e.UserId == this.Actors.MemberId);

        // the album is full
        var (sameAlbum, full) = await this.Albums.UploadImagesAsync(this.Actors.Member, albumId, null, [Image("more.png")]);

        sameAlbum.Should().Be(albumId);
        full.Error.Tag.Should().Be("IMAGES_COUNT_LIMIT");

        // no second album
        var (noAlbum, limit) = await this.Albums.UploadImagesAsync(this.Actors.Member, null, "Second", [Image("a.png")]);

        noAlbum.Should().BeNull();
        limit.Error.Tag.Should().Be("ALBUMS_COUNT_LIMIT");

        var limits = await this.Albums.GetLimitsAsync(this.Actors.Member);

        limits.Should().Be(new AlbumLimits(1, 2, 1));
    }

    [Test]
    public async Task Only_Images_Are_Uploaded()
    {
        var (_, none) = await this.Albums.UploadImagesAsync(this.Actors.Member, null, "Album", []);
        none.Error.Tag.Should().Be("NO_FILE");

        var (_, script) = await this.Albums.UploadImagesAsync(this.Actors.Member, null, "Album", [Image("evil.exe")]);
        script.Error.Tag.Should().Be("FILEERROR");

        // a text file is refused with a message
        var (_, text) = await this.Albums.UploadImagesAsync(
            this.Actors.Member,
            null,
            "Album",
            [Image("notes.png", "text/plain")]);

        text.Succeeded.Should().BeFalse();
        text.Error.Tag.Should().Be("INVALID_FILE");

        this.CountRows<UserAlbum>(_ => true).Should().Be(0);
        this.Board.Events.OfType<UpdateUserEvent>().Should().BeEmpty();
    }

    [Test]
    public async Task Only_The_Owner_Changes_An_Album()
    {
        var albumId = this.AddAlbum(this.Actors.MemberId, "Holiday", out var imageId);
        var otherAlbumId = this.AddAlbum(this.Actors.ModeratorId, "Other", out var otherImageId);

        this.Albums.IsOwnAlbum(this.Actors.Member, albumId).Should().BeTrue();
        this.Albums.IsOwnAlbum(this.Actors.Moderator, albumId).Should().BeFalse();
        this.Albums.GetOwnAlbum(this.Actors.Moderator, albumId).Should().BeNull();

        this.Albums.SetCover(this.Actors.Moderator, albumId, imageId).Failure.Should().Be(ServiceFailure.AccessDenied);
        this.Albums.UpdateTitle(this.Actors.Moderator, albumId, "Mine").Failure.Should().Be(ServiceFailure.AccessDenied);

        var (_, upload) = await this.Albums.UploadImagesAsync(this.Actors.Moderator, albumId, null, [Image("a.png")]);
        upload.Failure.Should().Be(ServiceFailure.AccessDenied);

        // only an image of the album is the cover
        this.Albums.SetCover(this.Actors.Member, albumId, otherImageId).Failure.Should().Be(ServiceFailure.AccessDenied);
        this.Albums.SetCover(this.Actors.Member, albumId, imageId).Succeeded.Should().BeTrue();
        this.Albums.GetUserAlbum(this.Actors.MemberId, albumId).CoverImageID.Should().Be(imageId);

        this.Albums.SetCover(this.Actors.Member, albumId, null).Succeeded.Should().BeTrue();
        this.Albums.GetUserAlbum(this.Actors.MemberId, albumId).CoverImageID.Should().BeNull();

        this.Albums.UpdateTitle(this.Actors.Member, albumId, "Sun & sea").Succeeded.Should().BeTrue();
        this.Albums.GetUserAlbum(this.Actors.MemberId, albumId).Title.Should().Be("Sun &amp; sea");

        // the album of another user is not found
        this.Albums.GetUserAlbum(this.Actors.MemberId, otherAlbumId).Should().BeNull();

        // albums can be disabled
        this.Board.BoardSettings.EnableAlbum = false;
        this.Albums.IsOwnAlbum(this.Actors.Member, albumId).Should().BeFalse();
    }

    [Test]
    public async Task Albums_Of_A_User_And_Delete()
    {
        var albumId = this.AddAlbum(this.Actors.MemberId, "Holiday", out var imageId);
        this.AddAlbum(this.Actors.ModeratorId, "Other", out _);

        var (albums, counts) = this.Albums.GetAlbumsPaged(this.Actors.MemberId, 0, 10);

        albums.Select(a => a.ID).Should().Equal(albumId);
        counts.Should().BeEquivalentTo(new Dictionary<int, int> { [albumId] = 1 });
        this.Albums.GetImagesPaged(albumId, 0, 10).Select(i => i.ID).Should().Equal(imageId);

        (await this.Albums.GetAlbumOwnerAsync(this.Actors.MemberId))?.ID.Should().Be(this.Actors.MemberId);
        (await this.Albums.GetAlbumOwnerAsync(99999)).Should().BeNull();

        // another user cannot delete the album or its images
        await this.Albums.DeleteImageAsync(this.Actors.Moderator, imageId);
        await this.Albums.DeleteAlbumAsync(this.Actors.Moderator, albumId);
        this.Albums.GetImagesPaged(albumId, 0, 10).Should().HaveCount(1);

        await this.Albums.DeleteAlbumAsync(this.Actors.Member, albumId);

        this.Albums.GetUserAlbum(this.Actors.MemberId, albumId).Should().BeNull();
        this.CountRows<UserAlbumImage>(i => i.AlbumID == albumId).Should().Be(0);
        this.Board.Events.OfType<UpdateUserEvent>().Should().Contain(e => e.UserId == this.Actors.MemberId);
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        this.webRoot = Path.Combine(Path.GetTempPath(), $"yaf-album-{Guid.NewGuid():N}");

        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(_ => this.webRoot);

        builder.RegisterInstance(environment).As<IWebHostEnvironment>();
        builder.RegisterType<BoardFolders>().AsSelf();
        builder.RegisterType<Album>().As<IAlbum>().InstancePerLifetimeScope();
    }

    private static FormFile Image(string fileName, string contentType = "image/jpeg")
    {
        var stream = new MemoryStream([1, 2, 3, 4]);

        return new FormFile(stream, 0, stream.Length, "ImageFiles", fileName)
                   {
                       Headers = new HeaderDictionary(), ContentType = contentType
                   };
    }

    private long CountRows<T>(Expression<Func<T, bool>> where)
        where T : class, SpinYaff.Types.Interfaces.Data.IEntity, new()
    {
        using var db = this.Database.Open();

        return db.Count(where);
    }

    private int AddAlbum(int userId, string title, out int imageId)
    {
        using var db = this.Database.Open();

        var albumId = (int)db.Insert(new UserAlbum { UserID = userId, Title = title, Updated = DateTime.UtcNow }, true);

        imageId = (int)db.Insert(
            new UserAlbumImage
                {
                    AlbumID = albumId, FileName = "photo.jpg", Bytes = 4, ContentType = "image/jpeg", Uploaded = DateTime.UtcNow
                },
            true);

        return albumId;
    }
}
