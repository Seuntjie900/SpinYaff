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

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Extensibility;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Pages;

/// <summary>
/// The public page of the extension: the greeting of the settings.
/// </summary>
[ForumPageDescriptor(Key, TranslationPage = "HELLO", Audience = PageAudience.Everyone, LocationTextTag = "VIEWING")]
public class PublicModel() : CustomForumPage(Key)
{
    /// <summary>
    /// The key of the page.
    /// </summary>
    public const string Key = "Hello/Public";

    /// <summary>
    /// Gets the greeting.
    /// </summary>
    public string Greeting { get; private set; }

    /// <summary>
    /// Shows the page.
    /// </summary>
    /// <returns>The task.</returns>
    public async Task OnGetAsync()
    {
        this.Greeting = this.Get<IExtensionSettingsService>().Get<HelloSettings>().Greeting;

        // the waves of the members (an admin) link to this page: they are read now
        if (!this.PageBoardContext.IsGuest)
        {
            await this.Get<INotificationService>().MarkReadAsync(this.PageBoardContext.PageUserID, HelloNotifications.PublicPage);
        }
    }
}
