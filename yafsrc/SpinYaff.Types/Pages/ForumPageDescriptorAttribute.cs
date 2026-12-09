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

namespace SpinYaff.Types.Pages;

/// <summary>
/// Registers a custom page (a page model) with the forum: its key, texts and security.
/// </summary>
/// <example>
/// <code>
/// [ForumPageDescriptor("Content/Submit", TranslationPage = "CONTENT_SUBMIT", Audience = PageAudience.Registered)]
/// public class SubmitModel : CustomForumPage { ... }
/// </code>
/// </example>
/// <param name="key">The key of the page (its path without the leading slash).</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ForumPageDescriptorAttribute(string key) : Attribute
{
    /// <summary>
    /// Gets the key of the page.
    /// </summary>
    public string Key { get; } = key;

    /// <summary>
    /// Gets or sets the page of the language resources with the texts of the page.
    /// </summary>
    public string TranslationPage { get; set; }

    /// <summary>
    /// Gets or sets the kind of page.
    /// </summary>
    public PageKind Kind { get; set; } = PageKind.Custom;

    /// <summary>
    /// Gets or sets who can open the page. Not set, it follows the <see cref="Kind"/>: admins for an admin page, the host
    /// admin for a host admin page, moderators for a moderator page, registered users for a profile page, else everyone.
    /// </summary>
    public PageAudience Audience
    {
        get =>
            this.audience ?? this.Kind switch
            {
                PageKind.Admin => PageAudience.Admin,
                PageKind.HostAdmin => PageAudience.HostAdmin,
                PageKind.Moderate => PageAudience.Moderator,
                PageKind.Profile => PageAudience.Registered,
                _ => PageAudience.Everyone
            };

        set => this.audience = value;
    }

    /// <summary>
    /// The audience, when it is set.
    /// </summary>
    private PageAudience? audience;

    /// <summary>
    /// Gets or sets a value indicating whether the page needs a login when the board requires one.
    /// </summary>
    public bool IsProtected { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the page is an account page (login, register...) that skips the security
    /// checks. Not set, it is true for <see cref="PageKind.Account"/>.
    /// </summary>
    public bool IsAccountPage
    {
        get => this.isAccountPage ?? this.Kind == PageKind.Account;
        set => this.isAccountPage = value;
    }

    /// <summary>
    /// The account page flag, when it is set.
    /// </summary>
    private bool? isAccountPage;

    /// <summary>
    /// Gets or sets a value indicating whether the access to the (admin) page can be granted to an admin.
    /// </summary>
    public bool AdminPageAccessGrantable { get; set; }

    /// <summary>
    /// Gets or sets the groups of the forum, the user must be in one of them.
    /// </summary>
    public string[] RequiredRoles { get; set; }

    /// <summary>
    /// Gets or sets the authorization policy the user must meet.
    /// </summary>
    public string Policy { get; set; }

    /// <summary>
    /// Gets or sets the board setting that says who can see the page (see <see cref="PageSecurity.ViewPermissionSetting"/>).
    /// </summary>
    public string ViewPermissionSetting { get; set; }

    /// <summary>
    /// Gets or sets the area of the page: null is the area of the forum, an empty string the root of the application.
    /// </summary>
    public string Area { get; set; }

    /// <summary>
    /// Gets or sets the segment of the short route of the page.
    /// </summary>
    public string ShortRouteSegment { get; set; }

    /// <summary>
    /// Gets or sets the tag of the text in the active users list (page <c>ACTIVELOCATION</c>).
    /// </summary>
    public string LocationTextTag { get; set; }

    /// <summary>
    /// Gets or sets the name of the module, the name of the assembly of the page when not set.
    /// </summary>
    public string ModuleName { get; set; }

    /// <summary>
    /// Creates the descriptor of the page.
    /// </summary>
    /// <param name="pageType">The type of the page model with the attribute.</param>
    /// <returns>The descriptor.</returns>
    public PageDescriptor ToDescriptor(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);

        return new PageDescriptor
                   {
                       Key = new PageKey(this.Key.TrimStart('/')),
                       TranslationPage = this.TranslationPage,
                       Kind = this.Kind,
                       Area = this.Area,
                       ShortRouteSegment = this.ShortRouteSegment,
                       LocationTextTag = this.LocationTextTag,
                       ModuleName = this.ModuleName ?? pageType.Assembly.GetName().Name,
                       Security = new PageSecurity
                                      {
                                          Audience = this.Audience,
                                          IsProtected = this.IsProtected,
                                          IsAccountPage = this.IsAccountPage,
                                          AdminPageAccessGrantable = this.AdminPageAccessGrantable,
                                          RequiredRoles = this.RequiredRoles,
                                          Policy = this.Policy,
                                          ViewPermissionSetting = this.ViewPermissionSetting
                                      }
                   };
    }
}
