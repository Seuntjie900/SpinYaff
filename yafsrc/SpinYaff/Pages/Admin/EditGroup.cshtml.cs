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

namespace SpinYaff.Pages.Admin;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// Interface for creating or editing user roles/groups.
/// </summary>
public class EditGroupModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditGroupInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the access masks list.
    /// </summary>
    [BindProperty]
    public List<(int ForumID, string ForumName, int? ParentID, int AccessMaskID)> AccessMasksList { get; set; }

    public Group Group { get; set; }

    public SelectList NewAccessMasks { get; set; }

    /// <summary>
    /// Gets or sets the access masks of the forums as the forum tree of each category.
    /// </summary>
    public List<(string Category, List<(int ForumID, string ForumName, int Depth, int AccessMaskID)> Forums)> ForumAccessTree
    {
        get;
        set;
    } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="EditGroupModel"/> class.
    /// </summary>
    public EditGroupModel()
        : base("ADMIN_EDITGROUP", ForumPages.Admin_EditGroup)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        // admin index
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_GROUPS", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Groups));

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITGROUP", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(int? i)
    {
        this.Input = new EditGroupInputModel();

        // bind data
        this.BindData(i);

        // is this editing of existing role or creation of new one?
        if (i is null or 0)
        {
            return this.Page();
        }

        this.Input.Id = i.Value;

        // get data about edited role (only roles of the board)
        this.Group = this.Get<IGroupAdminService>().Get(this.Get<ICurrentForumUser>(), i.Value);

        if (this.Group is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        // get role flags
        var flags = this.Group.GroupFlags;

        // set controls to role values
        this.Input.Name = this.Group.Name;

        this.Input.IsAdminX = flags.IsAdmin;

        this.Input.IsStartX = flags.IsStart;

        this.Input.IsModeratorX = flags.IsModerator;

        this.Input.UploadAccess = flags.AllowUpload;

        this.Input.DownloadAccess = flags.AllowDownload;

        this.Input.Style = this.Group.Style;

        this.Input.Priority = this.Group.SortOrder;

        this.Input.UsrAlbums = this.Group.UsrAlbums;

        this.Input.UsrAlbumImages = this.Group.UsrAlbumImages;

        this.Input.UsrSigChars = this.Group.UsrSigChars;

        this.Input.UsrSigBBCodes = this.Group.UsrSigBBCodes;

        this.Input.Description = this.Group.Description;

        this.Input.IsGuestX = flags.IsGuest;

        return this.Page();
    }

    /// <summary>
    /// Saves the click.
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        int? roleId = this.Input.Id > 0 ? this.Input.Id : null;

        // the access masks of the forums are sent with the form (they were saved with requests of a script,
        // which were often not done yet when the next page was loaded)
        var result = await this.Get<IGroupAdminService>().SaveAsync(
            this.Get<ICurrentForumUser>(),
            new SaveGroupCommand(
                roleId,
                this.Input.Name,
                this.Input.IsAdminX,
                this.Input.IsModeratorX,
                this.Input.IsStartX,
                this.Input.UploadAccess,
                this.Input.DownloadAccess,
                this.Input.NewAccessMaskID,
                this.Input.Style,
                this.Input.Priority,
                this.Input.Description,
                this.Input.UsrSigChars,
                this.Input.UsrSigBBCodes,
                this.Input.UsrAlbums,
                this.Input.UsrAlbumImages,
                this.GetPostedAccessMasks()));

        if (result.Failure == ServiceFailure.AccessDenied)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (!result.Succeeded)
        {
            // the admin flag of the last admin group is kept, a name of another role is refused: the page is shown
            // again with the entered values
            if (result.Error.Tag == "MSG_LAST_ADMIN")
            {
                this.Input.IsAdminX = true;
            }

            this.BindData(roleId);

            return this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Groups);
    }

    /// <summary>
    /// Gets the posted access masks of the forums.
    /// </summary>
    /// <returns>The forums with the access masks.</returns>
    private List<(int ForumId, int AccessMaskId)> GetPostedAccessMasks()
    {
        // the list is posted as AccessMasks[i].ForumID / .AccessMaskID (a list of tuples can't be bound)
        var form = this.Request.Form;

        var accessMasks = new List<(int ForumId, int AccessMaskId)>();

        for (var index = 0; form.ContainsKey($"AccessMasks[{index}].ForumID"); index++)
        {
            if (int.TryParse(form[$"AccessMasks[{index}].ForumID"].ToString(), out var forumId)
                && int.TryParse(form[$"AccessMasks[{index}].AccessMaskID"].ToString(), out var accessMaskId))
            {
                accessMasks.Add((forumId, accessMaskId));
            }
        }

        return accessMasks;
    }

    /// <summary>
    /// Bind data for this control.
    /// </summary>
    /// <param name="i">The role.</param>
    private void BindData(int? i)
    {
        var admin = this.Get<ICurrentForumUser>();

        // set data source of access list (list of forums and role's access masks) if we are editing existing mask
        if (i.HasValue)
        {
            this.AccessMasksList = this.Get<IGroupAdminService>().GetForumAccess(admin, i.Value);

            // the categories and forums of the board in their order
            this.ForumAccessTree = this.Get<IGroupAdminService>().GetForumAccessTree(admin, this.AccessMasksList);
        }

        this.NewAccessMasks = new SelectList(
            this.Get<IGroupAdminService>().GetAccessMasks(admin),
            nameof(AccessMask.ID),
            nameof(AccessMask.Name));
    }

    /// <summary>
    /// Only groups of the current board can be edited (all handlers, the id is sent by the client).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        var id = context.HandlerArguments.TryGetValue("i", out var argument) && argument is int argumentId ? argumentId : this.Input?.Id;

        // a negative id is no new item either (it was not checked and the page failed)
        if (id is not (null or 0) && !this.Get<IGroupAdminService>().IsBoardGroup(this.Get<ICurrentForumUser>(), id.Value))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }
}