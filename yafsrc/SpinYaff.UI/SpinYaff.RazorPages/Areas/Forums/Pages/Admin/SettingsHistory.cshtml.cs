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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// The history of the settings (upstream YAF.NET b865506df9): who changed which setting when, with a revert of a version
/// or a setting.
/// </summary>
public partial class SettingsHistoryModel : AdminPage
{
    /// <summary>
    /// The versions of a page.
    /// </summary>
    public const int PageSize = 20;

    /// <summary>
    /// The length from which a value is shown as a block.
    /// </summary>
    private const int LongValue = 80;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsHistoryModel"/> class.
    /// </summary>
    public SettingsHistoryModel()
        : base("ADMIN_SETTINGSHISTORY", ForumPages.Admin_SettingsHistory)
    {
    }

    /// <summary>
    /// Gets or sets the search (a part of the name of a setting).
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string Q { get; set; }

    /// <summary>
    /// Gets or sets the versions with their changes.
    /// </summary>
    public List<(SettingsVersion Version, List<SettingsChange> Changes)> Versions { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of all versions.
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// Gets or sets the users who saved the versions.
    /// </summary>
    public Dictionary<int, User> Users { get; set; } = [];

    /// <summary>
    /// Gets or sets the versions the reverts restored.
    /// </summary>
    public Dictionary<int, SettingsVersion> Reverted { get; set; } = [];

    /// <summary>
    /// Gets or sets the names of the boards (a host admin with more than one board).
    /// </summary>
    public Dictionary<int, string> Boards { get; set; } = [];

    /// <summary>
    /// Gets the label of a setting (its property name with spaces).
    /// </summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns>The label.</returns>
    public static string Label(string name)
    {
        var propertyName = SettingsHistoryHelper.GetProperty(name)?.Name ?? name;

        return WordStart().Replace(propertyName, " $1").Trim();
    }

    /// <summary>
    /// Gets the html of a value (a secret is hidden, a bool and an enum by their names).
    /// </summary>
    /// <param name="name">The name of the setting.</param>
    /// <param name="value">The value.</param>
    /// <returns>The html.</returns>
    public string DisplayValue(string name, string value)
    {
        if (SettingsHistoryHelper.IsSecret(name))
        {
            return $"<em class=\"text-body-secondary\">{this.GetText("ADMIN_SETTINGSHISTORY", "HIDDEN")}</em>";
        }

        if (value.IsNotSet())
        {
            return $"<em class=\"text-body-secondary\">{this.GetText("ADMIN_SETTINGSHISTORY", "EMPTY_VALUE")}</em>";
        }

        var type = SettingsHistoryHelper.GetProperty(name)?.PropertyType;

        if (type == typeof(bool))
        {
            var on = value is "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);

            return this.GetText("COMMON", on ? "YES" : "NO");
        }

        if (type is { IsEnum: true } && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
                                     && Enum.IsDefined(type, number))
        {
            return WebUtility.HtmlEncode(Enum.GetName(type, number));
        }

        var encoded = WebUtility.HtmlEncode(value);

        return value.Length > LongValue || value.Contains('\n')
                   ? $"<pre class=\"settings-value mb-0\">{encoded}</pre>"
                   : $"<code class=\"settings-value\">{encoded}</code>";
    }

    /// <summary>
    /// Gets the name of the page that saved a version.
    /// </summary>
    /// <param name="source">The page.</param>
    /// <returns>The name.</returns>
    public string SourceName(string source)
    {
        if (source.IsNotSet())
        {
            return string.Empty;
        }

        return this.GetText(
            "ADMINMENU",
            source == nameof(ForumPages.Admin_Settings) ? "ADMIN_BOARDSETTINGS" : source.ToUpperInvariant());
    }

    /// <summary>
    /// Shows the history.
    /// </summary>
    public void OnGet()
    {
        var page = this.Get<ISettingsHistoryService>().GetVersions(
            this.Get<ICurrentForumUser>(),
            this.Q,
            this.PageBoardContext.PageIndex,
            PageSize);

        this.Versions = page.Versions;
        this.Count = page.Total;
        this.Users = page.Users;
        this.Reverted = page.Reverted;
        this.Boards = page.Boards;
    }

    /// <summary>
    /// Reverts a version or one setting of it.
    /// </summary>
    /// <param name="id">The version.</param>
    /// <param name="name">The setting, or <see langword="null"/> for all of the version.</param>
    /// <returns>The page.</returns>
    public IActionResult OnPostRevert(int id, string name = null)
    {
        var (restored, skipped) = this.Get<ISettingsHistoryService>().Revert(this.Get<ICurrentForumUser>(), id, name);

        if (restored.Count > 0)
        {
            this.PageBoardContext.SessionNotify(
                string.Format(CultureInfo.CurrentCulture, this.GetText("ADMIN_SETTINGSHISTORY", "RESTORED"), restored.Count),
                MessageTypes.success);
        }

        if (skipped.Count > 0)
        {
            this.PageBoardContext.SessionNotify(
                string.Format(CultureInfo.CurrentCulture, this.GetText("ADMIN_SETTINGSHISTORY", "SKIPPED"), string.Join(", ", skipped.Select(Label))),
                MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_SettingsHistory, new { q = this.Q });
    }

    /// <inheritdoc />
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex().AddLink(this.GetText("ADMIN_SETTINGSHISTORY", "TITLE"));
    }

    /// <summary>
    /// The start of a word in a property name.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex("(?<=[a-z0-9])([A-Z])")]
    private static partial Regex WordStart();
}
