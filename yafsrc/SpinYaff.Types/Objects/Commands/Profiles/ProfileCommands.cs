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

namespace SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// The result of saving a profile, the settings or a signature.
/// </summary>
public enum ProfileSaveState
{
    /// <summary>
    /// The changes are saved.
    /// </summary>
    Saved,

    /// <summary>
    /// The spam word check found a spam bot: the user is deleted and banned, nothing is saved.
    /// </summary>
    UserBanned
}

/// <summary>
/// The settings of a user (the edit settings page). The values are sent by the client, the service keeps the
/// current values of options that are turned off and of values that are not offered.
/// </summary>
public record UpdateSettingsCommand
{
    /// <summary>
    /// Gets the email address (a new one is changed after it is confirmed).
    /// </summary>
    public string Email { get; init; }

    /// <summary>
    /// Gets the current password (needed to change the email address).
    /// </summary>
    public string CurrentPassword { get; init; }

    /// <summary>
    /// Gets the time zone id.
    /// </summary>
    public string TimeZone { get; init; }

    /// <summary>
    /// Gets the theme file.
    /// </summary>
    public string Theme { get; init; }

    /// <summary>
    /// Gets the culture tag.
    /// </summary>
    public string Language { get; init; }

    /// <summary>
    /// Gets a value indicating whether the user is hidden in the active users.
    /// </summary>
    public bool HideMe { get; init; }

    /// <summary>
    /// Gets a value indicating whether the activity stream is on.
    /// </summary>
    public bool Activity { get; init; }

    /// <summary>
    /// Gets a value indicating whether the achievement popup is shown.
    /// </summary>
    public bool AchievementPopup { get; init; }

    /// <summary>
    /// Gets the page size of the lists.
    /// </summary>
    public int PageSize { get; init; }
}

/// <summary>
/// The result of saving the settings.
/// </summary>
/// <param name="ChangeEmailSentTo">The new email address a confirmation was sent to (null: no change).</param>
public record SettingsOutcome(string ChangeEmailSentTo);

/// <summary>
/// The signature rules of a user (the rank and groups decide).
/// </summary>
/// <param name="AllowedBbCodes">The allowed BBCodes (comma separated, "ALL" for all).</param>
/// <param name="AllowedCharacters">The maximum length.</param>
public record SignatureRules(string AllowedBbCodes, int AllowedCharacters);

/// <summary>
/// The result of an avatar upload.
/// </summary>
/// <param name="ResizedFrom">The size of the uploaded image when it was too big and was resized.</param>
public record AvatarUploadOutcome((int Width, int Height)? ResizedFrom);

/// <summary>
/// The page that saves a profile.
/// </summary>
public enum ProfileEditor
{
    /// <summary>
    /// The own profile (the edit profile page).
    /// </summary>
    Own,

    /// <summary>
    /// The user editor of the admins.
    /// </summary>
    Admin
}
