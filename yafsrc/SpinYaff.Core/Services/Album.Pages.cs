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
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

using Microsoft.AspNetCore.Hosting;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The albums of the users (moved from the Album, Albums and EditAlbumImages pages).
/// </summary>
internal partial class Album
{
    /// <summary>
    /// The encoder of the file names in the messages.
    /// </summary>
    private readonly UnicodeEncoder unicodeEncoder = new();

    /// <summary>
    /// Gets the folder of the album image files.
    /// </summary>
    private string UploadFolder =>
        Path.Combine(this.Get<IWebHostEnvironment>().WebRootPath, this.Get<BoardFolders>().Uploads);

    /// <inheritdoc />
    public async Task<User> GetAlbumOwnerAsync(int userId)
    {
        var user = await this.GetRepository<User>().GetByIdAsync(userId);

        return user is not null && user.UserFlags.IsApproved ? user : null;
    }

    /// <inheritdoc />
    public UserAlbum GetUserAlbum(int userId, int albumId)
    {
        var album = this.GetRepository<UserAlbum>().GetById(albumId);

        return album != null && album.UserID == userId ? album : null;
    }

    /// <inheritdoc />
    public (List<UserAlbum> Albums, Dictionary<int, int> ImageCounts) GetAlbumsPaged(int userId, int pageIndex, int pageSize)
    {
        var albums = this.GetRepository<UserAlbum>().ListByUserPaged(userId, pageIndex, pageSize);

        if (albums.NullOrEmpty())
        {
            return ([], []);
        }

        // the number of the images of each album (one query)
        var ids = albums.Select(x => x.ID).ToList();

        var imageCounts = this.GetRepository<UserAlbumImage>().CountByAlbums(ids);

        return (albums, imageCounts);
    }

