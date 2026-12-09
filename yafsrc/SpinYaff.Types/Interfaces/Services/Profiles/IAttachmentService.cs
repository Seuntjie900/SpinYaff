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
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The attachments: the attachments page of the profile, the upload and the attachments of the editor, and the
/// download.
/// </summary>
public interface IAttachmentService
{
    /// <summary>
    /// Gets a page of the actor's attachments with the posts that show them.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The attachments, the number of all attachments and the posts of each attachment.</returns>
    Task<(List<Attachment> Attachments, int Count, Dictionary<int, List<(int MessageId, int TopicId, string TopicName)>> Usages)>
        GetUserAttachmentsAsync(IForumActor actor, int pageIndex, int pageSize);

    /// <summary>
    /// Deletes attachments of the actor and their files (other users' attachments are skipped).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="attachmentIds">The attachments.</param>
    /// <returns>The number of deleted attachments.</returns>
    Task<ServiceResult<int>> DeleteOwnAsync(IForumActor actor, IEnumerable<int> attachmentIds);

    /// <summary>
    /// Gets a page of the attachments of the users of the board with the posts that show them (the admin page).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The attachments with their users, the number of all attachments and the posts of each attachment.</returns>
    (List<Tuple<User, Attachment>> Attachments, int Count, Dictionary<int, List<(int MessageId, int TopicId, string TopicName)>> Usages)
        GetBoardAttachments(IForumActor admin, int pageIndex, int pageSize);

    /// <summary>
    /// Deletes an attachment of a user of the board and its file (the admin page).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="attachmentId">The attachment.</param>
    /// <returns>False for an attachment of a user of another board.</returns>
    Task<bool> DeleteAsync(IForumActor admin, int attachmentId);

    /// <summary>
    /// Saves an uploaded attachment of the user (the file is in the database when the data is given, else in the
    /// upload folder).
    /// </summary>
    /// <param name="actor">The uploader.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="bytes">The size.</param>
    /// <param name="contentType">The content type.</param>
    /// <param name="fileData">The data, null for a file in the upload folder.</param>
    /// <returns>The new attachment.</returns>
    int Save(IForumActor actor, string fileName, int bytes, string contentType, byte[] fileData = null);

    /// <summary>
    /// Gets a page of the attachments of the user (the attachment list of the editor).
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="pageIndex">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The attachments.</returns>
    List<Attachment> GetOwnPaged(IForumActor actor, int pageIndex, int pageSize);

    /// <summary>
    /// Counts the attachments of the user.
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <returns>The number of attachments.</returns>
    int CountOwn(IForumActor actor);

    /// <summary>
    /// Gets attachments of the user (the previews of the editor).
    /// </summary>
    /// <param name="actor">The user.</param>
    /// <param name="attachmentIds">The attachments.</param>
    /// <returns>The attachments of the list that belong to the user.</returns>
    List<Attachment> GetOwn(IForumActor actor, List<int> attachmentIds);

    /// <summary>
    /// Gets an attachment (the download; the link of the forum is checked by the controller).
    /// </summary>
    /// <param name="attachmentId">The attachment.</param>
    /// <returns>The attachment, null for an unknown attachment.</returns>
    Task<Attachment> GetAsync(int attachmentId);

    /// <summary>
    /// Counts a download of an attachment.
    /// </summary>
    /// <param name="attachmentId">The attachment.</param>
    /// <returns>The <see cref="Task"/>.</returns>
    Task IncrementDownloadAsync(int attachmentId);
}
