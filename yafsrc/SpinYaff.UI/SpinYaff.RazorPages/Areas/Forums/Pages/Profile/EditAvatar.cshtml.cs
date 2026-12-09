/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SpinYaff.Pages.Profile;

using System.Collections.Generic;
using System.Linq;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Services;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Objects;

/// <summary>
/// The User Modify Avatar page
/// </summary>
public class EditAvatarModel : ProfilePage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "EditAvatarModel" /> class.
    /// </summary>
    public EditAvatarModel()
        : base("EDIT_AVATAR", ForumPages.Profile_EditAvatar)
    {
    }

    /// <summary>a
    /// Gets or sets the gallery.
    /// </summary>
    /// <value>The gallery.</value>
    public List<SelectListItem> Gallery { get; set; }

    /// <summary>
    /// Gets or sets the upload.
    /// </summary>
    /// <value>The upload.</value>
    [BindProperty]
    public IFormFile Upload { get; set; }

    /// <summary>
    /// Gets or sets the avatar gallery.
    /// </summary>
    /// <value>The avatar gallery.</value>
    [BindProperty]
    public string AvatarGallery { get; set; }

    /// <summary>
    /// Gets or sets the avatar URL.
    /// </summary>
    /// <value>The avatar URL.</value>
    [BindProperty]
    public string AvatarUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the user has an avatar (not the generated avatar with the initials).
    /// </summary>
    public bool HasAvatar { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("EDIT_AVATAR", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <returns>IActionResult.</returns>
    public IActionResult OnGet()
    {
        return this.LoadPage();
    }

    /// <summary>
    /// Delete Current Avatar
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDeleteAvatarAsync()
    {
        var result = await this.Get<IUserProfileService>().DeleteAvatarAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageUserID);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditAvatar);
    }

    /// <summary>
    /// Save selected Avatar from Gallery
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostGalleryAsync()
    {
        // only images of the avatar gallery can be selected
        var result = await this.Get<IUserProfileService>().SetGalleryAvatarAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageUserID,
            this.AvatarGallery);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        if (!result.Value)
        {
            return this.LoadPage();
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditAvatar);
    }

    /// <summary>
    /// Upload selected avatar
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostUploadUpdateAsync()
    {
        // the upload form is only shown with the avatar upload enabled
        if (!this.PageBoardContext.BoardSettings.AvatarUpload)
        {
            return this.LoadPage();
        }

        // without a file or with another file the page was shown again without a message
        await using var content = this.Upload?.OpenReadStream();

        var result = await this.Get<IUserProfileService>().UploadAvatarAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageUserID,
            content,
            this.Upload?.FileName,
            this.Upload?.Length ?? 0);

        if (!result.Succeeded)
        {
            if (result.Failure != ServiceFailure.Validation)
            {
                return this.FailureResult(result);
            }

            this.NotifyIfFailed(result);

            return this.LoadPage();
        }

        if (result.Value.ResizedFrom is { } size)
        {
            long x = this.PageBoardContext.BoardSettings.AvatarWidth;
            long y = this.PageBoardContext.BoardSettings.AvatarHeight;

            // shown after the redirect
            this.PageBoardContext.SessionNotify(
                $"{this.GetTextFormatted("WARN_TOOBIG", x, y)} {this.GetTextFormatted("WARN_SIZE", size.Width, size.Height)} {this.GetText("EDIT_AVATAR", "WARN_RESIZED")}",
                MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditAvatar);
    }

    private PageResult LoadPage()
    {
        this.BindData();

        return this.Page();
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private void BindData()
    {
        var currentUser = this.PageBoardContext.PageUser;

        var avatars = this.LoadAvatarGallery();

        if (avatars.Count != 0)
        {
            this.Gallery = avatars;
        }

        var showNoAvatar = false;

        if (!currentUser.AvatarImage.IsNullOrEmptyField())
        {
            this.AvatarUrl = this.Get<IUrlHelper>().Action(
                "GetResponseLocalAvatar",
                "Avatar",
                new { userId = this.PageBoardContext.PageUserID, v = DateTime.Now.Ticks.ToString() });
        }
        else if (currentUser.Avatar.IsSet() && currentUser.Avatar.StartsWith('/'))
        {
            if (currentUser.Avatar.Contains(this.Get<BoardFolders>().Avatars))
            {
                var item = avatars.Find(x => x.Value == currentUser.Avatar);

                if (item != null)
                {
                    item.Selected = true;

                    this.AvatarUrl = currentUser.Avatar;
                }
                else
                {
                    showNoAvatar = true;
                }
            }
            else
            {
                this.AvatarUrl = currentUser.Avatar;
            }
        }
        else
        {
            showNoAvatar = true;
        }

        this.HasAvatar = !showNoAvatar;

        if (showNoAvatar)
        {
            this.AvatarUrl = this.Get<IUrlHelper>().Action(
                "GetTextAvatar",
                "Avatar",
                new { userId = this.PageBoardContext.PageUserID, v = DateTime.Now.Ticks.ToString() });
        }
    }

    /// <summary>
    /// Loads the avatar gallery.
    /// </summary>
    /// <returns>The avatar gallery list.</returns>
    private List<SelectListItem> LoadAvatarGallery()
    {
        var images = this.Get<IUserProfileService>().GetAvatarGallery();

        if (images.Count == 0)
        {
            return images;
        }

        return [new SelectListItem(this.GetText("OURAVATAR"), ""), .. images];
    }
}
