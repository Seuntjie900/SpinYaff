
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

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// The Admin Edit Admin Page Access Page
/// </summary>
public class PageAccessEditModel : AdminPage
{
    /// <summary>
    /// Gets or sets the access list.
    /// </summary>
    /// <value>The access list.</value>
    [BindProperty]
    public List<AdminPageUserAccess> AccessList { get; set; }

    /// <summary>
    /// Gets or sets the user identifier.
    /// </summary>
    /// <value>The user identifier.</value>
    [BindProperty]
    public int UserId { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="PageAccessEditModel"/> class.
    /// </summary>
    public PageAccessEditModel()
        : base("ADMIN_PAGEACCESSEDIT", ForumPages.Admin_PageAccessEdit)
    {
    }

    /// <summary>
    /// Creates navigation page links on top of forum (breadcrumbs).
    /// </summary>
    public override void CreatePageLinks()
    {
        // administration index
        this.PageBoardContext.PageLinks.AddAdminIndex();

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_PAGEACCESSEDIT", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Cancels the click.
    /// </summary>
    public IActionResult OnPostCancel()
    {
        // get back to access admin list
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_PageAccessList);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(int? u)
    {
        if (!u.HasValue)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.BindData(u.Value);

        return this.Page();
    }

    /// <summary>
    /// The sections of the admin menu (title tag of the admin menu, icon, pages).
    /// </summary>
    public readonly static (string Tag, string Icon, string[] Pages)[] Sections =
    [
        ("ADMIN_ADMIN", "tachometer-alt", ["Admin_Admin"]),
        ("SETTINGS", "cogs", ["Admin_BoardAnnouncement", "Admin_Settings", "Admin_Forums", "Admin_EditForum",
            "Admin_EditCategory", "Admin_DeleteForum", "Admin_ReplaceWords", "Admin_BBCodes", "Admin_EditBBCode"]),
        ("SPAM_PROTECTION", "shield-alt", ["Admin_SpamLog", "Admin_SpamWords", "Admin_BannedEmails", "Admin_BannedIps",
            "Admin_BannedNames", "Admin_BannedUserAgents", "Admin_BannedCountries"]),
        ("USERSANDROLES", "users", ["Admin_ProfileDefinitions", "Admin_AccessMasks", "Admin_EditAccessMask", "Admin_Groups",
            "Admin_EditGroup", "Admin_Users", "Admin_EditUser", "Admin_RegisterUser", "Admin_Ranks", "Admin_EditRank",
            "Admin_Medals", "Admin_EditMedal", "Admin_Achievements", "Admin_EditAchievement", "Admin_Mail", "Admin_Digest"]),
        ("MAINTENANCE", "toolbox", ["Admin_Attachments", "Admin_Tags", "Admin_Prune", "Admin_Restore", "Admin_Pm",
            "Admin_EventLog"])
    ];

    /// <summary>
    /// The titles of the pages that are not in the admin menu (localization page, tag).
    /// </summary>
    private readonly static Dictionary<string, (string Page, string Tag)> PageTitles = new()
    {
        ["Admin_Settings"] = ("ADMINMENU", "ADMIN_BOARDSETTINGS"),
        ["Admin_BBCodes"] = ("ADMINMENU", "ADMIN_BBCODE"),
        ["Admin_BannedEmails"] = ("ADMINMENU", "ADMIN_BANNEDEMAIL"),
        ["Admin_BannedIps"] = ("ADMINMENU", "ADMIN_BANNEDIP"),
        ["Admin_BannedNames"] = ("ADMINMENU", "ADMIN_BANNEDNAME"),
        ["Admin_BannedUserAgents"] = ("ADMINMENU", "ADMIN_BANNED_USERAGENTS"),
        ["Admin_BannedCountries"] = ("ADMINMENU", "ADMIN_BANNED_COUNTRIES"),
        ["Admin_EditForum"] = ("ADMIN_EDITFORUM", "TITLE"),
        ["Admin_EditCategory"] = ("ADMIN_EDITCATEGORY", "TITLE"),
        ["Admin_DeleteForum"] = ("ADMIN_DELETEFORUM", "TITLE"),
        ["Admin_EditBBCode"] = ("ADMIN_BBCODE_EDIT", "TITLE"),
        ["Admin_EditAccessMask"] = ("ADMIN_EDITACCESSMASKS", "TITLE"),
        ["Admin_EditGroup"] = ("ADMIN_EDITGROUP", "TITLE"),
        ["Admin_EditUser"] = ("ADMIN_EDITUSER", "TITLE"),
        ["Admin_RegisterUser"] = ("ADMIN_REGUSER", "TITLE"),
        ["Admin_EditRank"] = ("ADMIN_EDITRANK", "TITLE"),
        ["Admin_EditMedal"] = ("ADMIN_EDITMEDAL", "TITLE"),
        ["Admin_EditAchievement"] = ("ADMIN_EDITACHIEVEMENT", "TITLE")
    };

    /// <summary>
    /// The readable title of an admin page (the entry of the admin menu or the title of the page).
    /// </summary>
    /// <param name="pageName">The name of the page (e.g. Admin_Forums, the key of a custom page).</param>
    public string GetPageTitle(string pageName)
    {
        // a custom admin page (its key): the title of its localization page
        if (!pageName.StartsWith("Admin_", System.StringComparison.Ordinal)
            && this.Get<SpinYaff.Types.Pages.IPageRegistry>().TryGet(pageName, out var descriptor))
        {
            var customTitle = descriptor.TranslationPage.IsSet() ? this.GetText(descriptor.TranslationPage, "TITLE") : null;

            return customTitle.IsSet() ? customTitle : pageName;
        }

        var (page, tag) = PageTitles.TryGetValue(pageName, out var title) ? title : ("ADMINMENU", pageName.ToUpperInvariant());

        // the titles of the edit pages have the name of the item ("Edit User "{0}"")
        var text = this.GetText(page, tag).Replace("{0}", string.Empty).Trim().Trim('"').Trim();

        return text.IsSet() ? text : pageName;
    }

    /// <summary>
    /// The index of the section of a page (the pages that are in no section are the last).
    /// </summary>
    /// <param name="pageName">The name of the page.</param>
    public static int GetSectionIndex(string pageName)
    {
        var index = Array.FindIndex(Sections, s => s.Pages.Contains(pageName));

        return index < 0 ? Sections.Length : index;
    }

    /// <summary>
    /// Handles the Click event of the Save control.
    /// </summary>
    public IActionResult OnPostSave()
    {
        // the pages of the host admin can't be granted, the admin index is always granted
        this.Get<IAdminPageAccessService>().SetAccess(this.UserId, this.AccessList);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_PageAccessList);
    }

    /// <summary>
    /// Grants all click.
    /// </summary>
    public IActionResult OnPostGrantAll()
    {
        // the pages of the host admin can't be granted (the list is sent by the client)
        this.Get<IAdminPageAccessService>().GrantAll(this.UserId, this.AccessList.Select(a => a.PageName));

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_PageAccessList);
    }

    /// <summary>
    /// The RevokeAll
    /// </summary>
    public IActionResult OnPostRevokeAll()
    {
        // the admin index should be always available
        this.Get<IAdminPageAccessService>().RevokeAll(this.UserId, this.AccessList.Select(a => a.PageName));

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_PageAccessList);
    }

    /// <summary>
    /// The bind data.
    /// </summary>
    /// <param name="userId"></param>
    private void BindData(int userId)
    {
        this.UserId = userId;

        // the admin pages (without the pages of the host admin) with the access of the user,
        // in the order of the admin menu
        this.AccessList = [.. this.Get<IAdminPageAccessService>().GetAccess(userId).OrderBy(a => GetSectionIndex(a.PageName))
            .ThenBy(a => Array.FindIndex(Sections.ElementAtOrDefault(GetSectionIndex(a.PageName)).Pages ?? [], p => p == a.PageName))];
    }
}