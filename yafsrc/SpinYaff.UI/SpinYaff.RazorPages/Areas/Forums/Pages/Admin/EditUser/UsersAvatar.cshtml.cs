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

namespace SpinYaff.Pages.Admin.EditUser;

using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Services;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;

/// <summary>
/// Class UsersAvatarModel.
/// Implements the <see cref="SpinYaff.Core.BasePages.AdminPage" />
/// </summary>
/// <seealso cref="SpinYaff.Core.BasePages.AdminPage" />
public class UsersAvatarModel : AdminPage
{
    /// <summary>
    /// Gets or sets the User Data.
    /// </summary>
    public Tuple<User, AspNetUsers, Rank, VAccess> EditUser { get; set; }

    /// <summary>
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
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public UsersSignatureInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersAvatarModel"/> class.
    /// </summary>
    public UsersAvatarModel()
        : base("ADMIN_EDITUSER", ForumPages.Admin_EditUser)
    {
    }

    /// <summary>Called when [get].</summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>IActionResult.</returns>
    public IActionResult OnGet(int userId)
    {
        if (!BoardContext.Current.IsAdmin)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.Input = new UsersSignatureInputModel {
            UserId = userId
        };

        return this.BindData(userId);
    }

    /// <summary>
    /// Delete the avatar.
    /// </summary>
    public async Task<IActionResult> OnPostDeleteAvatarAsync()
    {
        var result = await this.Get<IUserAdminService>().DeleteAvatarAsync(this.Get<ICurrentForumUser>(), this.Input.UserId);

        return result.Succeeded ? this.RedirectToTab() : this.RedirectToEditor();
    }

    /// <summary>
    /// Sets an image of the avatar gallery.
    /// </summary>
    public async Task<IActionResult> OnPostGalleryAsync()
    {
        // only images of the avatar gallery can be selected (nothing is saved otherwise)
        var result = await this.Get<IUserAdminService>().SetGalleryAvatarAsync(
            this.Get<ICurrentForumUser>(),
            this.Input.UserId,
            this.AvatarGallery);

        return result.Succeeded ? this.RedirectToTab() : this.RedirectToEditor();
    }

    /// <summary>
    /// Upload the avatar.
    /// </summary>
    public async Task<IActionResult> OnPostUploadUpdateAsync()
    {
        var admin = this.Get<ICurrentForumUser>();

        if (this.Get<IUserAdminService>().GetOpenedUser(admin, this.Input.UserId) is null)
        {
            return this.RedirectToEditor();
        }

        // the upload form is only shown with the avatar upload enabled, without a file or with another file the
        // tab is shown again without a message
        if (!this.PageBoardContext.BoardSettings.AvatarUpload || this.Upload is null || this.Upload.FileName.Trim().Length <= 0
            || !this.Upload.FileName.Trim().IsImageName())
        {
            return this.RedirectToTab();
        }

        await using var content = this.Upload.OpenReadStream();

        var result = await this.Get<IUserAdminService>().UploadAvatarAsync(
            admin,
            this.Input.UserId,
            content,
            this.Upload.FileName,
            this.Upload.Length);

        if (result.Failure is ServiceFailure.NotFound or ServiceFailure.AccessDenied)
        {
            return this.RedirectToEditor();
        }

        if (!result.Succeeded)
        {
            // a too big file or an invalid image
            this.PageBoardContext.SessionNotify(this.Localization.GetErrorText(result.Error), result.Severity);
        }
        else if (result.Value.ResizedFrom is { } size)
        {
            long x = this.PageBoardContext.BoardSettings.AvatarWidth;
            long y = this.PageBoardContext.BoardSettings.AvatarHeight;

            this.PageBoardContext.SessionNotify(
                $"{this.GetTextFormatted("WARN_TOOBIG", x, y)} {this.GetTextFormatted("WARN_SIZE", size.Width, size.Height)} {this.GetText("EDIT_AVATAR", "WARN_RESIZED")}",
                MessageTypes.warning);
        }

        return this.RedirectToTab();
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private IActionResult BindData(int userId)
    {
        var user = this.Get<IUserAdminService>().GetOpenedUser(this.Get<ICurrentForumUser>(), userId);

        if (user is null)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = userId
                });
        }

        this.EditUser = user;

        var currentUser = this.EditUser.Item1;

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
                new {userId = this.Input.UserId, v = DateTime.Now.Ticks.ToString()});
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

        if (showNoAvatar)
        {
            this.AvatarUrl = this.Get<IUrlHelper>().Action(
                "GetTextAvatar",
                "Avatar",
                new {userId = this.Input.UserId, v = DateTime.Now.Ticks.ToString()});
        }

        return this.Page();
    }

    /// <summary>
    /// Goes back to the avatar tab.
    /// </summary>
    /// <returns>The redirect.</returns>
    private IActionResult RedirectToTab()
    {
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View4" });
    }

    /// <summary>
    /// Opens the user editor (the user is not opened).
    /// </summary>
    /// <returns>The redirect.</returns>
    private IActionResult RedirectToEditor()
    {
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input?.UserId });
    }

    /// <summary>
    /// Loads the avatar gallery (with the "our avatars" entry first).
    /// </summary>
    /// <returns>The images, empty without the gallery.</returns>
    private List<SelectListItem> LoadAvatarGallery()
    {
        if (!this.PageBoardContext.BoardSettings.AvatarGallery)
        {
            return [];
        }

        var avatars = this.Get<IUserProfileService>().GetAvatarGallery();

        avatars.Insert(0, new SelectListItem(this.GetText("OURAVATAR"), ""));

        return avatars;
    }
}
