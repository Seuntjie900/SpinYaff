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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;

/// <summary>
/// The data operations of <see cref="UserAlbumImage"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IUserAlbumImageStore
{
    /// <summary>
    /// Gets the number of images on the album with AlbumID.
    /// </summary>
    /// <param name="albumId">
    /// The album Id.
    /// </param>
    long CountAlbumImages(int albumId);

    /// <summary>
    /// Lists all the images associated with the Album Id.
    /// </summary>
    /// <param name="albumId">
    /// The album Id.
    /// </param>
    /// <returns>
    /// a Data table containing the image(s).
    /// </returns>
    List<UserAlbumImage> List(int albumId);

    /// <summary>
    /// Lists all the images associated with the Album Id.
    /// </summary>
    /// <param name="albumId">
    /// The album Id.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    /// <returns>
    /// a Data table containing the image(s).
    /// </returns>
    List<UserAlbumImage> ListPaged(int albumId, int pageIndex, int pageSize);

    /// <summary>
    /// Lists all the images associated with the AlbumID or
    ///   the image with the ImageID.
    /// </summary>
    /// <param name="imageId">
    /// The image Id.
    /// </param>
    /// <returns>
    /// a Data table containing the image(s).
    /// </returns>
    Task<Tuple<UserAlbumImage, UserAlbum>> GetImageAsync(int imageId);

    /// <summary>
    /// Gets the paged list of all users Album Images
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <returns>
    /// Returns the list of entities
    /// </returns>
    List<UserAlbumImage> GetUserAlbumImagesPaged(int userId, int pageIndex = 0, int pageSize = 10000000);

    /// <summary>
    /// Gets the user album image count.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>
    /// Returns the list of entities
    /// </returns>
    int GetUserAlbumImageCount(int userId);

    /// <summary>
    /// Increments the image's download times.
    /// </summary>
    /// <param name="imageId">The image identifier.</param>
    Task IncrementDownloadAsync(int imageId);

    /// <summary>
    /// Inserts/Saves a user image.
    /// </summary>
    /// <param name="imageId">
    /// The image Id.
    /// </param>
    /// <param name="albumId">
    /// the album id for adding a new image.
    /// </param>
    /// <param name="caption">
    /// the caption of the existing/new image.
    /// </param>
    /// <param name="fileName">
    /// the file name of the new image.
    /// </param>
    /// <param name="bytes">
    /// the size of the new image.
    /// </param>
    /// <param name="contentType">
    /// the content type.
    /// </param>
    void Save(int? imageId, int albumId, string caption, string fileName, int bytes, string contentType);

    /// <summary>
    /// The number of the images of each album (50-09).
    /// </summary>
    /// <param name="albumIds">The album ids.</param>
    /// <returns>The image count by album id; albums without images are left out.</returns>
    Dictionary<int, int> CountByAlbums(List<int> albumIds);
}
