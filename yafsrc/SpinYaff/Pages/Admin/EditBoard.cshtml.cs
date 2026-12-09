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

using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// Admin Edit Board Page
/// </summary>
public class EditBoardModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditBoardInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the cultures.
    /// </summary>
    /// <value>The cultures.</value>
    public SelectList Cultures { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="EditBoardModel"/> class.
    /// </summary>
    public EditBoardModel()
        : base("ADMIN_EDITBOARD", ForumPages.Admin_EditBoard)
    {
    }

    /// <summary>
    /// Only the host admin can use this page (like the list of the boards): it creates boards
    /// and changes any board, it can't be granted to the admins of a board.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (!this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_BOARDS", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Boards));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITBOARD", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(int b)
    {
        this.Input = new EditBoardInputModel();

        this.BindCultures(this.PageBoardContext.BoardSettings.Culture);

        if (b > 0)
        {
            var host = this.Get<ICurrentForumUser>();

            var board = this.Get<IBoardAdminService>().Get(host, b);

            if (board is null)
            {
                return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            }

            this.Input.Id = board.ID;

            this.Input.Name = board.Name;
            this.Input.Description = board.Description;

            // the culture of the edited board (not of the current board)
            var culture = this.Get<IBoardAdminService>().GetCulture(host, board.ID);

            if (culture.IsSet())
            {
                this.BindCultures(culture);
            }
        }
        else
        {
            this.Input.UserName = this.AspNetUser.UserName;
            this.Input.UserEmail = this.AspNetUser.Email;
        }

        return this.Page();
    }

    /// <summary>
    /// Save Current board / Create new Board
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // the page is shown again with a warning
        this.BindCultures(this.Input.Culture);

        var result = await this.Get<IBoardAdminService>().SaveAsync(
            this.Get<ICurrentForumUser>(),
            new SaveBoardCommand(
                this.Input.Id == 0 ? null : this.Input.Id,
                this.Input.Name,
                this.Input.Description,
                this.Input.Culture,
                this.Input.CreateAdminUser,
                this.Input.UserName,
                this.Input.UserEmail,
                this.Input.UserPass1,
                this.Input.UserPass2));

        if (result.Failure == ServiceFailure.AccessDenied)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (!result.Succeeded)
        {
            return this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        // Done
        this.PageBoardContext.BoardSettings = null;

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Boards);
    }

    /// <summary>
    /// Binds the cultures.
    /// </summary>
    /// <param name="selectedCulture">The selected culture.</param>
    private void BindCultures(string selectedCulture)
    {
        this.Cultures = new SelectList(
            StaticDataHelper.Cultures().OrderBy(x => x.CultureNativeName),
            "CultureTag",
            "CultureNativeName",
            selectedCulture);
    }
}
