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

namespace SpinYaff.Types.Notifications;

using SpinYaff.Types.Models;

/// <summary>
/// A recipient of a notification: a user of the forum, or only an e-mail address
/// (<see cref="RecipientSpec.Email"/>).
/// </summary>
public sealed class NotificationRecipient
{
    /// <summary>
    /// Gets the user; null for an e-mail address.
    /// </summary>
    public User User { get; init; }

    /// <summary>
    /// Gets the e-mail address.
    /// </summary>
    public string Email { get; init; }

    /// <summary>
    /// Gets the name of the user (the user name).
    /// </summary>
    public string Name { get; init; }

    /// <summary>
    /// Gets the name shown to the user (the display name when the board uses display names).
    /// </summary>
    public string DisplayName { get; init; }

    /// <summary>
    /// Gets the language file of the user; null for the language of the request.
    /// </summary>
    public string LanguageFile { get; init; }
}
