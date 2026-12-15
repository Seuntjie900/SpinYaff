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

namespace SpinYaff.Core.Services.Profiles;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;

using SkiaSharp;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// The signature, the block options and the avatar.
/// </summary>
internal partial class UserProfileService
{
    private const string EditSignaturePage = "EDIT_SIGNATURE";

    private const string EditAvatarPage = "EDIT_AVATAR";

    /// <inheritdoc />
    public async Task<SignatureRules> GetSignatureRulesAsync(int userId, int boardId)
    {
        var data = await this.GetRepository<User>().SignatureDataAsync(userId, boardId);

        if (data is null)
        {
            return null;
        }

        return new SignatureRules((string)data.UsrSigBBCodes.Trim().Trim(',').Trim(), (int)data.UsrSigChars);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> ValidateSignatureAsync(IForumActor actor, int userId, string signature)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!this.CanEditSignature(actor, userId))
        {
            return ServiceResult<string>.From(ServiceResult.AccessDenied());
        }

        var rules = await this.GetSignatureRulesAsync(userId, actor.BoardId);

        if (rules is null)
        {
            return ServiceResult<string>.From(ServiceResult.NotFound());
        }

        signature ??= string.Empty;

        var body = HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(signature));

        // find forbidden BBCodes in signature
        var detectedBbCode = this.Get<IFormatMessage>().BBCodeForbiddenDetector(body, rules.AllowedBbCodes, ',');

        if (rules.AllowedBbCodes.IndexOf("ALL", StringComparison.Ordinal) < 0)
        {
            if (detectedBbCode.IsSet() && detectedBbCode != "ALL")
            {
                return Invalid<string>(EditSignaturePage, "SIGNATURE_BBCODE_WRONG", detectedBbCode);
            }

            if (detectedBbCode.IsSet() && detectedBbCode == "ALL")
            {
                return Invalid<string>(EditSignaturePage, "BBCODE_FORBIDDEN");
            }
        }

        // a new member can not add links to the own signature (upstream YAF.NET 63f1b9ead1)
        if (actor.UserId == userId
            && NewMemberHelper.CheckPostOf(actor, this.Get<BoardSettings>(), signature, false, () => 0) is { } newMember)
        {
            return ServiceResult<string>.From(newMember);
        }

        return signature.Length <= rules.AllowedCharacters
                   ? ServiceResult.Ok(this.Get<IBadWordReplace>().Replace(body))
                   : Invalid<string>(EditSignaturePage, "SIGNATURE_MAX", rules.AllowedCharacters);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ProfileSaveState>> UpdateSignatureAsync(
        IForumActor actor,
        int userId,
        string signature)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!this.CanEditSignature(actor, userId))
        {
            return ServiceResult<ProfileSaveState>.From(ServiceResult.AccessDenied());
        }

        var target = await this.GetTargetAsync(actor, userId);

        if (!target.Succeeded)
        {
            return ServiceResult<ProfileSaveState>.From(target);
        }

        var (user, membershipUser) = target.Value;

        if (signature.IsSet())
        {
            // forbidden bb codes or a too long signature are not saved
            var validation = await this.ValidateSignatureAsync(actor, userId, signature);

            if (!validation.Succeeded)
            {
                return ServiceResult<ProfileSaveState>.From(validation);
            }

            signature = validation.Value;

            // Check for spam (the own signature)
            if (actor.UserId == user.ID && user.NumPosts < this.BoardSettings.IgnoreSpamWordCheckPostCount
                                        && this.Get<ISpamWordCheck>().CheckForSpamWord(signature, out var result))
            {
                switch (this.BoardSettings.BotHandlingOnRegister)
                {
                    // Log and Send Message to Admins
                    case 1:
                        this.Get<ILogger<UserProfileService>>().SpamBotDetected(
                            user.ID,
                            $"""
                             Internal Spam Word Check detected a SPAM BOT: (
                                                                                   user name : '{user.Name}',
                                                                                   user id : '{user.ID}')
                                                                              after the user included a spam word in his/her signature: {result}
                             """);
                        break;
                    case 2:
                    {
                        this.Get<ILogger<UserProfileService>>().SpamBotDetected(
                            user.ID,
                            $"""
                             Internal Spam Word Check detected a SPAM BOT: (
                                                                                    user name : '{user.Name}',
                                                                                    user id : '{user.ID}')
                                                                              after the user included a spam word in his/her signature: {result}, user was deleted and the name, email and IP Address are banned.
                             """);

                        await this.Users.DeleteAndBanUserAsync(user, membershipUser, user.IP);

                        // the user is deleted and logged out, nothing is saved
                        return ServiceResult.Ok(ProfileSaveState.UserBanned);
                    }
                }
            }

            await this.GetRepository<User>().SaveSignatureAsync(user.ID, signature);
        }
        else
        {
            await this.GetRepository<User>().SaveSignatureAsync(user.ID, null);
        }

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(user.ID));

        return ServiceResult.Ok(ProfileSaveState.Saved);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UpdateBlockOptionsAsync(
        IForumActor actor,
        int userId,
        bool blockPMs,
        bool blockEmails,
        bool blockFriendRequests)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var target = await this.GetTargetAsync(actor, userId);

        if (!target.Succeeded)
        {
            return target;
        }

        var user = target.Value.User;

        // the options of disabled features are not shown (and not sent), they keep their value
        var settings = this.BoardSettings;
        var currentFlags = user.Block;

        var blockFlags = new UserBlockFlags
                         {
                             BlockEmails = settings.AllowEmailSending ? blockEmails : currentFlags.BlockEmails,
                             BlockFriendRequests = settings.EnableBuddyList
                                                       ? blockFriendRequests
                                                       : currentFlags.BlockFriendRequests,
                             BlockPMs = settings.AllowPrivateMessages ? blockPMs : currentFlags.BlockPMs
                         };

        await this.GetRepository<User>().UpdateBlockFlagsAsync(user.ID, blockFlags.BitValue);

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(user.ID));

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public Task<List<User>> GetIgnoredUsersAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        return this.GetRepository<IgnoreUser>().IgnoredUsersAsync(actor.UserId);
    }

    /// <inheritdoc />
    public List<SelectListItem> GetAvatarGallery()
    {
        var avatars = new List<SelectListItem>();

        if (!this.BoardSettings.AvatarGallery)
        {
            return avatars;
        }

        var dir = new DirectoryInfo(Path.Combine(this.Get<BoardInfo>().WebRootPath, this.Get<BoardFolders>().Avatars));

        var files = dir.GetFiles("*.*").ToList();

        avatars.AddImageFiles(files, this.Get<BoardFolders>().Avatars);

        return avatars;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAvatarAsync(IForumActor actor, int userId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!CanEdit(actor, userId))
        {
            return ServiceResult.AccessDenied();
        }

        await this.GetRepository<User>().DeleteAvatarAsync(userId);

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> SetGalleryAvatarAsync(IForumActor actor, int userId, string path)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!CanEdit(actor, userId))
        {
            return ServiceResult<bool>.From(ServiceResult.AccessDenied());
        }

        // only images of the avatar gallery can be selected
        if (path.IsNotSet() || !this.GetAvatarGallery().Exists(item => item.Value.IsSet() && item.Value == path))
        {
            return ServiceResult.Ok(false);
        }

        // save the avatar right now...
        await this.GetRepository<User>().SaveAvatarAsync(userId, path, null, null);

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        return ServiceResult.Ok(true);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<AvatarUploadOutcome>> UploadAvatarAsync(
        IForumActor actor,
        int userId,
        Stream content,
        string fileName,
        long length)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // the upload form is only shown with the avatar upload enabled
        if (!CanEdit(actor, userId) || !this.BoardSettings.AvatarUpload)
        {
            return ServiceResult<AvatarUploadOutcome>.From(ServiceResult.AccessDenied());
        }

        if (content is null || fileName is null || fileName.Trim().Length <= 0)
        {
            return Invalid<AvatarUploadOutcome>(EditAvatarPage, "NO_FILE");
        }

        if (!fileName.Trim().IsImageName())
        {
            return Invalid<AvatarUploadOutcome>(EditAvatarPage, "INVALID_FILE");
        }

        long x = this.BoardSettings.AvatarWidth;
        long y = this.BoardSettings.AvatarHeight;
        var avatarSize = this.BoardSettings.AvatarSize;

        try
        {
            // the file is decoded more than once, and SKBitmap.Decode(Stream) disposes the stream it reads
            byte[] upload;

            using (var buffer = new MemoryStream())
            {
                await content.CopyToAsync(buffer);
                upload = buffer.ToArray();
            }

            MemoryStream resizedImage = null;
            (int Width, int Height)? resizedFrom = null;

            using (var image = SKBitmap.Decode(upload))
            {
                if (image is null)
                {
                    throw new InvalidOperationException("Invalid image file.");
                }

                if (image.Width > x || image.Height > y)
                {
                    resizedFrom = (image.Width, image.Height);
                    resizedImage = ImageHelper.GetResizedImage(image, x, y);
                }
                else if (avatarSize > 0 && length > avatarSize)
                {
                    // the file is too big (and not resized), the avatar is not saved
                    var localization = this.Get<ILocalization>();

                    return ServiceResult<AvatarUploadOutcome>.From(
                        ServiceResult.FailText(
                            $"{localization.GetErrorText(new ServiceError(EditAvatarPage, "WARN_BIGFILE", [avatarSize]))} {localization.GetErrorText(new ServiceError(EditAvatarPage, "WARN_FILESIZE", [length]))}",
                            MessageTypes.warning));
                }
            }

            // Delete old first...
            await this.GetRepository<User>().DeleteAvatarAsync(userId);

            if (this.BoardSettings.UseFileTable)
            {
                await this.SaveAvatarToTableAsync(userId, upload, resizedImage);
            }
            else
            {
                await this.SaveAvatarToFolderAsync(userId, upload, fileName, resizedImage);
            }

            // clear the cache for this user...
            this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

            return ServiceResult.Ok(new AvatarUploadOutcome(resizedFrom));
        }
        catch (Exception exception)
        {
            this.Get<ILogger<UserProfileService>>().Error(exception, exception.Message);

            // image is probably invalid...
            return ServiceResult<AvatarUploadOutcome>.From(
                ServiceResult.Fail(new ServiceError(EditAvatarPage, "INVALID_FILE", []), MessageTypes.danger));
        }
    }

    /// <summary>
    /// A user changes the own signature, an admin any signature. Without signatures only admins and moderators
    /// have one.
    /// </summary>
    private bool CanEditSignature(IForumActor actor, int userId)
    {
        return CanEdit(actor, userId)
               && (this.BoardSettings.AllowSignatures || actor.IsAdmin || actor.IsModeratorInAnyForum);
    }

    private async Task SaveAvatarToTableAsync(int userId, byte[] upload, MemoryStream resized)
    {
        if (resized is null)
        {
            using var image = SKBitmap.Decode(upload);

            var memoryStream = new MemoryStream();

            ImageHelper.SaveAsWebp(image, memoryStream);

            await this.GetRepository<User>().SaveAvatarAsync(userId, null, memoryStream, "image/webp");
        }
        else
        {
            await this.GetRepository<User>().SaveAvatarAsync(userId, null, resized, "image/webp");
        }
    }

    private async Task SaveAvatarToFolderAsync(int userId, byte[] upload, string uploadName, MemoryStream resized)
    {
        var uploadFolderPath = Path.Combine(
            this.Get<IWebHostEnvironment>().WebRootPath,
            this.Get<BoardFolders>().Uploads);

        var extensionOld = Path.GetExtension(uploadName);

        var fileName = Path.Combine(uploadFolderPath, uploadName.Replace(extensionOld, ".webp"));

        var pos = fileName.LastIndexOfAny(['/', '\\']);

        if (pos >= 0)
        {
            fileName = fileName[(pos + 1)..];
        }

        // filename can be only 255 characters long (due to table column)
        if (fileName.Length > 255)
        {
            fileName = fileName[^255..];
        }

        var newFileName = $"{userId}{Path.GetExtension(fileName)}";

        var filePath = Path.Combine(uploadFolderPath, newFileName);

        // Validate that the requested file stays inside the base directory
        if (!filePath.StartsWith(Path.GetFullPath(filePath), StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Access denied.");
        }

        // Delete old avatar
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        var url = this.Get<IUrlHelper>().Content($"~/{this.Get<BoardFolders>().Uploads}/{newFileName}");

        if (resized is null)
        {
            using var avatarImage = SKBitmap.Decode(upload);
            using var memory = new MemoryStream();
            await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.ReadWrite);

            ImageHelper.SaveAsWebp(avatarImage, memory);

            var bytes = memory.ToArray();

            await fs.WriteAsync(bytes);

            await this.GetRepository<User>().SaveAvatarAsync(userId, url, null, null);
        }
        else
        {
            await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.ReadWrite);

            var bytes = resized.ToArray();

            await fs.WriteAsync(bytes);

            await this.GetRepository<User>().SaveAvatarAsync(userId, url, null, null);
        }
    }
}
