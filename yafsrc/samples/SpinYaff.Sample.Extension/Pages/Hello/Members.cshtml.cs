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
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Pages;

/// <summary>
/// The page for the members: a guest is sent to the login, a member who is not in the group gets access denied.
/// A member can wave at the admins (a notification of the extension); an admin who opens the public page has read them.
/// </summary>
[ForumPageDescriptor(Key, TranslationPage = "HELLO", Audience = PageAudience.Registered, RequiredRoles = ["Registered Users"])]
public class MembersModel() : CustomForumPage(Key)
{
    /// <summary>
    /// The key of the page.
    /// </summary>
    public const string Key = "Hello/Members";

    /// <summary>
    /// Waves at the admins of the board.
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostWaveAsync()
    {
        var result = await this.Get<INotificationService>().SendAsync(
                         new NotificationRequest
                             {
                                 TypeKey = HelloNotifications.WavedKey,
                                 Recipients = RecipientSpec.Admins(),
                                 FromUserId = this.PageBoardContext.PageUserID,
                                 ExcludeUserId = this.PageBoardContext.PageUserID,
                                 Entity = HelloNotifications.PublicPage,
                                 Url = this.Url.Page("/Hello/Public"),
                                 Payload = new WavePayload
                                               {
                                                   Title = this.Get<IExtensionSettingsService>().Get<HelloSettings>().Greeting
                                               }
                             });

        return this.PageBoardContext.Notify(
            string.Format(this.GetText("HELLO", "WAVED"), result.Recipients),
            MessageTypes.success);
    }
}
