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
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using SpinYaff.Core.Helpers;

namespace SpinYaff.Pages;

using System.Net;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Services;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The Edit User Album Images Page.
/// </summary>
public class EditAlbumImagesModel : ForumPageRegistered
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "EditAlbumImagesModel" /> class.
    /// </summary>
    public EditAlbumImagesModel()
        : base("EDIT_ALBUMIMAGES", ForumPages.EditAlbumImages)
    {
    }

    /// <summary>
    /// Gets or sets the album identifier.
    /// </summary>
    /// <value>The album identifier.</value>
    [BindProperty]
    public int? AlbumId { get; set; }

    /// <summary>
    /// The groups.
    /// </summary>
    [BindProperty]
    public string AlbumTitle { get; set; }

    /// <summary>
    /// Gets or sets the stream.
    /// </summary>
    [BindProperty]
    public List<UserAlbumImage> Images { get; set; }

    /// <summary>
    /// Gets or sets the allowed images.
    /// </summary>
    /// <value>The allowed images.</value>
    [BindProperty]
    public int AllowedImages { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [enable upload].
    /// </summary>
    /// <value><c>true</c> if [enable upload]; otherwise, <c>false</c>.</value>
    [BindProperty]
    public bool EnableUpload { get; set; }

    /// <summary>
    /// Gets or sets the image files.
    /// </summary>
    /// <value>The image files.</value>
    [BindProperty]
    public List<IFormFile> ImageFiles { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        var displayName = this.PageBoardContext.PageUser.DisplayOrUserName();

        this.PageBoardContext.PageLinks.AddUser(this.PageBoardContext.PageUserID, displayName);
    }

    /// <summary>
    /// The post handlers (upload, title, delete) need the albums enabled like the get handler.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (!this.PageBoardContext.BoardSettings.EnableAlbum)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// The on get.
    /// </summary>
    /// <param name="a">
    /// The album Id.
    /// </param>
    public async Task<IActionResult> OnGetAsync(string a)
    {
        if (!this.PageBoardContext.BoardSettings.EnableAlbum)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        int? albumId = null;

        try
        {
            if (a != "new")
            {
                albumId = a.ToType<int>();
            }
        }
        catch (Exception)
        {
            albumId = null;
        }

        this.PageBoardContext.PageLinks.AddLink(
            !albumId.HasValue
                ? this.GetText("EDIT_ALBUMIMAGES", "TITLE_NEW")
                : this.GetText("EDIT_ALBUMIMAGES", "TITLE"),
            string.Empty);

        return await this.BindDataAsync(albumId);
    }

    /// <summary>
    /// Delete Album
    /// </summary>
    /// <param name="albumId">The album identifier.</param>
    /// <returns>IActionResult.</returns>
    public Task<IActionResult> OnPostAsync(int albumId)
    {
        return this.DeleteAlbumAsync(albumId);
    }

    /// <summary>
    /// Delete an Image form the Album
    /// </summary>
    /// <param name="albumId">The album identifier.</param>
    /// <param name="imageId">The image identifier.</param>
    /// <returns>A Task representing the asynchronous operation.</returns>
    public async Task<IActionResult> OnPostDeleteImageAsync(int? albumId, int imageId)
    {
        // only images of own albums
        await this.Get<IAlbum>().DeleteImageAsync(this.Get<ICurrentForumUser>(), imageId);

        return await this.BindDataAsync(albumId);
    }

    /// <summary>
    /// Upload Album Image
    /// </summary>
    /// <param name="albumId">The album identifier.</param>
    /// <returns>A Task representing the asynchronous operation.</returns>
    public async Task<IActionResult> OnPostUploadAsync(int? albumId)
    {
        try
        {
            // images can only be added to own albums, every file has to be an image
            var (newAlbumId, result) = await this.Get<IAlbum>().UploadImagesAsync(
                this.Get<ICurrentForumUser>(),
                albumId,
                this.AlbumTitle,
                this.ImageFiles);

            if (result.Failure == ServiceFailure.AccessDenied)
            {
                return this.FailureResult(result);
            }

            // an empty file or a text file fails without a message
            if (result.Error?.Tag is not null)
            {
                this.NotifyIfFailed(result);
            }

            return await this.BindDataAsync(newAlbumId);
        }
        catch (Exception x)
        {
            if (x is ThreadAbortException)
            {
                return await this.BindDataAsync(null);
            }

            this.Get<ILogger<EditAlbumImagesModel>>().Log(this.PageBoardContext.PageUserID, this, x);

            this.PageBoardContext.Notify(x.Message, MessageTypes.danger);

            return await this.BindDataAsync(null);
        }
    }

    /// <summary>
    /// Update Album Title
    /// </summary>
    /// <param name="albumId">The album identifier.</param>
    public async Task<IActionResult> OnPostUpdateTitleAsync(int albumId)
    {
        // stored html encoded, it has to fit into the column
        var result = this.Get<IAlbum>().UpdateTitle(this.Get<ICurrentForumUser>(), albumId, this.AlbumTitle);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        return await this.BindDataAsync(albumId);
    }

    /// <summary>
    /// Called when [post back].
    /// </summary>
    /// <param name="albumId">The album identifier.</param>
    /// <returns>IActionResult.</returns>
    public IActionResult OnPostBack(int? albumId = null)
    {
        if (albumId.HasValue)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Album,
                new { u = this.PageBoardContext.PageUserID, a = albumId });
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Albums, new { u = this.PageBoardContext.PageUserID });
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    /// <param name="albumId">The album identifier.</param>
    /// <returns>IActionResult.</returns>
    private async Task<IActionResult> BindDataAsync(int? albumId)
    {
        var limits = await this.Get<IAlbum>().GetLimitsAsync(this.Get<ICurrentForumUser>());

        this.AllowedImages = limits.ImagesPerAlbum;

        if (!albumId.HasValue)
        {
            // Has the user created maximum number of albums?
            if (limits.Albums > 0 && limits.AlbumsUsed >= limits.Albums)
            {
                // Albums count. If we reached limit then we go to info page.
                return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.AccessDenied);
            }

            this.Images = [];
        }
        else
        {
            // only the own albums can be edited
            var album = this.Get<IAlbum>().GetOwnAlbum(this.Get<ICurrentForumUser>(), albumId.Value);

            if (album is null)
            {
                return this.Get<ILinkBuilder>().AccessDenied();
            }

            this.AlbumId = albumId;

            // the title is stored html encoded, the input field encodes it itself (otherwise every save encodes it again)
            this.AlbumTitle = WebUtility.HtmlDecode(album.Value.Album.Title);

            this.Images = album.Value.Images;

            // Check if user album is empty
            if (this.Images.NullOrEmpty())
            {
                return await this.DeleteAlbumAsync(this.AlbumId.Value);
            }
        }

        // Has the user uploaded maximum number of images?
        if (this.AllowedImages > 0)
        {
            this.EnableUpload = this.Images.Count < this.AllowedImages;
        }
        else
        {
            this.EnableUpload = false;
        }

        return this.Page();
    }

    /// <summary>
    /// Deletes the Entire Album
    /// </summary>
    private async Task<IActionResult> DeleteAlbumAsync(int albumId)
    {
        // only an own album, the cached numbers of the albums and images of the user are cleared
        await this.Get<IAlbum>().DeleteAlbumAsync(this.Get<ICurrentForumUser>(), albumId);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Albums, new { u = this.PageBoardContext.PageUserID });
    }
}