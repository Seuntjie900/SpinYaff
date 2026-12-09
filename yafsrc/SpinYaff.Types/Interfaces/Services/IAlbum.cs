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

using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

namespace SpinYaff.Types.Interfaces.Services;

/// <summary>
/// The Album interface.
/// </summary>
public interface IAlbum
{
    /// <summary>
    /// Deletes the specified album.
    /// </summary>
    /// <param name="uploadFolder">
    ///     The Upload folder.
    /// </param>
    /// <param name="albumId">
    ///     The album id.
    /// </param>
    /// <param name="userId">
    ///     The user id.
    /// </param>
    Task AlbumDeleteAsync(string uploadFolder, int albumId, int userId);

    /// <summary>
    /// Deletes the specified image.
    /// </summary>
    /// <param name="uploadFolder">
    ///     The Upload folder.
    /// </param>
    /// <param name="imageId">
    ///     The image id.
    /// </param>
    /// <param name="userId">
    ///     The user id.
    /// </param>
    Task AlbumImageDeleteAsync(string uploadFolder, int imageId, int userId);

    /// <summary>
    /// Changes the album title.
    /// </summary>
    /// <param name="imageId">
    /// The Image id.
    /// </param>
    /// <param name="newTitle">
    /// The New title.
    /// </param>
    void ChangeAlbumTitle(int imageId, string newTitle);

    /// <summary>
    /// Changes the album image caption.
    /// </summary>
    /// <param name="imageId">
    /// The Image id.
    /// </param>
    /// <param name="newCaption">
    /// The New caption.
    /// </param>
    void ChangeImageCaption(int imageId, string newCaption);

    /// <summary>
    /// Gets the owner of the albums, an approved user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The user, or null when the user is unknown or not approved.</returns>
    Task<User> GetAlbumOwnerAsync(int userId);

    /// <summary>
    /// Gets an album of a user.
    /// </summary>
    /// <param name="userId">The owner of the album.</param>
    /// <param name="albumId">The album id.</param>
    /// <returns>The album, or null when it is unknown or belongs to another user.</returns>
    UserAlbum GetUserAlbum(int userId, int albumId);

    /// <summary>
    /// Gets a page of the albums of a user with the number of images of each album.
    /// </summary>
    /// <param name="userId">The owner of the albums.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The albums and the image counts by the album id.</returns>
    (List<UserAlbum> Albums, Dictionary<int, int> ImageCounts) GetAlbumsPaged(int userId, int pageIndex, int pageSize);

    /// <summary>
    /// Gets a page of the images of an album.
    /// </summary>
    /// <param name="albumId">The album id.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The images.</returns>
    List<UserAlbumImage> GetImagesPaged(int albumId, int pageIndex, int pageSize);

    /// <summary>
    /// Gets the album limits of the actor.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <returns>The limits.</returns>
    Task<AlbumLimits> GetLimitsAsync(IForumActor actor);

    /// <summary>
    /// Checks if an album is an album of the actor (and albums are enabled).
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="albumId">The album id.</param>
    /// <returns>Returns if the album belongs to the actor.</returns>
    bool IsOwnAlbum(IForumActor actor, int albumId);

    /// <summary>
    /// Gets an own album of the actor to edit it.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="albumId">The album id.</param>
    /// <returns>The album (the title is html encoded) with all its images, or null when it is not an own album.</returns>
    (UserAlbum Album, List<UserAlbumImage> Images)? GetOwnAlbum(IForumActor actor, int albumId);

    /// <summary>
    /// Sets or removes the cover image of an own album.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="albumId">The album id.</param>
    /// <param name="imageId">The image of the album, null removes the cover.</param>
    /// <returns>The result, access denied for an album of another user or an image of another album.</returns>
    ServiceResult SetCover(IForumActor actor, int albumId, int? imageId);

    /// <summary>
    /// Changes the title of an own album.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="albumId">The album id.</param>
    /// <param name="title">The new title (it is stored html encoded).</param>
    /// <returns>The result, access denied for an album of another user.</returns>
    ServiceResult UpdateTitle(IForumActor actor, int albumId, string title);

    /// <summary>
    /// Deletes an own album with its images and files.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="albumId">The album id.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task DeleteAlbumAsync(IForumActor actor, int albumId);

    /// <summary>
    /// Deletes an image of an own album with its file.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="imageId">The image id.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task DeleteImageAsync(IForumActor actor, int imageId);

    /// <summary>
    /// Saves uploaded images in an own album, a new album is created without an album id.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="albumId">The album, or null for a new album.</param>
    /// <param name="albumTitle">The title of a new album.</param>
    /// <param name="files">The uploaded files, every file has to be an image.</param>
    /// <returns>The album id (null when no album was created) and the result (a failure without a text for an empty file or a text file).</returns>
    Task<(int? AlbumId, ServiceResult Result)> UploadImagesAsync(
        IForumActor actor,
        int? albumId,
        string albumTitle,
        IReadOnlyList<IFormFile> files);

    /// <summary>
    /// Gets an album image with its album.
    /// </summary>
    /// <param name="imageId">The image.</param>
    /// <returns>The image and the album, null for an unknown image.</returns>
    Task<Tuple<UserAlbumImage, UserAlbum>> GetImageAsync(int imageId);

    /// <summary>
    /// Counts a download of an album image.
    /// </summary>
    /// <param name="imageId">The image.</param>
    /// <returns>The <see cref="Task"/>.</returns>
    Task IncrementImageDownloadAsync(int imageId);

    /// <summary>
    /// Gets the images of an album.
    /// </summary>
    /// <param name="albumId">The album.</param>
    /// <returns>The images.</returns>
    List<UserAlbumImage> GetAlbumImages(int albumId);

    /// <summary>
    /// Gets a page of the album images of a user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="pageIndex">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The images.</returns>
    List<UserAlbumImage> GetUserImagesPaged(int userId, int pageIndex, int pageSize);

    /// <summary>
    /// Counts the album images of a user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <returns>The number of images.</returns>
    int GetUserImageCount(int userId);
}
