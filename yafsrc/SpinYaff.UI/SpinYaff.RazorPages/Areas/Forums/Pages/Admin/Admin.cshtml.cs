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

using FarsiLibrary.Core.Utils;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Core.Services;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Extensions.Data;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The Admin Index Page.
/// </summary>
public class AdminModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public AdminInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the user list.
    /// </summary>
    /// <value>The user list.</value>
    [BindProperty]
    public IList<User> UserList { get; set; }

    /// <summary>
    /// Gets or sets the active user list.
    /// </summary>
    /// <value>The active user list.</value>
    [BindProperty]
    public List<ActiveUser> ActiveUserList { get; set; }

    /// <summary>
    /// Gets or sets the active user list.
    /// </summary>
    /// <value>The active user list.</value>
    [BindProperty]
    public List<StatsData> ActiveUserIpList { get; set; }

    /// <summary>
    /// Gets or sets the update highlight.
    /// </summary>
    /// <value>The update highlight.</value>
    [TempData]
    public string UpdateHighlight { get; set; }

    /// <summary>
    /// Gets or sets the text of the running version (the version check of the removed version page).
    /// </summary>
    public string RunningVersion { get; set; }

    /// <summary>
    /// Gets or sets the text of the latest version, empty if the check failed.
    /// </summary>
    public string LatestVersion { get; set; }

    /// <summary>
    /// Gets the name of the running version.
    /// </summary>
    public string AppVersionName => this.Get<BoardInfo>().AppVersionName;

    /// <summary>
    /// Gets or sets the pageSize List.
    /// </summary>
    public SelectList UnverifiedPageSizeList { get; set; }

    /// <summary>
    /// Gets or sets the board statistics.
    /// </summary>
    public BoardStat Stats { get; set; }

    /// <summary>
    /// Gets or sets the background tasks, the running tasks first.
    /// </summary>
    public IList<IBackgroundTask> Tasks { get; set; }

    /// <summary>
    /// Gets or sets the number of failed mails of the mail queue (only for a host admin).
    /// </summary>
    public int FailedMails { get; set; }

    /// <summary>
    /// Gets or sets the end of the pause of the sending when the mail server throttles it (only for a host admin).
    /// </summary>
    public DateTime? MailsPausedUntil { get; set; }

    /// <summary>
    /// Gets the number of the running background tasks.
    /// </summary>
    public int RunningTaskCount => this.Tasks?.Count(t => t.IsRunning) ?? 0;

    /// <summary>
    /// Gets a value indicating whether the admin can approve and delete users (needs the access to the users page,
    /// every admin can open the dashboard).
    /// </summary>
    public bool CanManageUsers => this.HasPageAccess(ForumPages.Admin_Users);

    /// <summary>
    /// Gets a value indicating whether the admin can open the user editor.
    /// </summary>
    public bool CanEditUsers => this.HasPageAccess(ForumPages.Admin_EditUser);

    /// <summary>
    /// Gets a value indicating whether the admin can ban IP addresses (needs the access to the banned IPs page).
    /// </summary>
    public bool CanBanIps => this.HasPageAccess(ForumPages.Admin_BannedIps);

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminModel"/> class.
    /// </summary>
    public AdminModel()
        : base("ADMIN_ADMIN", ForumPages.Admin_Admin)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
    }

    /// <summary>
    /// Resend user approve email.
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <param name="p">The p.</param>
    /// <param name="p2">The p2.</param>
    /// <returns>A Task&lt;IActionResult&gt; representing the asynchronous operation.</returns>
    public async Task<IActionResult> OnPostResendEmailAsync(int id, int p, int p2)
    {
        if (!this.CanManageUsers)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.HostAdminPermissionsAreRequired);
        }

        // only not approved users of the board
        var result = await this.Get<IAdminDashboardService>().ResendVerificationAsync(this.Get<ICurrentForumUser>(), id);

        if (!result.Succeeded)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        await this.BindDataAsync(p, p2);

        return this.PageBoardContext.Notify(this.GetText("ADMIN_ADMIN", "MSG_MESSAGE_SEND"), MessageTypes.success);
    }

    /// <summary>
    /// Ban the ip address.
    /// </summary>
    /// <param name="mask">The mask.</param>
    /// <param name="p">The p.</param>
    /// <param name="p2">The p2.</param>
    /// <returns>A Task&lt;IActionResult&gt; representing the asynchronous operation.</returns>
    public async Task<IActionResult> OnPostBanIpAsync(string mask, int p, int p2)
    {
        if (!this.CanBanIps)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.HostAdminPermissionsAreRequired);
        }

        if (mask.IsNotSet())
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        // an address that is banned already is not banned again
        if (!await this.Get<IAdminDashboardService>().BanIpAsync(this.Get<ICurrentForumUser>(), mask))
        {
            await this.BindDataAsync(p, p2);
            return this.Page();
        }

        await this.BindDataAsync(p, p2);

        this.PageBoardContext.Notify(this.GetTextFormatted("MSG_ADDBAN_IP", mask), MessageTypes.success);

        return this.Page();
    }

    /// <summary>
    /// Delete unapproved user
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <param name="p">The p.</param>
    /// <param name="p2">The p2.</param>
    /// <returns>A Task representing the asynchronous operation.</returns>
    public async Task OnPostDeleteAsync(int id, int p, int p2)
    {
        if (!this.CanManageUsers)
        {
            await this.BindDataAsync(p, p2);
            return;
        }

        // only not approved users of this board, never the guest or an admin (the id is sent by the client)
        var user = await this.Get<IAspNetUsersHelper>().GetBoardUserAsync(id, this.PageBoardContext.PageBoardID, true);

        if (user is not null && !user.Item1.UserFlags.IsApproved && !user.Item1.UserFlags.IsGuest
            && !user.Item1.UserFlags.IsHostAdmin && !(user.Item4?.IsAdmin > 0))
        {
            await this.Get<IAspNetUsersHelper>().DeleteUserAsync(id);
        }

        await this.BindDataAsync(p, p2);
    }

    /// <summary>
    /// Approve user.
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <param name="p">The p.</param>
    /// <param name="p2">The p2.</param>
    /// <returns>A Task representing the asynchronous operation.</returns>
    public async Task OnPostApproveAsync(int id, int p, int p2)
    {
        if (!this.CanManageUsers)
        {
            await this.BindDataAsync(p, p2);
            return;
        }

        // only not approved users of the board
        await this.Get<IAdminDashboardService>().ApproveAsync(this.Get<ICurrentForumUser>(), id);

        await this.BindDataAsync(p, p2);
    }

    /// <summary>
    /// Delete all unapproved user(s).
    /// </summary>
    /// <param name="p">The p.</param>
    /// <param name="p2">The p2.</param>
    /// <returns>A Task representing the asynchronous operation.</returns>
    public async Task OnPostDeleteAllAsync(int p, int p2)
    {
        if (!this.CanManageUsers)
        {
            await this.BindDataAsync(p, p2);
            return;
        }

        var daysValueAll = this.Input.DaysOld;

        await this.Get<IAspNetUsersHelper>().DeleteAllUnapprovedAsync(this.PageBoardContext.PageBoardID, DateTime.UtcNow.AddDays(-Math.Clamp(daysValueAll.ToType<int>(), 0, 36500)));

        await this.BindDataAsync(p, p2);
    }

    /// <summary>
    /// Approve all unapproved user(s).
    /// </summary>
    /// <param name="p">The p.</param>
    /// <param name="p2">The p2.</param>
    /// <returns>A Task representing the asynchronous operation.</returns>
    public async Task OnPostApproveAllAsync(int p, int p2)
    {
        if (!this.CanManageUsers)
        {
            await this.BindDataAsync(p, p2);
            return;
        }

        await this.Get<IAspNetUsersHelper>().ApproveAllAsync(this.PageBoardContext.PageBoardID);

        await this.BindDataAsync(p, p2);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public Task OnGetAsync(int p, int p2)
    {
        return this.BindDataAsync(p, p2);
    }

    /// <summary>
    /// Called when [post].
    /// </summary>
    /// <param name="p">The p.</param>
    /// <param name="p2">The p2.</param>
    public Task OnPostAsync(int p, int p2)
    {
        return this.BindDataAsync(p, p2);
    }

    /// <summary>
    /// Checks if the admin can use an admin page (the host admin can use all pages).
    /// </summary>
    /// <param name="page">The admin page.</param>
    /// <returns>True if the page access of the admin contains the page.</returns>
    private bool HasPageAccess(ForumPages page)
    {
        return this.Get<IAdminDashboardService>().HasPageAccess(this.Get<ICurrentForumUser>(), page);
    }

    /// <summary>
    /// Counts the ip requests.
    /// </summary>
    /// <param name="ip">The ip address.</param>
    /// <returns></returns>
    public string CountRequests(string ip)
    {
        return
            $"{this.RequestCount(ip)}{this.GetText("ADMIN_ADMIN", "ACTIVE_REQUESTS")}";
    }

    /// <summary>
    /// The number of active requests of the IP address.
    /// </summary>
    /// <param name="ip">The IP address.</param>
    /// <returns>The number of requests.</returns>
    public int RequestCount(string ip)
    {
        return this.ActiveUserIpList.First(x => x.Label == ip).Data;
    }

    /// <summary>
    /// Formats the time since a task was started, e.g. 03:04:05 or 2.03:04:05 (with days).
    /// </summary>
    /// <param name="started">The start time (UTC).</param>
    /// <returns>Returns the formatted duration.</returns>
    public static string FormatDuration(DateTime started)
    {
        var elapsed = DateTime.UtcNow - started;

        if (elapsed < TimeSpan.Zero)
        {
            elapsed = TimeSpan.Zero;
        }

        return elapsed.Days > 0
                   ? $"{elapsed.Days}.{elapsed.Hours:D2}:{elapsed.Minutes:D2}:{elapsed.Seconds:D2}"
                   : $"{elapsed.Hours:D2}:{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
    }

    /// <summary>
    /// The start time of a task as unix time in milliseconds, the dashboard script updates the durations with it.
    /// </summary>
    /// <param name="started">The start time (UTC).</param>
    /// <returns>Returns the unix time in milliseconds.</returns>
    public static long StartedTimestamp(DateTime started)
    {
        return new DateTimeOffset(DateTime.SpecifyKind(started, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
    }

    /// <summary>
    /// Shows the upgrade message.
    /// </summary>
    private async Task ShowUpgradeMessageAsync()
    {
        this.RunningVersion = this.GetTextFormatted(
            "RUNNING_VERSION",
            this.Get<BoardInfo>().AppVersionName,
            this.Get<IDateTimeService>().FormatDateShort(this.Get<BoardInfo>().AppVersionDate));

        try
        {
            var version = await this.Get<IDataCache>().GetOrSetAsync(
                Constants.Cache.LatestVersion, () => this.Get<ILatestInformationService>().GetLatestVersionAsync(),
                TimeSpan.FromDays(1));

            var latestVersion = (DateTime)version.VersionDate;

            this.LatestVersion = this.GetTextFormatted(
                "LATEST_VERSION",
                (string)version.Version,
                this.Get<IDateTimeService>().FormatDateShort(latestVersion));

            if (latestVersion.ToUniversalTime().Date <= this.Get<BoardInfo>().AppVersionDate.ToUniversalTime().Date)
            {
                return;
            }

            // updateLink
            this.UpdateHighlight = version.UpgradeUrl;
        }
        catch (Exception)
        {
            this.UpdateHighlight = null;
            this.LatestVersion = null;
        }
    }

    /// <summary>
    /// Binds the active user data.
    /// </summary>
    /// <param name="p">
    /// The page index.
    /// </param>
    private void BindActiveUserData(int p)
    {
        var admin = this.Get<ICurrentForumUser>();

        this.ActiveUserList = this.Get<IAdminDashboardService>().GetActiveUsers(admin, p, this.Size);

        this.ActiveUserIpList = this.Get<IAdminDashboardService>().GetActiveIps(admin);
    }


    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task BindDataAsync(int p, int p2)
    {
        this.Input = new AdminInputModel {
                                        UnverifiedPageSize = this.PageBoardContext.PageUser.PageSize
                                    };

        this.PageSizeList = new SelectList(
            StaticDataHelper.PageEntries(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        this.UnverifiedPageSizeList = new SelectList(
            StaticDataHelper.PageEntries(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        await this.ShowUpgradeMessageAsync();

        await this.BindUnverifiedUsersAsync(p2);

        // get stats for current board
        var data = await this.Get<IAdminDashboardService>().GetStatsAsync(this.Get<ICurrentForumUser>());

        this.Stats = data;

        this.Input.NumCategories = data.Categories;
        this.Input.NumForums = data.Forums;
        this.Input.NumTopics = $"{data.Topics:N0}";
        this.Input.NumPosts = $"{data.Posts:N0}";
        this.Input.NumUsers = $"{data.Users:N0}";

        var span = DateTime.UtcNow - data.BoardStart;
        double days = span.Days;

        this.Input.BoardStart = this.Get<IDateTimeService>().FormatDateTimeTopic(
            this.PageBoardContext.BoardSettings.UseFarsiCalender
                ? PersianDateConverter.ToPersianDate(data.BoardStart)
                : data.BoardStart);

        this.Input.BoardStartAgo = data.BoardStart;

        if (days < 1)
        {
            days = 1;
        }

        this.Input.DayPosts = $"{data.Posts / days:N2}";
        this.Input.DayTopics = $"{data.Topics / days:N2}";
        this.Input.DayUsers = $"{data.Users / days:N2}";

        var databaseSize = await this.Get<IAdminDashboardService>().GetDatabaseSizeAsync();

        this.Input.DBSize = databaseSize.HasValue
                                ? $"{databaseSize} MB"
                                : this.GetText("ADMIN_ADMIN", "ERROR_DATABASESIZE");

        this.BindActiveUserData(p);

        this.Tasks = [.. this.Get<ITaskModuleManager>().TaskManagerSnapshot.Values
                          .OrderByDescending(t => t.IsRunning).ThenBy(t => t.TaskName)];

        // the mail queue (the mails of all boards) is a host page
        (this.FailedMails, this.MailsPausedUntil) =
            await this.Get<IMailQueueAdminService>().GetWarningsAsync(this.Get<ICurrentForumUser>());
    }

    /// <summary>
    /// Bind unverified users.
    /// </summary>
    /// <param name="p2">
    /// The page index.
    /// </param>
    private async Task BindUnverifiedUsersAsync(int p2)
    {
        // the newest accounts first (a new registration was on the last page)
        var unverifiedUsers = await this.Get<IAdminDashboardService>().GetUnapprovedUsersAsync(this.Get<ICurrentForumUser>());

        var pager = new Paging {
                                   CurrentPageIndex = p2 - 1,
                                   PageSize = this.Input.UnverifiedPageSize,
                                   Count = unverifiedUsers.Count
                               };

        this.Input.UnverifiedCount = unverifiedUsers.Count;

        // bind list
        this.UserList = unverifiedUsers.GetPaged(pager);
    }
}