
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

using SpinYaff.Types.Extensions;

namespace SpinYaff.Pages.Admin;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The BBCode Admin Edit Page.
/// </summary>
public class EditBBCodeModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditBBCodeInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="EditBBCodeModel"/> class.
    /// </summary>
    public EditBBCodeModel()
        : base("ADMIN_BBCODE_EDIT", ForumPages.Admin_EditBBCode)
    {
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_BBCODE", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_BBCodes));
    }

    /// <summary>
    /// Adds the New BB Code or saves the existing one
    /// </summary>
    public async Task<IActionResult> OnPostAddAsync()
    {
        var result = await this.Get<IBBCodeAdminService>().SaveAsync(
            this.Get<ICurrentForumUser>(),
            new SaveBBCodeCommand(
                this.Input.BBCodeId == 0 ? null : this.Input.BBCodeId,
                this.Input.Name,
                this.Input.Description,
                this.Input.OnClickJS,
                this.Input.DisplayJS,
                this.Input.EditJS,
                this.Input.DisplayCSS,
                this.Input.SearchRegEx,
                this.Input.ReplaceRegEx,
                this.Input.Variables,
                this.Input.UseModule,
                this.Input.UseToolbar,
                this.Input.ModuleClass,
                this.Input.ExecOrder));

        return result.Succeeded
                   ? this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_BBCodes)
                   : this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
    }

    /// <summary>
    /// The bind data.
    /// </summary>
    /// <param name="b">The BBCode Id</param>
    protected void BindData(int? b)
    {
        if (b is null or 0)
        {
            // a new bb code (the value of an existing bb code is shown, not always 1)
            this.Input.ExecOrder = 1;

            return;
        }

        var code = this.Get<IBBCodeAdminService>().Get(this.Get<ICurrentForumUser>(), b.Value);

        // fill the control values...
        this.Input.BBCodeId = code.ID;
        this.Input.Name = code.Name;
        this.Input.ExecOrder = code.ExecOrder;
        this.Input.Description = code.Description;
        this.Input.OnClickJS = code.OnClickJS;
        this.Input.DisplayJS = code.DisplayJS;
        this.Input.EditJS = code.EditJS;
        this.Input.DisplayCSS = code.DisplayCSS;
        this.Input.SearchRegEx = code.SearchRegex;
        this.Input.ReplaceRegEx = code.ReplaceRegex;
        this.Input.Variables = code.Variables;
        this.Input.ModuleClass = code.ModuleClass;
        this.Input.UseModule = code.UseModule ?? false;
        this.Input.UseToolbar = code.UseToolbar ?? false;
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(int? b)
    {
        this.Input = new EditBBCodeInputModel();

        var strAddEdit = b is null ? this.GetText("COMMON", "ADD") : this.GetText("COMMON", "EDIT");

        this.PageBoardContext.PageLinks.AddLink(string.Format(this.GetText("ADMIN_BBCODE_EDIT", "TITLE"), strAddEdit), string.Empty);

        this.PageTitle = string.Format(this.GetText("ADMIN_BBCODE_EDIT", "TITLE"), strAddEdit);

        this.BindData(b);

        return this.Page();
    }

    /// <summary>
    /// Only bb codes of the current board can be edited (all handlers, the id is sent by the client).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        var id = context.HandlerArguments.TryGetValue("b", out var argument) && argument is int argumentId ? argumentId : this.Input?.BBCodeId;

        // a negative id is no new item either (it was not checked and the page failed)
        if (id is not (null or 0) && !this.Get<IBBCodeAdminService>().IsBoardBBCode(this.Get<ICurrentForumUser>(), id.Value))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }
}