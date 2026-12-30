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
using System.Text;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Extensions.Data;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Objects;

/// <summary>
/// The Admin Database Maintenance Page
/// </summary>
public class ReIndexModel : AdminPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReIndexModel"/> class.
    /// </summary>
    public ReIndexModel()
        : base("ADMIN_REINDEX", ForumPages.Admin_ReIndex)
    {
    }

    /// <summary>
    /// Only the host admin can use this page: it works on the whole database (all boards),
    /// it can't be granted to the admins of a board.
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
    /// Gets or sets the index statistics.
    /// </summary>
    /// <value>The index statistics.</value>
    [BindProperty]
    public string IndexStatistics { get; set; }

    /// <summary>
    /// Gets or sets the recovery modes.
    /// </summary>
    /// <value>The recovery modes.</value>
    public List<SelectListItem> RecoveryModes { get; set; }

    /// <summary>
    /// Gets or sets the recovery mode.
    /// </summary>
    /// <value>The recovery mode.</value>
    [BindProperty]
    public string RecoveryMode { get; set; }

    /// <summary>
    /// Gets or sets the name of the database server (e.g. Microsoft SQL Server).
    /// </summary>
    public string ServerName { get; set; }

    /// <summary>
    /// Gets or sets the size of the database in MB, null if it is not known.
    /// </summary>
    public int? DatabaseSize { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the database has a recovery mode (only SQL Server).
    /// </summary>
    public bool SupportsRecoveryMode { get; set; }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_REINDEX", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public Task OnGetAsync()
    {
        return this.BindDataAsync();
    }

    /// <summary>
    /// Gets the stats click.
    /// </summary>
    public async Task OnPostGetStatsAsync()
    {
        await this.BindDataAsync();

        var result = await this.Get<IMaintenanceService>().GetFragmentationInfoAsync(this.Get<ICurrentForumUser>());

        this.IndexStatistics = result.Succeeded ? result.Value : this.Localization.GetErrorText(result.Error);
    }

    /// <summary>
    /// Sets the Recovery mode
    /// </summary>
    public async Task<IActionResult> OnPostRecoveryModeAsync()
    {
        await this.BindDataAsync();

        this.IndexStatistics = string.Empty;

        var result = await this.Get<IMaintenanceService>().ChangeRecoveryModeAsync(
                         this.Get<ICurrentForumUser>(),
                         this.RecoveryMode);

        return this.NotifyResult(result);
    }

    /// <summary>
    /// Re-indexing the Database
    /// </summary>
    public async Task<IActionResult> OnPostReIndexAsync()
    {
        await this.BindDataAsync();

        this.IndexStatistics = string.Empty;

        return this.NotifyResult(await this.Get<IMaintenanceService>().ReIndexAsync(this.Get<ICurrentForumUser>()));
    }

    /// <summary>
    /// Mod By Touradg (herman_herman) 2009/10/19
    /// Shrinking Database
    /// </summary>
    public async Task<IActionResult> OnPostShrinkAsync()
    {
        await this.BindDataAsync();

        var shrink = await this.Get<IMaintenanceService>().ShrinkAsync(this.Get<ICurrentForumUser>());

        if (!shrink.Succeeded)
        {
            return this.PageBoardContext.Notify(this.Localization.GetErrorText(shrink.Error), shrink.Severity);
        }

        this.IndexStatistics = string.Empty;

        // the size after the shrink
        await this.BindDataAsync();

        // no size: the database user can't read it
        var result = this.DatabaseSize.HasValue
                         ? this.GetTextFormatted("INDEX_SHRINK", this.DatabaseSize.Value)
                         : "Done";

        // MySQL: the number of tables or their errors
        return this.PageBoardContext.Notify(
            shrink.Value.Output.IsSet() ? $"{shrink.Value.Output}. {result}" : result,
            MessageTypes.success);
    }

    /// <summary>
    /// Shows the output of an operation of the database ("Done" without output) or the error.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <returns>The page with the message.</returns>
    private IActionResult NotifyResult(ServiceResult<string> result)
    {
        if (!result.Succeeded)
        {
            return this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        var message = result.Value.IsSet() ? result.Value : "Done";

        return this.PageBoardContext.Notify(message, MessageTypes.success);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task BindDataAsync()
    {
        var host = this.Get<ICurrentForumUser>();

        (this.ServerName, this.SupportsRecoveryMode) = this.Get<IMaintenanceService>().GetServerInfo(host);

        this.DatabaseSize = await this.Get<IMaintenanceService>().GetDatabaseSizeAsync(host);

        this.RecoveryModes = [
            new SelectListItem(this.GetText("ADMIN_REINDEX", "RECOVERY1"), "FULL", true),
            new SelectListItem(this.GetText("ADMIN_REINDEX", "RECOVERY2"), "SIMPLE"),
            new SelectListItem(this.GetText("ADMIN_REINDEX", "RECOVERY3"), "BULK_LOGGED")
        ];
    }
}