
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

using System.Threading.Tasks;

namespace SpinYaff.Pages.Admin;

using System.Collections.Generic;
using System.IO;
using System.Linq;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Services;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Commands.Admin;
using SpinYaff.Types.Objects.Model;

using Microsoft.AspNetCore.Mvc.Rendering;

/// <summary>
/// Administrative Page for the editing of forum properties.
/// </summary>
public class EditForumModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditForumInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the attachments.
    /// </summary>
    [BindProperty]
    public List<GroupAccessMask> AccessList { get; set; }

    /// <summary>
    /// The access mask list.
    /// </summary>
    public SelectList AccessMaskList { get; set; }

    /// <summary>
    /// Gets or sets the forum images.
    /// </summary>
    /// <value>The forum images.</value>
    public List<SelectListItem> ForumImages { get; set; }

    /// <summary>
    /// Gets or sets the categories.
    /// </summary>
    /// <value>The categories.</value>
    public SelectList Categories { get; set; }

    /// <summary>
    /// Gets or sets the parent forums.
    /// </summary>
    /// <value>The parent forums.</value>
    public List<SelectListItem> ParentForums { get; set; }

    /// <summary>
    /// Gets or sets the themes.
    /// </summary>
    /// <value>The themes.</value>
    public IReadOnlyCollection<SelectListItem> Themes { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="EditForumModel"/> class.
    /// </summary>
    public EditForumModel()
        : base("ADMIN_EDITFORUM", ForumPages.Admin_EditForum)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMINMENU", "ADMIN_FORUMS"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Forums));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITFORUM", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Create images list.
    /// </summary>
    protected void CreateImagesList()
    {
        var list = new List<SelectListItem> { new(this.GetText("COMMON", "NONE"), "") };

        var dir = new DirectoryInfo(
            Path.Combine(this.Get<BoardInfo>().WebRootPath, this.Get<BoardFolders>().Forums));

        if (dir.Exists)
        {
            var files = dir.GetFiles("*.*").ToList();

            list.AddImageFiles(files, this.Get<BoardFolders>().Forums);
        }

        this.ForumImages = list;
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="fa">The edit forum id.</param>
    /// <param name="copy">The copy forum id.</param>
    /// <param name="c">The category of a new forum (the "+ forum" of a category).</param>
    /// <returns>IActionResult.</returns>
    public IActionResult OnGet(int? fa = null, bool copy = false, int? c = null)
    {
        this.Input = new EditForumInputModel();

        // a new forum in the chosen category (only a category of the board)
        if (!fa.HasValue && c is > 0 && this.Get<ICategoryAdminService>().IsBoardCategory(this.Get<ICurrentForumUser>(), c.Value))
        {
            this.Input.CategoryID = c.Value;
        }

        return this.BindData(fa, copy);
    }

    /// <summary>
    /// The category was changed (the select submits the form): the entered values are kept,
    /// the parent forums are the ones of the new category.
    /// </summary>
    /// <param name="fa">The forum identifier.</param>
    /// <param name="copy">The copy forum id.</param>
    /// <returns>IActionResult.</returns>
    public IActionResult OnPost(int? fa = null, bool copy = false)
    {
        this.BindLists(this.Input.Id == 0 ? null : this.Input.Id);

        return this.Page();
    }

    /// <summary>
    /// Binds the lists of the page (also when the page is shown again after a post).
    /// </summary>
    /// <param name="forumId">The forum identifier.</param>
    private void BindLists(int? forumId)
    {
        var admin = this.Get<ICurrentForumUser>();

        this.AccessMaskList = new SelectList(
            this.Get<IGroupAdminService>().GetAccessMasks(admin),
            nameof(AccessMask.ID),
            nameof(AccessMask.Name));

        // Populate Forum Images
        this.CreateImagesList();

        this.BindCategoryList();

        // populate parent forums list with forums according to selected category
        this.BindParentList();

        // the posted access masks (with the names of the roles), the access of the forum, or the roles with the
        // default access mask of new forums
        this.AccessList = this.Get<IForumAdminService>().GetAccess(admin, forumId, this.AccessList);

        // Load forum's themes
        var themes = StaticDataHelper.Themes().ToList();

        themes.Insert(0, new SelectListItem(this.GetText("ADMIN_EDITFORUM", "CHOOSE_THEME"), string.Empty));

        this.Themes = themes;
    }

    /// <summary>
    /// Shows a warning on the page (with the lists, the page is shown again with the entered values).
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>IActionResult.</returns>
    private IActionResult Warning(string message)
    {
        this.BindLists(this.Input.Id == 0 ? null : this.Input.Id);

        return this.PageBoardContext.Notify(message, MessageTypes.warning);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    /// <param name="forumId"></param>
    /// <param name="copy"></param>
    private IActionResult BindData(int? forumId, bool copy = false)
    {
        if (!forumId.HasValue)
        {
            this.BindLists(null);

            // Currently creating a New Forum, and autofill the Forum Sort Order + 1
            this.Input.SortOrder = this.Get<IForumAdminService>().GetNextSortOrder(this.Get<ICurrentForumUser>());

            // a new forum is hidden from the users without read access (like the forums before the option worked)
            this.Input.HideNoAccess = true;

            return this.Page();
        }

        var forum = this.Get<IForumAdminService>().Get(this.Get<ICurrentForumUser>(), forumId.Value);

        if (forum is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.Input.Id = forum.ID;
        this.Input.Copy = copy;

        this.Input.Name = forum.Name;
        this.Input.Description = forum.Description;
        this.Input.SortOrder = forum.SortOrder;
        this.Input.HideNoAccess = forum.ForumFlags.IsHidden;
        this.Input.Locked = forum.ForumFlags.IsLocked;
        this.Input.IsTest = forum.ForumFlags.IsTest;
        this.Input.Moderated = forum.ForumFlags.IsModerated;

        if (!forum.ModeratedPostCount.HasValue)
        {
            this.Input.ModerateAllPosts = true;
        }
        else
        {
            this.Input.ModerateAllPosts = false;
            this.Input.ModeratedPostCount = forum.ModeratedPostCount.Value;
        }

        this.Input.ModerateNewTopicOnly = forum.IsModeratedNewTopicOnly;

        this.Input.AutoLockDays = forum.AutoLockDays;
        this.Input.AutoLockSolvedDays = forum.AutoLockSolvedDays;
        this.Input.Versions = forum.Versions;

        this.Input.Styles = forum.Styles;

        this.Input.CategoryID = forum.CategoryID;

        this.Input.ParentID = forum.ParentID;

        this.Input.ThemeURL = forum.ThemeURL;

        this.Input.RemoteURL = forum.RemoteURL;

        if (forum.ImageURL.IsSet())
        {
            this.Input.ImageURL = !forum.ImageURL.Contains('/')
                ? $"/{this.Get<BoardFolders>().Forums}/{forum.ImageURL}"
                : forum.ImageURL;
        }

        // the lists after the values of the forum: the parent forums are the ones of the category of the forum
        // (the first category was used, the parent of a forum of another category was not in the list and lost)
        this.BindLists(forumId);

        return this.Page();
    }

    /// <summary>
    /// Binds the parent list.
    /// </summary>
    private void BindParentList()
    {
        this.ParentForums = [];

        // all forums of the category except the forum and its sub forums (a forum of the third level keeps its parent)
        var forums = this.Get<IForumAdminService>().GetParentForums(
            this.Get<ICurrentForumUser>(),
            this.Input.CategoryID,
            this.Input.Id > 0 && !this.Input.Copy ? this.Input.Id : null);

        forums.Insert(0, new ForumSorted {ForumID = 0, Forum = this.GetText("NONE")});

        forums.ForEach(
            forum =>
            {
                this.ParentForums.Add(new SelectListItem(forum.Forum, forum.ForumID.ToString()));
            });
    }

    private void BindCategoryList()
    {
        var categories = this.Get<ICategoryAdminService>().List(this.Get<ICurrentForumUser>());

        if (this.Input.CategoryID == 0)
        {
            this.Input.CategoryID = categories.FirstOrDefault()!.ID;
        }

        this.Categories = new SelectList(
            categories,
            nameof(Category.ID),
            nameof(Category.Name));
    }

    /// <summary>
    /// Save the Forum
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync(int? fa = null, bool copy = false)
    {
        int? moderatedPostCount = null;

        if (!this.Input.ModerateAllPosts)
        {
            moderatedPostCount = this.Input.ModeratedPostCount;
        }

        string imageUrl = null;

        if (this.Input.ImageURL.IsSet() && this.Input.ImageURL != this.GetText("COMMON", "NONE"))
        {
            imageUrl = this.Input.ImageURL[(this.Input.ImageURL.LastIndexOf('/') + 1)..];
        }

        // Forum (a copy is a new forum, the id is the one of the copied forum); the parent can't be the forum or
        // one of its sub forums, the name is unique in the category
        var result = await this.Get<IForumAdminService>().SaveAsync(
            this.Get<ICurrentForumUser>(),
            new SaveForumCommand(
                this.Input.Id == 0 || this.Input.Copy ? null : this.Input.Id,
                this.Input.Copy,
                this.Input.CategoryID,
                this.Input.ParentID,
                this.Input.Name,
                this.Input.Description,
                this.Input.SortOrder,
                this.Input.Locked,
                this.Input.HideNoAccess,
                this.Input.IsTest,
                this.Input.Moderated,
                moderatedPostCount,
                this.Input.ModerateNewTopicOnly,
                this.Input.RemoteURL,
                this.Input.ThemeURL,
                imageUrl,
                this.Input.Styles,
                this.AccessList)
                {
                    AutoLockDays = this.Input.AutoLockDays,
                    AutoLockSolvedDays = this.Input.AutoLockSolvedDays,
                    Versions = this.Input.Versions
                });

        return result.Succeeded
                   ? this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Forums)
                   : this.Warning(this.Localization.GetErrorText(result.Error));
    }

    /// <summary>
    /// Only forums of the current board can be edited, also the category and parent forum must be of the board (all handlers, the id is sent by the client).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        // the forum of the route and the forum of the form (the save uses the form)
        var id = context.HandlerArguments.TryGetValue("fa", out var argument) && argument is int argumentId ? argumentId : 0;

        if (id > 0 && !this.IsBoardForum(id)
            || this.Input?.Id is > 0 && !this.IsBoardForum(this.Input.Id)
            || this.Input is not null && (this.Input.CategoryID > 0 && !this.Get<ICategoryAdminService>().IsBoardCategory(
                                              this.Get<ICurrentForumUser>(),
                                              this.Input.CategoryID)
                                          || this.Input.ParentID is > 0 && !this.IsBoardForum(this.Input.ParentID.Value)))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Checks if the forum belongs to the current board.
    /// </summary>
    /// <param name="forumId">The forum identifier.</param>
    /// <returns>Returns if the forum belongs to the current board.</returns>
    private bool IsBoardForum(int forumId)
    {
        return this.Get<IForumAdminService>().IsBoardForum(this.Get<ICurrentForumUser>(), forumId);
    }
}