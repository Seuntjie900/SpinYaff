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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF implementation of <see cref="IUserAlbumImageStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfUserAlbumImageStore(IRepository<UserAlbumImage> repository, IYafDbContextFactory factory) : IUserAlbumImageStore
{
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
        await using var context = factory.CreateDbContext();

        var result = await (from image in context.Set<UserAlbumImage>()
                            join userAlbum in context.Set<UserAlbum>() on image.AlbumID equals userAlbum.ID
                            where image.ID == imageId
                            select new { Image = image, Album = userAlbum }).FirstOrDefaultAsync();

        return result == null ? null : Tuple.Create(result.Image, result.Album);
    }

    /// <inheritdoc />
    public List<UserAlbumImage> GetUserAlbumImagesPaged(int userId, int pageIndex = 0, int pageSize = 10000000)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from image in context.Set<UserAlbumImage>()
                join userAlbum in context.Set<UserAlbum>() on image.AlbumID equals userAlbum.ID
                where userAlbum.UserID == userId
                orderby image.ID descending
                select image).OrmLitePage(pageIndex, pageSize)
        ];
    }

    /// <inheritdoc />
    public int GetUserAlbumImageCount(int userId)
    {
        using var context = factory.CreateDbContext();

        return (from image in context.Set<UserAlbumImage>()
                join userAlbum in context.Set<UserAlbum>() on image.AlbumID equals userAlbum.ID
                where userAlbum.UserID == userId
                select image.ID).Count();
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
        using var context = factory.CreateDbContext();

        return context.Set<UserAlbumImage>().Where(x => albumIds.Contains(x.AlbumID)).GroupBy(x => x.AlbumID)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionary(x => x.Key, x => x.Count);
    }
}