    /// <inheritdoc />
    public List<UserAlbumImage> GetImagesPaged(int albumId, int pageIndex, int pageSize)
    {
        return this.GetRepository<UserAlbumImage>().ListPaged(albumId, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public async Task<AlbumLimits> GetLimitsAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var data = await this.GetRepository<User>().MaxAlbumDataAsync(actor.UserId, actor.BoardId);

        return new AlbumLimits(
            (int)data.UserAlbum,
            (int)data.UserAlbumImages,
            (int)this.GetRepository<UserAlbum>().CountUserAlbum(actor.UserId));
    }

    /// <inheritdoc />
    public bool IsOwnAlbum(IForumActor actor, int albumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.Get<BoardSettings>().EnableAlbum && !actor.IsGuest
               && this.GetRepository<UserAlbum>().Exists(x => x.ID == albumId && x.UserID == actor.UserId);
    }

    /// <inheritdoc />
    public (UserAlbum Album, List<UserAlbumImage> Images)? GetOwnAlbum(IForumActor actor, int albumId)
    {
        if (!this.IsOwnAlbum(actor, albumId))
        {
            return null;
        }

        return (this.GetRepository<UserAlbum>().GetById(albumId), this.GetRepository<UserAlbumImage>().List(albumId));
    }

    /// <inheritdoc />
    public ServiceResult SetCover(IForumActor actor, int albumId, int? imageId)
    {
        // only an image of the album can be the cover
        if (!this.IsOwnAlbum(actor, albumId) || imageId.HasValue
            && !this.GetRepository<UserAlbumImage>().Exists(i => i.ID == imageId.Value && i.AlbumID == albumId))
        {
            return ServiceResult.AccessDenied();
        }

        this.GetRepository<UserAlbum>().UpdateCover(albumId, imageId);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public ServiceResult UpdateTitle(IForumActor actor, int albumId, string title)
    {
        if (!this.IsOwnAlbum(actor, albumId))
        {
            return ServiceResult.AccessDenied();
        }

        // stored html encoded, it has to fit into the column
        this.GetRepository<UserAlbum>().UpdateTitle(albumId, title.EncodeToLength(HttpUtility.HtmlEncode, 255));

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task DeleteAlbumAsync(IForumActor actor, int albumId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        await this.AlbumDeleteAsync(this.UploadFolder, albumId, actor.UserId);

        // clear the cache for this user to update albums|images stats...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(actor.UserId));
    }

    /// <inheritdoc />
    public Task DeleteImageAsync(IForumActor actor, int imageId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.AlbumImageDeleteAsync(this.UploadFolder, imageId, actor.UserId);
    }

    /// <inheritdoc />
    public async Task<(int? AlbumId, ServiceResult Result)> UploadImagesAsync(
        IForumActor actor,
        int? albumId,
        string albumTitle,
        IReadOnlyList<IFormFile> files)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // images can only be added to own albums
        if (albumId.HasValue && !this.IsOwnAlbum(actor, albumId.Value))
        {
            return (albumId, ServiceResult.AccessDenied());
        }

        // without a file nothing happened
        if (files is not { Count: > 0 })
        {
            return (albumId, ServiceResult.Fail("EDIT_ALBUMIMAGES", "NO_FILE"));
        }

        var invalid = this.CheckValidFiles(files);

        if (invalid is not null)
        {
            return (albumId, invalid);
        }

        var (newAlbumId, result) = await this.SaveImagesAsync(actor, files, albumId, albumTitle);

        // the numbers of the albums and images of the user are cached (a new album was not counted)
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(actor.UserId));

        return (newAlbumId, result);
    }

    /// <summary>
    /// Checks the uploaded files, every file has to be an image.
    /// </summary>
    /// <param name="files">The files.</param>
    /// <returns>Null when all files are valid, otherwise the failure (without a text for an empty or a text file).</returns>
    private ServiceResult CheckValidFiles(IReadOnlyList<IFormFile> files)
    {
        var invalid = ServiceResult.FailText(null);

        foreach (var item in files)
        {
            var filePath = item.FileName.Trim();

            if (filePath.IsNotSet() || item.Length == 0)
            {
                return invalid;
            }

            if (item.ContentType.Contains("text", StringComparison.CurrentCultureIgnoreCase))
            {
                return invalid;
            }

            var extension = Path.GetExtension(filePath).ToLower();

            // remove the "period"
            extension = extension.Replace(".", string.Empty);
            var imageExtensions = StaticDataHelper.ImageFormats;

            // every file has to be an image (with several files, also the files after the first image)
            if (Array.IndexOf(imageExtensions, extension) == -1)
            {
                return ServiceResult.Fail("EDIT_ALBUMIMAGES", "FILEERROR", this.unicodeEncoder.XSSEncode(extension));
            }
        }

        return null;
    }

    /// <summary>
    /// Saves the images in the album, a new album is created first.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="files">The valid files.</param>
    /// <param name="albumId">The album, or null for a new album.</param>
    /// <param name="albumTitle">The title of a new album.</param>
    /// <returns>The album id and the result.</returns>
    private async Task<(int? AlbumId, ServiceResult Result)> SaveImagesAsync(
        IForumActor actor,
        IReadOnlyList<IFormFile> files,
        int? albumId,
        string albumTitle)
    {
        var data = await this.GetRepository<User>().MaxAlbumDataAsync(actor.UserId, actor.BoardId);

        var usrAlbumImagesAllowed = (int)data.UserAlbumImages;

        if (!albumId.HasValue)
        {
            var usrAlbumsAllowed = (int)data.UserAlbum;

            var allStats = this.GetRepository<UserAlbum>().CountUserAlbum(actor.UserId);

            // Albums count. If we reached limit then we exit.
            if (allStats >= usrAlbumsAllowed)
            {
                return (null, ServiceResult.Fail("EDIT_ALBUMIMAGES", "ALBUMS_COUNT_LIMIT", usrAlbumsAllowed));
            }

            // the title is stored html encoded (like a changed title)
            albumId = this.GetRepository<UserAlbum>().Save(
                actor.UserId,
                albumTitle.EncodeToLength(HttpUtility.HtmlEncode, 255),
                null);
        }

        var boardSettings = this.Get<BoardSettings>();

        foreach (var file in files.Where(x => x != null && x.FileName.Trim().Length > 0 && x.Length > 0))
        {
            var path = this.UploadFolder;

            // check if Uploads folder exists
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            var filename = file.FileName;

            var pos = filename.LastIndexOfAny(['/', '\\']);
            if (pos >= 0)
            {
                filename = filename[(pos + 1)..];
            }

            // the file is saved as "{user}.{album}.{name}.yafalbum": a file name has at most 255 characters (a long
            // name failed with an error, it was only cut to the 255 characters of the table column)
            var maxLength = 255 - $"{actor.UserId}.{albumId.Value}.".Length - ".yafalbum".Length;

            // the file of an image with the same name (a phone names every photo "image.jpg") would be overwritten
            filename = this.UniqueFileName(albumId.Value, filename, maxLength);

            // verify the size of the attachment
            if (boardSettings.AlbumImagesSizeMax > 0 && file.Length > boardSettings.AlbumImagesSizeMax)
            {
                return (albumId, ServiceResult.Fail(new ServiceError("EDIT_ALBUMIMAGES", "ERROR_TOOBIG", []), MessageTypes.danger));
            }

            long allStats;

            try
            {
                allStats = this.GetRepository<UserAlbumImage>().CountAlbumImages(albumId.Value);
            }
            catch (Exception)
            {
                allStats = 0;
            }

            // Images count. If we reached limit then we exit.
            if (allStats >= usrAlbumImagesAllowed)
            {
                return (albumId, ServiceResult.Fail("EDIT_ALBUMIMAGES", "IMAGES_COUNT_LIMIT", usrAlbumImagesAllowed));
            }

            var filePath = $"{path}/{actor.UserId}.{albumId.Value}.{filename}.yafalbum";

            await using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            this.GetRepository<UserAlbumImage>().Save(
                null,
                albumId.Value,
                null,
                filename,
                file.Length.ToType<int>(),
                file.ContentType);
        }

        return (albumId, ServiceResult.Ok());
    }

    /// <summary>
    /// A file name that is not used by another image of the album, " (2)", " (3)"... is added to the name.
    /// </summary>
    /// <param name="albumId">The album id.</param>
    /// <param name="filename">The file name.</param>
    /// <param name="maxLength">The maximum length of the file name.</param>
    /// <returns>The unique file name.</returns>
    private string UniqueFileName(int albumId, string filename, int maxLength)
    {
        var taken = this.GetRepository<UserAlbumImage>().Get(i => i.AlbumID == albumId)
            .Select(i => i.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var name = Path.GetFileNameWithoutExtension(filename);
        var extension = Path.GetExtension(filename);

        // a long name is cut, the extension stays
        extension = extension[..Math.Min(extension.Length, maxLength / 2)];
        name = name[..Math.Max(0, Math.Min(name.Length, maxLength - extension.Length))];

        var unique = $"{name}{extension}";

        var number = 2;

        while (taken.Contains(unique))
        {
            var suffix = $" ({number}){extension}";

            unique = $"{name[..Math.Max(0, Math.Min(name.Length, maxLength - suffix.Length))]}{suffix}";

            number++;
        }

        return unique;
    }
}
