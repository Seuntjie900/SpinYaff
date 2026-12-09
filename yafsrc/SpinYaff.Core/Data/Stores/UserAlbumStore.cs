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

namespace SpinYaff.Core.Data.Stores;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The implementation of <see cref="IUserAlbumStore"/> over the generic operations of the repository (the bodies of the former repository extensions).
/// </summary>
internal class UserAlbumStore : IUserAlbumStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<UserAlbum> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserAlbumStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public UserAlbumStore(IRepository<UserAlbum> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public List<UserAlbum> ListByUser(int userId)
    {
        return [.. repository.Get(userAlbum => userAlbum.UserID == userId).OrderByDescending(u => u.Updated)];
    }

    /// <inheritdoc />
    public List<UserAlbum> ListByUserPaged(int userId, int pageIndex, int pageSize)
    {
        return [.. repository.GetPaged(userAlbum => userAlbum.UserID == userId, pageIndex, pageSize).OrderByDescending(u => u.Updated)];
    }

    /// <inheritdoc />
    public string GetTitle(int albumId)
    {
        return repository.GetById(albumId).Title;
    }

    /// <inheritdoc />
    public Task DeleteCoverAsync(int imageId)
    {
        return repository.UpdateOnlyAsync(() => new UserAlbum { CoverImageID = null }, u => u.CoverImageID == imageId);
    }

    /// <inheritdoc />
    public long CountUserAlbum(int userId)
    {
        return repository.Count(album => album.UserID == userId);
    }

    /// <inheritdoc />
    public void UpdateTitle(int albumId, string title)
    {
        repository.UpdateOnly(
            () => new UserAlbum { Title = title },
            album => album.ID == albumId);
    }

    /// <inheritdoc />
    public void UpdateCover(int albumId, int? coverImageId)
    {
        repository.UpdateOnly(
            () => new UserAlbum { CoverImageID = coverImageId },
            album => album.ID == albumId);
    }

    /// <inheritdoc />
    public int Save(int userId, string title, int? coverImageId)
    {
        var entity = new UserAlbum
        {
            UserID = userId, Title = title, CoverImageID = coverImageId, Updated = DateTime.UtcNow
        };

        var newId = repository.Insert(entity);

        return newId;
    }
}
