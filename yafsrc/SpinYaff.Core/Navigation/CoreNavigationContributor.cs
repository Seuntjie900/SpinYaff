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

namespace SpinYaff.Core.Navigation;

using System.Collections.Generic;

using SpinYaff.Types.Navigation;

/// <summary>
/// The entries of the forum in the admin menu and the host menu (the same entries, order, icons and texts as the
/// menus had before they were built from the navigation entries). The main navigation and the user menu keep their
/// entries in their partial views; the entries of extensions are added after them.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class CoreNavigationContributor(IServiceLocator serviceLocator) : INavigationContributor, IHaveServiceLocator
{
    /// <summary>
    /// The sections of the admin menu.
    /// </summary>
    public const string AdminSettings = "Settings", AdminSpamProtection = "SpamProtection",
        AdminUsersAndRoles = "UsersAndRoles", AdminMaintenance = "Maintenance";

    /// <summary>
    /// The sections of the host menu.
    /// </summary>
    public const string HostSettings = "HostSettings", HostDatabase = "Database";

    /// <summary>
    /// The localization page of the menus.
    /// </summary>
    private const string Menu = "ADMINMENU";

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public IEnumerable<NavSection> GetSections()
    {
        return
        [
            new(NavMenu.Admin, AdminSettings, 10, Menu, "SETTINGS", "cogs"),
            new(NavMenu.Admin, AdminSpamProtection, 20, Menu, "Spam_Protection", "shield-alt"),
            new(NavMenu.Admin, AdminUsersAndRoles, 30, Menu, "UsersandRoles", "users"),
            new(NavMenu.Admin, AdminMaintenance, 40, Menu, "Maintenance", "toolbox"),
            new(NavMenu.Host, HostSettings, 10, Menu, "ADMIN_HOSTSETTINGS", "cogs"),
            new(NavMenu.Host, HostDatabase, 50, Menu, "Database", "database")
        ];
    }

    /// <inheritdoc />
    public IEnumerable<NavItem> GetItems(ICurrentForumUser user)
    {
        return [.. AdminItems(), .. this.HostItems()];
    }

    /// <summary>
    /// An entry of the admin menu.
    /// </summary>
    private static NavItem Admin(string section, int order, ForumPages page, string tag, string icon, params ForumPages[] activeFor) =>
        new(NavMenu.Admin, section, order, PageKey.From(page), Menu, tag, icon)
            {
                ActiveFor = [.. activeFor.Select(PageKey.From)]
            };

    /// <summary>
    /// An entry of the host menu.
    /// </summary>
    private static NavItem Host(string section, int order, ForumPages page, string tag, string icon, params ForumPages[] activeFor) =>
        new(NavMenu.Host, section, order, PageKey.From(page), Menu, tag, icon)
            {
                ActiveFor = [.. activeFor.Select(PageKey.From)]
            };

    /// <summary>
    /// An entry of the host settings: a tab of the host settings page, active on the page of the tab.
    /// </summary>
    private static NavItem HostSetting(int order, string tab, ForumPages tabPage, string tag, string icon) =>
        new(NavMenu.Host, HostSettings, order, PageKey.From(ForumPages.Admin_HostSettings), "ADMIN_HOSTSETTINGS", tag, icon)
            {
                RouteValues = new { tab }, ActiveOnPage = false, ActiveFor = [PageKey.From(tabPage)]
            };

    /// <summary>
    /// The entries of the admin menu.
    /// </summary>
    private static IEnumerable<NavItem> AdminItems()
    {
        yield return Admin(string.Empty, 0, ForumPages.Admin_Admin, "ADMIN_ADMIN", "tachometer-alt");
        yield return Admin(string.Empty, 1, ForumPages.Admin_CommunityHealth, "ADMIN_COMMUNITYHEALTH", "heart-pulse");

        // settings
        yield return Admin(AdminSettings, 10, ForumPages.Admin_BoardAnnouncement, "admin_BoardAnnouncement", "bullhorn");
        yield return Admin(AdminSettings, 20, ForumPages.Admin_Settings, "admin_boardsettings", "cogs") with { CssClass = "dropdown" };
        yield return Admin(AdminSettings, 25, ForumPages.Admin_SettingsHistory, "ADMIN_SETTINGSHISTORY", "clock-rotate-left");
        yield return Admin(AdminSettings, 30, ForumPages.Admin_Forums, "admin_forums", "layer-group", ForumPages.Admin_EditForum, ForumPages.Admin_EditCategory);
        yield return Admin(AdminSettings, 40, ForumPages.Admin_ReplaceWords, "admin_replacewords", "spell-check");
        yield return Admin(AdminSettings, 50, ForumPages.Admin_BBCodes, "admin_bbcode", "plug", ForumPages.Admin_EditBBCode);

        // spam protection
        yield return Admin(AdminSpamProtection, 10, ForumPages.Admin_SpamLog, "admin_spamlog", "book");
        yield return Admin(AdminSpamProtection, 20, ForumPages.Admin_SpamWords, "admin_SpamWords", "comment-slash");
        yield return Admin(AdminSpamProtection, 30, ForumPages.Admin_BannedEmails, "admin_BannedEmail", "at");
        yield return Admin(AdminSpamProtection, 40, ForumPages.Admin_BannedIps, "admin_BannedIp", "network-wired");
        yield return Admin(AdminSpamProtection, 50, ForumPages.Admin_BannedNames, "admin_BannedName", "user-slash");
        yield return Admin(AdminSpamProtection, 60, ForumPages.Admin_BannedUserAgents, "ADMIN_BANNED_USERAGENTS", "user-secret");
        yield return Admin(AdminSpamProtection, 70, ForumPages.Admin_BannedCountries, "ADMIN_BANNED_COUNTRIES", "globe");

        // users and roles
        yield return Admin(AdminUsersAndRoles, 10, ForumPages.Admin_ProfileDefinitions, "admin_ProfileDefinitions", "id-card");
        yield return Admin(AdminUsersAndRoles, 20, ForumPages.Admin_AccessMasks, "admin_AccessMasks", "universal-access", ForumPages.Admin_EditAccessMask);
        yield return Admin(AdminUsersAndRoles, 25, ForumPages.Admin_AccessCheck, "admin_AccessCheck", "user-check");
        yield return Admin(AdminUsersAndRoles, 30, ForumPages.Admin_Groups, "admin_Groups", "users", ForumPages.Admin_EditGroup);
        yield return Admin(AdminUsersAndRoles, 40, ForumPages.Admin_Users, "admin_Users", "users", ForumPages.Admin_EditUser);
        yield return Admin(AdminUsersAndRoles, 50, ForumPages.Admin_Ranks, "admin_Ranks", "graduation-cap", ForumPages.Admin_EditRank);
        yield return Admin(AdminUsersAndRoles, 60, ForumPages.Admin_Medals, "admin_Medals", "medal", ForumPages.Admin_EditMedal);
        yield return Admin(AdminUsersAndRoles, 70, ForumPages.Admin_Achievements, "admin_Achievements", "trophy", ForumPages.Admin_EditAchievement);
        yield return Admin(AdminUsersAndRoles, 80, ForumPages.Admin_Mail, "admin_Mail", "envelope");
        yield return Admin(AdminUsersAndRoles, 90, ForumPages.Admin_Digest, "admin_Digest", "envelope");

        // maintenance
        yield return Admin(AdminMaintenance, 10, ForumPages.Admin_Attachments, "admin_Attachments", "paperclip");
        yield return Admin(AdminMaintenance, 20, ForumPages.Admin_Tags, "admin_Tags", "tags");
        yield return Admin(AdminMaintenance, 30, ForumPages.Admin_Prune, "admin_Prune", "trash");
        yield return Admin(AdminMaintenance, 40, ForumPages.Admin_Restore, "admin_Restore", "trash-restore");
        yield return Admin(AdminMaintenance, 50, ForumPages.Admin_Pm, "admin_Pm", "envelope-square");
        yield return Admin(AdminMaintenance, 60, ForumPages.Admin_EventLog, "admin_EventLog", "book");
    }

    /// <summary>
    /// The entries of the host menu.
    /// </summary>
    private IEnumerable<NavItem> HostItems()
    {
        // host settings: the tabs of the host settings page
        yield return HostSetting(10, "ServerInfo", ForumPages.Host_ServerInfo, "HEADER_SERVER_INFO", "server");
        yield return HostSetting(20, "Setup", ForumPages.Host_Setup, "HEADER_SETUP", "gears");
        yield return HostSetting(30, "Features", ForumPages.Host_Features, "HOST_FEATURES", "wand-sparkles");
        yield return HostSetting(40, "Display", ForumPages.Host_Display, "HOST_DISPLAY", "display");
        yield return HostSetting(50, "Adverts", ForumPages.Host_Adverts, "HOST_ADVERTS", "rectangle-ad");
        yield return HostSetting(60, "Permission", ForumPages.Host_Permission, "HOST_PERMISSION", "user-lock");
        yield return HostSetting(70, "Avatars", ForumPages.Host_Avatars, "HOST_AVATARS", "user-tie");
        yield return HostSetting(80, "Cache", ForumPages.Host_Cache, "HOST_CACHE", "memory");
        yield return HostSetting(90, "Search", ForumPages.Host_Search, "HOST_SEARCH", "magnifying-glass");
        yield return HostSetting(100, "Log", ForumPages.Host_Log, "HOST_LOG", "book");

        yield return Host(string.Empty, 20, ForumPages.Admin_Boards, "ADMIN_BOARDS", "globe", ForumPages.Admin_EditBoard);
        yield return Host(string.Empty, 30, ForumPages.Admin_PageAccessList, "ADMIN_PAGEACCESSLIST", "building", ForumPages.Admin_PageAccessEdit);

        // the language files are used by all boards
        yield return Host(string.Empty, 40, ForumPages.Admin_Languages, "admin_Languages", "language", ForumPages.Admin_EditLanguage);

        // database
        yield return Host(HostDatabase, 10, ForumPages.Admin_ReIndex, "admin_ReIndex", "database");
        yield return Host(HostDatabase, 20, ForumPages.Admin_RunSql, "admin_RunSql", "database");

        // only when a backup can be made (e.g. not on a shared hosting without a backup folder that SQL Server and the
        // application share)
        yield return Host(HostDatabase, 30, ForumPages.Admin_Backup, "admin_Backup", "database") with
                         {
                             Visible = _ => this.Get<IDatabaseBackupService>().GetSupport().IsSupported
                         };

        // the mails of all boards (upstream YAF.NET 0701c78899)
        yield return Host(string.Empty, 50, ForumPages.Admin_MailQueue, "admin_MailQueue", "paper-plane");

        // it stops the application of all boards
        yield return Host(string.Empty, 60, ForumPages.Admin_RestartApp, "admin_RestartApp", "sync");

#if DEBUG
        yield return Host(string.Empty, 70, ForumPages.Admin_TestData, null, "vial-virus") with { Text = "Test Generator" };
#endif
    }
}
