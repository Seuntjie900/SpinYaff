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
using System.Xml.Linq;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;

/// <summary>
/// The Admin BBCode Page.
/// </summary>
public class BBCodesModel : AdminPage
{
    /// <summary>
    /// Gets or sets the list.
    /// </summary>
    /// <value>The list.</value>
    [BindProperty]
    public List<BBCode> List { get; set; }

    /// <summary>
    /// Gets or sets the names of the BBCode extensions of the forum (they can be restored).
    /// </summary>
    public List<string> DefaultNames { get; set; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="BBCodesModel"/> class.
    /// </summary>
    public BBCodesModel()
        : base("ADMIN_BBCODE", ForumPages.Admin_BBCodes)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_BBCODE", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet()
    {
        this.BindData();

        return this.Page();
    }

    /// <summary>
    /// Exports the selected list.
    /// </summary>
    public async Task<IActionResult> OnPostExportAsync()
    {
        var codeIDs = this.List.Where(x => x.Selected).Select(x => x.ID).ToList();

        // export this list as XML...
        var result = await this.Get<IBBCodeAdminService>().ExportAsync(this.Get<ICurrentForumUser>(), codeIDs);

        if (result.Succeeded)
        {
            return this.File(result.Value, "application/xml", "BBCodeExport.xml");
        }

        this.BindData();

        return this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
    }

    /// <summary>
    /// Delete entry.
    /// </summary>
    /// <param name="b">The b.</param>
    public async Task<IActionResult> OnPostDeleteAsync(int b)
    {
        var result = await this.Get<IBBCodeAdminService>().DeleteAsync(this.Get<ICurrentForumUser>(), b);

        this.BindData();

        return result.Succeeded
                   ? this.Page()
                   : this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
    }

    /// <summary>
    /// Restores a BBCode extension to the version of the forum (BBCodeExtensions.xml).
    /// </summary>
    /// <param name="b">The id of the extension.</param>
    public async Task<IActionResult> OnPostRestoreAsync(int b)
    {
        var result = await this.Get<IBBCodeAdminService>().RestoreAsync(this.Get<ICurrentForumUser>(), b);

        this.BindData();

        return result.Succeeded
                   ? this.PageBoardContext.Notify(this.GetTextFormatted("MSG_RESTORED", result.Value), MessageTypes.success)
                   : this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
    }

    /// <summary>
    /// The page size on selected index changed.
    /// </summary>
    public void OnPost()
    {
        this.BindData();
    }

    /// <summary>
    /// Opens the import dialog.
    /// </summary>
    /// <returns>PartialViewResult.</returns>
    public PartialViewResult OnGetImport()
    {
        return new PartialViewResult
               {
                   ViewName = "Dialogs/BBCodeImport",
                   ViewData = new ViewDataDictionary<ImportModal>(
                       this.ViewData,
                       new ImportModal())
               };
    }

    /// <summary>
    /// The bind data.
    /// </summary>
    private void BindData()
    {
        this.PageSizeList = new SelectList(StaticDataHelper.PageEntries(), nameof(SelectListItem.Value), nameof(SelectListItem.Text));

        var list = this.Get<IBBCodeAdminService>().ListPaged(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageIndex,
            this.Size);

        this.List = list;

        this.DefaultNames = this.Get<IBBCodeAdminService>().GetDefaultNames();

        this.ClearPostedList(nameof(this.List));
    }
}