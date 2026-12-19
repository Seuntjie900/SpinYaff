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

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The Admin Banned Emails Page.
/// </summary>
public class BannedEmailsModel : AdminPage
{
    /// <summary>
    /// Gets or sets the list.
    /// </summary>
    /// <value>The list.</value>
    [BindProperty]
    public List<BannedEmail> List { get; set; }

    /// <summary>
    /// Gets or sets the number of the entries (of the search) for the pager.
    /// </summary>
    public int TotalRows { get; set; }

    /// <summary>
    /// Gets or sets the value to test against the bans.
    /// </summary>
    [BindProperty]
    public string TestInput { get; set; }

    /// <summary>
    /// Gets or sets the test box (which bans match the tested value).
    /// </summary>
    public BanTestBox TestBox { get; set; }

    /// <summary>
    /// Gets or sets the search input.
    /// </summary>
    /// <value>The search input.</value>
    [BindProperty]
    public string SearchInput { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="BannedEmailsModel"/> class.
    /// </summary>
    public BannedEmailsModel()
        : base("ADMIN_BANNEDEMAIL", ForumPages.Admin_BannedEmails)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_BANNEDEMAIL", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public void OnGet()
    {
        this.BindData();
    }

    /// <summary>
    /// Delete Item.
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await this.Get<IBanAdminService>().DeleteAsync<BannedEmail>(this.Get<ICurrentForumUser>(), id);

        this.SearchInput = string.Empty;

        this.BindData();

        return this.PageBoardContext.Notify(
            this.GetText("ADMIN_BANNEDEMAIL", "MSG_REMOVEBAN_EMAIL"),
            MessageTypes.success);
    }

    /// <summary>
    /// Opens the import dialog.
    /// </summary>
    /// <returns>PartialViewResult.</returns>
    public PartialViewResult OnGetImport()
    {
        return new PartialViewResult {
                                         ViewName = "Dialogs/BannedEmailImport",
                                         ViewData = new ViewDataDictionary<ImportModal>(
                                             this.ViewData,
                                             new ImportModal())
                                     };
    }

    /// <summary>
    /// Opens the add new Entry dialog.
    /// </summary>
    /// <returns>PartialViewResult.</returns>
    public PartialViewResult OnGetAdd()
    {
        return new PartialViewResult {
                                         ViewName = "Dialogs/BannedEmailEdit",
                                         ViewData = new ViewDataDictionary<BannedEmailEditModal>(
                                             this.ViewData,
                                             new BannedEmailEditModal { Id = 0 })
                                     };
    }

    /// <summary>
    /// Opens the edit dialog.
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <returns>PartialViewResult.</returns>
    public PartialViewResult OnGetEdit(int id)
    {
        // Edit
        var banned = this.Get<IBanAdminService>().Get<BannedEmail>(this.Get<ICurrentForumUser>(), id) ?? new BannedEmail();

        return new PartialViewResult {
                                         ViewName = "Dialogs/BannedEmailEdit",
                                         ViewData = new ViewDataDictionary<BannedEmailEditModal>(
                                             this.ViewData,
                                             new BannedEmailEditModal {
                                                                          Id = banned.ID,
                                                                          Mask = banned.Mask, BanReason = banned.Reason
                                                                      })
                                     };
    }

    /// <summary>
    /// Handles the Click event of the Search control.
    /// </summary>
    public void OnPostSearch()
    {
        this.BindData();
    }

    /// <summary>
    /// Clear Search
    /// </summary>
    public void OnPostClear()
    {
        this.SearchInput = string.Empty;
        // the field shows the posted value of the model state (the search stayed in the field)
        this.ModelState.Remove(nameof(this.SearchInput));
        this.BindData();
    }

    /// <summary>
    /// The page size on selected index changed.
    /// </summary>
    public void OnPost()
    {
        this.BindData();
    }

    /// <summary>
    /// Export Banned Email(s)
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostExportAsync()
    {
        var file = await this.Get<IBanAdminService>().ExportAsync<BannedEmail>(this.Get<ICurrentForumUser>());

        return this.File(file, "application/vnd.text", "BannedEmailsExport.txt");
    }

    /// <summary>
    /// Shows the bans that match the tested value (like the ban check: not case sensitive).
    /// </summary>
    public IActionResult OnPostTest()
    {
        this.BindData();

        var value = this.TestInput?.Trim();

        if (value.IsSet())
        {
            this.TestBox.Value = value;
            this.TestBox.Matches = this.Get<IBanAdminService>().Test<BannedEmail>(this.Get<ICurrentForumUser>(), value);
        }

        return this.Page();
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private void BindData()
    {
        this.PageSizeList = new SelectList(
            StaticDataHelper.PageEntries(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        var bans = this.Get<IBanAdminService>().GetPaged<BannedEmail>(
            this.Get<ICurrentForumUser>(),
            this.SearchInput,
            this.PageBoardContext.PageIndex,
            this.Size);

        // the search finds the entries that contain the text, the pager counts them
        this.List = bans.Items;
        this.TotalRows = bans.TotalRows;

        this.TestBox = new BanTestBox { Placeholder = this.GetText("ADMINMENU", "SPAM_TEST_EMAIL") };
    }
}