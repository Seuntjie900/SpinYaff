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
using Microsoft.Extensions.Logging;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The Admin Banned IP Page.
/// </summary>
public class BannedIpsModel : AdminPage
{
    /// <summary>
    /// Gets or sets the list.
    /// </summary>
    /// <value>The list.</value>
    [BindProperty]
    public List<BannedIP> List { get; set; }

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
    /// Initializes a new instance of the <see cref="BannedIpsModel"/> class.
    /// </summary>
    public BannedIpsModel()
        : base("ADMIN_BANNEDIP", ForumPages.Admin_BannedIps)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_BANNEDIP", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public void OnGet()
    {
         this.BindData();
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
    /// Export Banned IP(s)
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostExportAsync()
    {
        var file = await this.Get<IBanAdminService>().ExportAsync<BannedIP>(this.Get<ICurrentForumUser>());

        return this.File(file, "application/vnd.text", "BannedIpsExport.txt");
    }

    /// <summary>
    /// Delete Item.
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        // only bans of the board (a lifted ban is logged by the service)
        var ipAddress = await this.Get<IBanAdminService>().DeleteAsync<BannedIP>(this.Get<ICurrentForumUser>(), id);

        if (ipAddress is null)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.SearchInput = string.Empty;

        this.BindData();

        return this.PageBoardContext.Notify(this.GetTextFormatted("MSG_REMOVEBAN_IP", ipAddress), MessageTypes.success);
    }

    /// <summary>
    /// Opens the import dialog.
    /// </summary>
    /// <returns>PartialViewResult.</returns>
    public PartialViewResult OnGetImport()
    {
        return new PartialViewResult
               {
                   ViewName = "Dialogs/BannedIpImport",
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
                                         ViewName = "Dialogs/BannedIpEdit",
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
        var banned = this.Get<IBanAdminService>().Get<BannedIP>(this.Get<ICurrentForumUser>(), id) ?? new BannedIP();

        return new PartialViewResult
               {
                   ViewName = "Dialogs/BannedIpEdit",
                   ViewData = new ViewDataDictionary<BannedEmailEditModal>(
                       this.ViewData,
                       new BannedEmailEditModal
                       {
                           Id = banned.ID,
                           Mask = banned.Mask, BanReason = banned.Reason
                       })
               };
    }

    /// <summary>
    /// Import most recent Ip Addresses from AbuseIpDb.com
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostImportMostRecentAsync()
    {
        if (this.PageBoardContext.BoardSettings.AbuseIpDbApiKey.IsNotSet())
        {
            this.BindData();

            return this.Page();
        }

        var result = await this.Get<IBanAdminService>().ImportAbuseIpDbBlackListAsync(this.Get<ICurrentForumUser>());

        this.BindData();

        if (!result.Succeeded)
        {
            return this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        var importedCount = result.Value;

        return this.PageBoardContext.Notify(importedCount > 0
            ? string.Format(this.GetText("ADMIN_BANNEDIP_IMPORT", "IMPORT_SUCESS"), importedCount)
            : this.GetText("ADMIN_BANNEDIP_IMPORT", "IMPORT_NOTHING"), MessageTypes.success);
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
            this.TestBox.Matches = this.Get<IBanAdminService>().Test<BannedIP>(this.Get<ICurrentForumUser>(), value);
        }

        return this.Page();
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private void BindData()
    {
        this.PageSizeList = new SelectList(StaticDataHelper.PageEntries(), nameof(SelectListItem.Value), nameof(SelectListItem.Text));

        var bans = this.Get<IBanAdminService>().GetPaged<BannedIP>(
            this.Get<ICurrentForumUser>(),
            this.SearchInput,
            this.PageBoardContext.PageIndex,
            this.Size);

        // the search finds the entries that contain the text, the pager counts them
        this.List = bans.Items;
        this.TotalRows = bans.TotalRows;

        this.TestBox = new BanTestBox { Placeholder = this.GetText("ADMINMENU", "SPAM_TEST_IP") };
    }
}