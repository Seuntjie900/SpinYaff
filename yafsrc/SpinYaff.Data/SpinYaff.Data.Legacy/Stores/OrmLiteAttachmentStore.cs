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

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IAttachmentStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteAttachmentStore : IAttachmentStore
{
    /// <summary>
    /// The attachment of a post: [attach]id[/attach] (like the bb code, any case).
    /// </summary>
    private static readonly Regex AttachTag = new(
        @"\[attach\]\s*(?<id>\d{1,9})\s*\[/attach\]",
        RegexOptions.IgnoreCase,
        Constants.RegexTimeout);

    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<Attachment> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteAttachmentStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteAttachmentStore(IRepository<Attachment> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public List<Tuple<User, Attachment>> GetByBoardPaged<T>(IRepository<T> repository, out int count, int boardId, int? pageIndex = 0, int? pageSize = 10000000)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Attachment>();

        expression.Join<User>((attach, user) => attach.UserID == user.ID);

        expression.Where<User>(u => u.BoardID == boardId);

        count = repository.DbAccess.Execute(db => db.Connection.Count(expression)).ToType<int>();

        // without the file data (attachments stored in the database: the files of the whole page were loaded)
        expression.OrderByDescending(item => item.ID).Page(pageIndex + 1, pageSize);
        SelectWithoutFileData(expression);

        var attachments = repository.DbAccess.Execute(db => db.Connection.Select(expression));

        if (attachments.Count == 0)
        {
            return [];
        }

        var userIds = attachments.Select(a => a.UserID).Distinct().ToList();

        var users = repository.DbAccess.Execute(db => db.Connection.Select<User>(u => userIds.Contains(u.ID)))
            .ToDictionary(u => u.ID);

        return [.. attachments.Select(a => Tuple.Create(users[a.UserID], a))];
    }

    /// <inheritdoc />
    public List<Attachment> GetByUserPaged(int userId, int pageIndex, int pageSize)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Attachment>();

        expression.Where(a => a.UserID == userId).OrderByDescending(a => a.ID).Page(pageIndex + 1, pageSize);
        SelectWithoutFileData(expression);

        return this.repository.DbAccess.Execute(db => db.Connection.Select(expression));
    }

    /// <summary>
    /// Selects all columns of the attachments without the file data.
    /// </summary>
    /// <param name="expression">The expression.</param>
    private static void SelectWithoutFileData(SqlExpression<Attachment> expression)
    {
        expression.Select(
            a => new
            {
                a.ID,
                a.MessageID,
                a.FileName,
                a.Bytes,
                a.UserID,
                a.ContentType,
                a.Downloads
            });
    }

    /// <inheritdoc />
    public List<Message> GetMessageAttachments()
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

        expression.Join<Attachment>((m, a) => a.MessageID == m.ID);

        return repository.DbAccess.Execute(db => db.Connection.Select(expression));
    }

    /// <inheritdoc />
    public Dictionary<int, List<(int MessageId, int TopicId, string TopicName)>> GetUsages(IList<int> attachmentIds)
    {
        var usages = attachmentIds.Distinct().ToDictionary(id => id, _ => new List<(int, int, string)>());

        if (usages.Count == 0)
        {
            return usages;
        }

        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

        expression.Join<Topic>((m, t) => t.ID == m.TopicID)
            .Where<Message, Topic>((m, t) => (m.Flags & 8) != 8 && (t.Flags & 8) != 8);

        // the posts with one of the numbers after "attach]" (without "[", it is a wildcard of a like on SQL Server,
        // in lower case: the tag can be upper case), the tags are checked below
        var patterns = usages.Keys.Select(id => $"attach]{id}").ToList();

        expression.And(
            string.Join(
                " OR ",
                patterns.Select(
                    (_, index) => $"LOWER({expression.Column<Message>(m => m.MessageText, true)}) LIKE {{{index}}}")),
            [.. patterns.Select(pattern => (object)$"%{pattern}%")]);

        var messages = repository.DbAccess.Execute(db => db.Connection.SelectMulti<Message, Topic>(expression));

        foreach (var (message, topic) in messages)
        {
            var ids = AttachTag.Matches(message.MessageText)
                .Select(match => int.Parse(match.Groups["id"].Value))
                .Distinct();

            foreach (var id in ids)
            {
                if (usages.TryGetValue(id, out var list))
                {
                    list.Add((message.ID, topic.ID, topic.TopicName));
                }
            }
        }

        return usages;
    }

    /// <inheritdoc />
    public void Delete(int attachmentId)
    {
        var attachment = repository.GetById(attachmentId);

        if (attachment != null)
        {
            try
            {
                attachment.DeleteFile();
            }
            catch (Exception e)
            {
                // error deleting that file...
                BoardContext.Current.Get<ILogger<IRepository<Attachment>>>().Error(e, "Error Deleting Attachment");
            }
        }

        // the links of extensions to the attachment
        BoardContext.Current.GetRepository<ExternalLink>().Delete(l => l.AttachmentID == attachmentId);

        repository.DeleteById(attachmentId);
    }

    /// <inheritdoc />
    public async Task DeleteWithFilesAsync(System.Linq.Expressions.Expression<Func<Attachment, bool>> where)
    {
        foreach (var attachment in await repository.GetAsync(where))
        {
            repository.Delete(attachment.ID);
        }
    }

    /// <inheritdoc />
    public Task IncrementDownloadCounterAsync(int attachmentId)
    {
        return repository.UpdateAddAsync(() => new Attachment { Downloads = 1 }, a => a.ID == attachmentId);
    }

    /// <inheritdoc />
    public int Save(int userId, string fileName, int bytes, string contentType, byte[] fileData = null)
    {
        var entity = new Attachment
        {
            MessageID = 0,
            Downloads = 0,
            UserID = userId,
            FileName = fileName,
            Bytes = bytes,
            ContentType = contentType,
            FileData = fileData
        };

        var newAttachmentId = repository.Insert(entity);

        return newAttachmentId;
    }
}
