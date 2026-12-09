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
/// The data operations of <see cref="UserAlbum"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IUserAlbumStore
{
    /// <summary>
    /// Lists all the albums associated with the UserID or gets all the
    ///   specifications for the specified album id.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    List<UserAlbum> ListByUser(int userId);

    /// <summary>
    /// Lists all the albums associated with the UserID or gets all the
    ///   specifications for the specified album id.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    /// <param name="pageSize">
    /// The page Size.
    /// </param>
    List<UserAlbum> ListByUserPaged(int userId, int pageIndex, int pageSize);

    /// <summary>
    /// The get title.
    /// </summary>
    /// <param name="albumId">
    /// The album id.
    /// </param>
    /// <returns>
    /// The <see cref="string"/>.
    /// </returns>
    string GetTitle(int albumId);

    /// <summary>
    /// The delete cover.
    /// </summary>
    /// <param name="imageId">
    /// The image id.
    /// </param>
    Task DeleteCoverAsync(int imageId);

    /// <summary>
    /// The count user album.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// The <see cref="long"/>.
    /// </returns>
    long CountUserAlbum(int userId);

    /// <summary>
    /// The update title.
    /// </summary>
    /// <param name="albumId">
    /// The album id.
    /// </param>
    /// <param name="title">
    /// The title.
    /// </param>
    void UpdateTitle(int albumId, string title);

    /// <summary>
    /// The update cover.
    /// </summary>
    /// <param name="albumId">
    /// The album id.
    /// </param>
    /// <param name="coverImageId">
    /// The cover image id.
    /// </param>
    void UpdateCover(int albumId, int? coverImageId);

    /// <summary>
    /// The save.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="title">
    /// The title.
    /// </param>
    /// <param name="coverImageId">
    /// The cover image id.
    /// </param>
    /// <returns>
    /// The <see cref="int"/>.
    /// </returns>
    int Save(int userId, string title, int? coverImageId);
}
