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

namespace SpinYaff.Types.Interfaces.Services;

using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Types.InputModels;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// The profile and the settings of a user (the profile pages). A user changes the own profile, an admin the
/// profile of any user of the board (the admin's edit user pages).
/// </summary>
public interface IUserProfileService
{
    /// <summary>
    /// Gets the custom profile fields of the board with the values of the user (or the given values), a field
    /// without a value shows its default value.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <param name="values">The values to show (e.g. the posted values), null: the saved values of the user.</param>
    /// <returns>The fields.</returns>
    Task<List<ProfileDefinition>> GetCustomProfileAsync(
        IForumActor actor,
        int userId,
        IEnumerable<ProfileCustom> values = null);

    /// <summary>
    /// Saves the profile (the edit profile page). The home page gets "https://" when it has no scheme (the input
    /// shows it then).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <param name="input">The profile.</param>
    /// <param name="editor">The page of the profile (the user editor of the admins has its texts, no spam check and no required fields).</param>
    /// <returns>The result.</returns>
    Task<ServiceResult<ProfileSaveState>> UpdateProfileAsync(
        IForumActor actor,
        int userId,
        EditProfileInputModel input,
        ProfileEditor editor = ProfileEditor.Own);

    /// <summary>
    /// Saves the settings (the edit settings page). A new email address is changed after it is confirmed.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <param name="command">The settings.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult<SettingsOutcome>> UpdateSettingsAsync(IForumActor actor, int userId, UpdateSettingsCommand command);

    /// <summary>
    /// Turns on the two factor authentication of the actor (an enabled one is kept).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="key">The new key.</param>
    /// <param name="code">The code of the authenticator.</param>
    /// <param name="currentPassword">The current password.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> EnableTwoFactorAsync(IForumActor actor, string key, string code, string currentPassword);

    /// <summary>
    /// Turns off the two factor authentication of the actor.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="code">The code of the authenticator.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> DisableTwoFactorAsync(IForumActor actor, string code);

    /// <summary>
    /// Gets the signature rules of the user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="boardId">The board.</param>
    /// <returns>The rules (null: the user is not found).</returns>
    Task<SignatureRules> GetSignatureRulesAsync(int userId, int boardId);

    /// <summary>
    /// Checks a signature (the BBCodes and the length) and returns the text that is saved.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <param name="signature">The signature.</param>
    /// <returns>The text that is saved.</returns>
    Task<ServiceResult<string>> ValidateSignatureAsync(IForumActor actor, int userId, string signature);

    /// <summary>
    /// Saves the signature (empty: no signature).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <param name="signature">The signature.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult<ProfileSaveState>> UpdateSignatureAsync(IForumActor actor, int userId, string signature);

    /// <summary>
    /// Saves the block options, the options of turned off features keep their value.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <param name="blockPMs">Block private messages.</param>
    /// <param name="blockEmails">Block emails.</param>
    /// <param name="blockFriendRequests">Block friend requests.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> UpdateBlockOptionsAsync(
        IForumActor actor,
        int userId,
        bool blockPMs,
        bool blockEmails,
        bool blockFriendRequests);

    /// <summary>
    /// Gets the users the actor ignores.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <returns>The users.</returns>
    Task<List<User>> GetIgnoredUsersAsync(IForumActor actor);

    /// <summary>
    /// Gets the images of the avatar gallery (text: the file name, value: the url), empty when the gallery is
    /// turned off.
    /// </summary>
    /// <returns>The images.</returns>
    List<SelectListItem> GetAvatarGallery();

    /// <summary>
    /// Removes the avatar.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult> DeleteAvatarAsync(IForumActor actor, int userId);

    /// <summary>
    /// Uses an image of the avatar gallery.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <param name="path">The path of the image.</param>
    /// <returns>The result, false: the image is not in the gallery (nothing is changed).</returns>
    Task<ServiceResult<bool>> SetGalleryAvatarAsync(IForumActor actor, int userId, string path);

    /// <summary>
    /// Saves an uploaded avatar (resized when it is too big).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <param name="content">The file (null: no file).</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="length">The size of the file.</param>
    /// <returns>The result.</returns>
    Task<ServiceResult<AvatarUploadOutcome>> UploadAvatarAsync(
        IForumActor actor,
        int userId,
        Stream content,
        string fileName,
        long length);
}
