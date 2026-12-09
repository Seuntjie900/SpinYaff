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

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IUserAlbumImageStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteUserAlbumImageStore : IUserAlbumImageStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<UserAlbumImage> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteUserAlbumImageStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteUserAlbumImageStore(IRepository<UserAlbumImage> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public long CountAlbumImages(int albumId)
    {
        return repository.Count(albumImage => albumImage.AlbumID == albumId);
    }

    /// <inheritdoc />
    public List<UserAlbumImage> List(int albumId)
    {
        return [.. repository.Get(albumImage => albumImage.AlbumID == albumId).OrderByDescending(a => a.Uploaded)];
    }

    /// <inheritdoc />
    public List<UserAlbumImage> ListPaged(int albumId, int pageIndex, int pageSize)
    {
        return [.. repository.GetPaged(albumImage => albumImage.AlbumID == albumId, pageIndex, pageSize).OrderByDescending(a => a.Uploaded)];
    }

    /// <inheritdoc />
    public async Task<Tuple<UserAlbumImage, UserAlbum>> GetImageAsync(int imageId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserAlbumImage>();

        expression.Join<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.ID == image.AlbumID)
            .Where<UserAlbumImage, UserAlbum>((image, userAlbum) => image.ID == imageId);

        return (await repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<UserAlbumImage, UserAlbum>(expression))).FirstOrDefault();
    }

    /// <inheritdoc />
    public List<UserAlbumImage> GetUserAlbumImagesPaged(int userId, int pageIndex = 0, int pageSize = 10000000)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserAlbumImage>();

        expression.Join<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.ID == image.AlbumID)
            .Where<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.UserID == userId)
            .OrderByDescending<UserAlbumImage>(item => item.ID).Page(pageIndex + 1, pageSize);

        return repository.DbAccess.Execute(db => db.Connection.Select(expression));
    }

    /// <inheritdoc />
    public int GetUserAlbumImageCount(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserAlbumImage>();

        expression.Join<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.ID == image.AlbumID)
            .Where<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.UserID == userId);

        return repository.DbAccess.Execute(db => db.Connection.Select(expression)).Count;
    }

    /// <inheritdoc />
    public Task IncrementDownloadAsync(int imageId)
    {
        return repository.UpdateAddAsync(() => new UserAlbumImage { Downloads = 1 }, u => u.ID == imageId);
    }

    /// <inheritdoc />
    public void Save(int? imageId, int albumId, string caption, string fileName, int bytes, string contentType)
    {
        repository.Insert(
            new UserAlbumImage
            {
                ID = imageId ?? 0,
                AlbumID = albumId,
                Caption = caption,
                Bytes = bytes,
                ContentType = contentType,
                Uploaded = DateTime.UtcNow,
                FileName = fileName,
                Downloads = 0
            });
    }

    /// <inheritdoc />
    public Dictionary<int, int> CountByAlbums(List<int> albumIds)
    {
        return this.repository.DbAccess.Execute(
            db =>
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserAlbumImage>();

                expression.Where(x => Sql.In(x.AlbumID, albumIds))
                    .GroupBy(x => x.AlbumID)
                    .Select(x => new { x.AlbumID, Count = Sql.Count(x.ID) });

                return db.Connection.Dictionary<int, int>(expression);
            });
    }
}
