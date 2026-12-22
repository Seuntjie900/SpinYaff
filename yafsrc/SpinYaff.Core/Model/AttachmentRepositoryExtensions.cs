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

namespace SpinYaff.Core.Model;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Data;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
///     The attachment repository extensions.
/// </summary>
public static class AttachmentRepositoryExtensions
{
    /// <summary>
    /// Gets All User Attachments by Board ID as paged Result
    /// </summary>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="count">
    /// The count.
    /// </param>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="pageIndex">
    /// Index of the page.
    /// </param>
    /// <param name="pageSize">
    /// Size of the page.
    /// </param>
    public static List<Tuple<User, Attachment>> GetByBoardPaged<T>(this IRepository<T> repository, out int count, int boardId, int? pageIndex = 0, int? pageSize = 10000000)
    {
        return repository.Stores.Get<IAttachmentStore>().GetByBoardPaged<T>(repository, out count, boardId, pageIndex, pageSize);
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<Attachment> repository)
    {
        /// <summary>
        /// Gets the attachments of a user as paged result (the newest first), without the file data.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="pageSize">Size of the page.</param>
        /// <returns>The attachments.</returns>
        public List<Attachment> GetByUserPaged(int userId, int pageIndex, int pageSize)
        {
            return repository.Stores.Get<IAttachmentStore>().GetByUserPaged(userId, pageIndex, pageSize);
        }

        /// <summary>
        /// Gets all Messages with Attachments
        /// </summary>
        public List<Message> GetMessageAttachments()
        {
            return repository.Stores.Get<IAttachmentStore>().GetMessageAttachments();
        }

        /// <summary>
        /// Gets the posts that show the attachments: their text contains "[attach]id[/attach]" (not deleted posts of
        /// not deleted topics). The usages were the hits of the search index for "]id[", the index finds the number
        /// in any post and only after it was updated.
        /// </summary>
        /// <param name="attachmentIds">The attachment ids.</param>
        /// <returns>The posts (message id, topic id and topic name) by the attachment id.</returns>
        public Dictionary<int, List<(int MessageId, int TopicId, string TopicName)>> GetUsages(IList<int> attachmentIds)
        {
            return repository.Stores.Get<IAttachmentStore>().GetUsages(attachmentIds);
        }

        /// <summary>
        /// The delete.
        /// </summary>
        /// <param name="attachmentId">
        /// The board id.
        /// </param>
        public void Delete(int attachmentId)
        {
            repository.Stores.Get<IAttachmentStore>().Delete(attachmentId);
        }

        /// <summary>
        /// Deletes the attachments with their files (attachments stored in the file system, deleting the rows only
        /// left the files on the server).
        /// </summary>
        /// <param name="where">
        /// The attachments to delete.
        /// </param>
        public Task DeleteWithFilesAsync(System.Linq.Expressions.Expression<Func<Attachment, bool>> where)
        {
            return repository.Stores.Get<IAttachmentStore>().DeleteWithFilesAsync(where);
        }

        /// <summary>
        /// Increments the download counter.
        /// </summary>
        /// <param name="attachmentId">The attachment identifier.</param>
        public Task IncrementDownloadCounterAsync(int attachmentId)
        {
            return repository.Stores.Get<IAttachmentStore>().IncrementDownloadCounterAsync(attachmentId);
        }

        /// <summary>
        /// The save.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="bytes">The bytes.</param>
        /// <param name="contentType">The content type.</param>
        /// <param name="fileData">The file data.</param>
        /// <returns>Returns the new attachment identifier</returns>
        public int Save(int userId, string fileName, int bytes, string contentType, byte[] fileData = null)
        {
            return repository.Stores.Get<IAttachmentStore>().Save(userId, fileName, bytes, contentType, fileData);
        }
    }
}