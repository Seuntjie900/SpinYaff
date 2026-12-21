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
using System.Globalization;
using System.Linq;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Objects;

/// <summary>
/// The access check (upstream YAF.NET fb6eb5659d): what a member or the members of a role can do in every forum, and
/// which access masks give it.
/// </summary>
public class AccessCheckModel : AdminPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AccessCheckModel"/> class.
    /// </summary>
    public AccessCheckModel()
        : base("ADMIN_ACCESSCHECK", ForumPages.Admin_AccessCheck)
    {
    }

    /// <summary>
    /// Gets or sets the name of the member.
    /// </summary>
    [BindProperty]
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the role.
    /// </summary>
    [BindProperty]
    public int? GroupId { get; set; }

    /// <summary>
    /// Gets or sets the roles of the board.
    /// </summary>
    public List<SelectListItem> GroupList { get; set; } = [];

    /// <summary>
    /// Gets or sets the explanation.
    /// </summary>
    public AccessExplanation Explanation { get; set; }

    /// <summary>
    /// Gets or sets the forum that is shown in detail.
    /// </summary>
    public ForumAccessExplanation Selected { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the member has the limits of a new member.
    /// </summary>
    public bool IsNewMember { get; set; }

    /// <summary>
    /// Gets or sets the route values of the checked member or role.
    /// </summary>
    public Dictionary<string, string> RouteValues { get; set; } = [];

    /// <summary>
    /// Gets the name of a permission.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The name.</returns>
    public string PermissionName(AccessFlags.Flags permission) =>
        this.GetText("ADMIN_EDITACCESSMASKS", $"{ShortTag(permission)}_ACCESS");

    /// <summary>
    /// Gets the short name of a permission.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The name.</returns>
    public string PermissionShortName(AccessFlags.Flags permission) =>
        this.GetText("ADMIN_ACCESSMASKS", ShortTag(permission));

    /// <summary>
    /// Shows the permissions of a member or a role.
    /// </summary>
    /// <param name="u">The member.</param>
    /// <param name="g">The role.</param>
    /// <param name="f">The forum shown in detail.</param>
    /// <returns>The page.</returns>
    public IActionResult OnGet(int? u = null, int? g = null, int? f = null)
    {
        var admin = this.Get<ICurrentForumUser>();

        this.BindGroups();

        if (u.HasValue)
        {
            this.Explanation = this.Get<IAccessCheckService>().ForUser(admin, u.Value);

            if (this.Explanation is null)
            {
                return this.PageBoardContext.Notify(this.GetText("ADMIN_ACCESSCHECK", "USER_NOT_FOUND"), MessageTypes.warning);
            }

            var user = this.Explanation.User;

            this.UserName = this.PageBoardContext.BoardSettings.EnableDisplayName ? user.DisplayName : user.Name;
            this.IsNewMember = this.Explanation.Groups.Count > 0 && !this.Explanation.IsAdmin
                               && NewMemberHelper.IsNewMember(user, this.PageBoardContext.BoardSettings);
            this.RouteValues = new Dictionary<string, string> { ["u"] = u.Value.ToString(CultureInfo.InvariantCulture) };
        }
        else if (g.HasValue)
        {
            this.Explanation = this.Get<IAccessCheckService>().ForGroup(admin, g.Value);

            if (this.Explanation is null)
            {
                return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            }

            this.GroupId = g.Value;
            this.RouteValues = new Dictionary<string, string> { ["g"] = g.Value.ToString(CultureInfo.InvariantCulture) };
        }

        if (this.Explanation is not null && f.HasValue)
        {
            this.Selected = this.Explanation.Forums.Find(x => x.Forum.ID == f.Value);
        }

        return this.Page();
    }

    /// <summary>
    /// Checks a member by the name.
    /// </summary>
    /// <returns>The page.</returns>
    public IActionResult OnPostCheckUser()
    {
        var userId = this.Get<IAccessCheckService>().FindUser(this.Get<ICurrentForumUser>(), this.UserName);

        if (userId is null)
        {
            this.BindGroups();

            return this.PageBoardContext.Notify(this.GetText("ADMIN_ACCESSCHECK", "USER_NOT_FOUND"), MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_AccessCheck, new { u = userId.Value });
    }

    /// <summary>
    /// Checks a role.
    /// </summary>
    /// <returns>The page.</returns>
    public IActionResult OnPostCheckGroup()
    {
        if (this.GroupId is not { } groupId)
        {
            this.BindGroups();

            return this.Page();
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_AccessCheck, new { g = groupId });
    }

    /// <inheritdoc />
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex().AddLink(this.GetText("ADMIN_ACCESSCHECK", "TITLE"));
    }

    /// <summary>
    /// The tag of a permission without "Access".
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The tag.</returns>
    private static string ShortTag(AccessFlags.Flags permission) =>
        permission.ToString().Replace("Access", string.Empty).ToUpperInvariant();

    /// <summary>
    /// Fills the list of the roles.
    /// </summary>
    private void BindGroups()
    {
        this.GroupList = [.. this.Get<IAccessCheckService>().GetGroups(this.Get<ICurrentForumUser>())
            .Select(x => new SelectListItem(x.Name, x.ID.ToString(CultureInfo.InvariantCulture), x.ID == this.GroupId))];
    }
}
