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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF implementation of <see cref="IAttachmentStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfAttachmentStore(IRepository<Attachment> repository, IYafDbContextFactory factory) : IAttachmentStore
{
    /// <summary>
    /// The attachment of a post: [attach]id[/attach] (like the bb code, any case).
    /// </summary>
    private static readonly Regex AttachTag = new(
        @"\[attach\]\s*(?<id>\d{1,9})\s*\[/attach\]",
        RegexOptions.IgnoreCase,
        Constants.RegexTimeout);

    /// <inheritdoc />
    public List<Tuple<User, Attachment>> GetByBoardPaged<T>(IRepository<T> repository, out int count, int boardId, int? pageIndex = 0, int? pageSize = 10000000)
    {
        using var context = factory.CreateDbContext();

        var query = from user in context.Set<User>()
                    join attach in context.Set<Attachment>() on user.ID equals attach.UserID
                    where user.BoardID == boardId
                    select new { User = user, Attachment = attach };

        count = query.Count();

        // without the file data (attachments stored in the database: the files of the whole page were loaded)
        return
        [
            .. query.OrderByDescending(x => x.Attachment.ID).OrmLitePage(pageIndex, pageSize)
                .Select(
                    x => new
                    {
                        x.User,
                        Attachment = new Attachment
                        {
                            ID = x.Attachment.ID,
                            MessageID = x.Attachment.MessageID,
                            FileName = x.Attachment.FileName,
                            Bytes = x.Attachment.Bytes,
                            UserID = x.Attachment.UserID,
                            ContentType = x.Attachment.ContentType,
                            Downloads = x.Attachment.Downloads
                        }
                    })
                .AsEnumerable()
                .Select(x => Tuple.Create(x.User, x.Attachment))
        ];
    }

    /// <inheritdoc />
    public List<Attachment> GetByUserPaged(int userId, int pageIndex, int pageSize)
    {
        using var context = factory.CreateDbContext();

        // without the file data (attachments stored in the database: the files of the whole page were loaded)
        return
        [
            .. context.Set<Attachment>().Where(a => a.UserID == userId).OrderByDescending(a => a.ID)
                .OrmLitePage(pageIndex, pageSize)
                .Select(
                    a => new Attachment
                    {
                        ID = a.ID,
                        MessageID = a.MessageID,
                        FileName = a.FileName,
                        Bytes = a.Bytes,
                        UserID = a.UserID,
                        ContentType = a.ContentType,
                        Downloads = a.Downloads
                    })
        ];
    }

    /// <inheritdoc />
    public List<Message> GetMessageAttachments()
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. from m in context.Set<Message>()
               join a in context.Set<Attachment>() on m.ID equals a.MessageID
               select m
        ];
    }

    /// <inheritdoc />
    public Dictionary<int, List<(int MessageId, int TopicId, string TopicName)>> GetUsages(IList<int> attachmentIds)
    {
        var usages = attachmentIds.Distinct().ToDictionary(id => id, _ => new List<(int, int, string)>());

        if (usages.Count == 0)
        {
            return usages;
        }

        // the posts with an attach tag: one pattern, the posts are read once (one pattern for each attachment read
        // all posts again for each attachment, about a second for each attachment of the page with 38000 posts).
        // In lower case: the tag can be upper case. The ids are checked below, also "[attach] 7 [/attach]".
        var message = Expression.Parameter(typeof(Message), "m");
        var lowerText = Expression.Call(
            Expression.Property(message, nameof(Message.MessageText)),
            typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!);
        var contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;

        var mentions = Expression.Call(lowerText, contains, EntityExpressions.Parameter("attach]"));

        using var context = factory.CreateDbContext();

        var messages = (from m in context.Set<Message>().Where(Expression.Lambda<Func<Message, bool>>(mentions, message))
                        join t in context.Set<Topic>() on m.TopicID equals t.ID
                        where (m.Flags & 8) != 8 && (t.Flags & 8) != 8
                        select new { m.ID, m.MessageText, TopicID = t.ID, t.TopicName }).ToList();

        foreach (var row in messages)
        {
            var ids = AttachTag.Matches(row.MessageText)
                .Select(match => int.Parse(match.Groups["id"].Value))
                .Distinct();

            foreach (var id in ids)
            {
                if (usages.TryGetValue(id, out var list))
                {
                    list.Add((row.ID, row.TopicID, row.TopicName));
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
