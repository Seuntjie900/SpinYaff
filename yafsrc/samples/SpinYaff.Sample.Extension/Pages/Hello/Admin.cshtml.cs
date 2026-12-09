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

namespace Sample.HelloExtension.Pages.Hello;

using Microsoft.AspNetCore.Mvc;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Extensibility;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Pages;

/// <summary>
/// The admin page of the extension: the settings. An admin who is not a host admin needs the page access (for the
/// admin or a group of the admin).
/// </summary>
[ForumPageDescriptor(Key, TranslationPage = "HELLO", Kind = PageKind.Admin, AdminPageAccessGrantable = true)]
public class AdminModel() : CustomForumPage(Key)
{
    /// <summary>
    /// The key of the page.
    /// </summary>
    public const string Key = "Hello/Admin";

    /// <summary>
    /// Gets or sets the greeting.
    /// </summary>
    [BindProperty]
    public string Greeting { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the menu entry is only for members.
    /// </summary>
    [BindProperty]
    public bool MembersOnly { get; set; }

    /// <summary>
    /// Shows the settings.
    /// </summary>
    public void OnGet()
    {
        var settings = this.Get<IExtensionSettingsService>().Get<HelloSettings>();

        this.Greeting = settings.Greeting;
        this.MembersOnly = settings.MembersOnly;
    }

    /// <summary>
    /// Saves the settings.
    /// </summary>
    /// <returns>The page.</returns>
    public IActionResult OnPost()
    {
        this.Get<IExtensionSettingsService>().Save(new HelloSettings { Greeting = this.Greeting, MembersOnly = this.MembersOnly });

        return this.Get<ILinkBuilder>().Redirect(Key);
    }
}
