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

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The EF implementation of <see cref="IMessageHistoryStore"/> (50-07).
/// </summary>
/// <param name="factory">The context factory.</param>
internal class EfMessageHistoryStore(IYafDbContextFactory factory) : IMessageHistoryStore
{
    /// <inheritdoc />
    public List<MessageHistoryTopic> List(int messageId, int daysToClean)
    {
        this.DeleteOlderThen(daysToClean);

        List<MessageHistoryTopic> list;

        using (var context = factory.CreateDbContext())
        {
            // the columns of a missing row of an outer join are the default values (OrmLite); the date is defaulted
            // here: SQL Server has no 0001-01-01 in a datetime (50-13)
            var rows =
                (from mh in context.Set<MessageHistory>()
                   join m in context.Set<Message>() on mh.MessageID equals m.ID into messages
                   from m in messages.DefaultIfEmpty()
                   join t in context.Set<Topic>() on m.TopicID equals t.ID into topics
                   from t in topics.DefaultIfEmpty()
                   join u in context.Set<User>() on mh.EditedBy equals u.ID into users
                   from u in users.DefaultIfEmpty()
                   where mh.MessageID == messageId
                   orderby mh.Edited, mh.MessageID
                   select new
                   {
                       Row = new MessageHistoryTopic
                       {
                           EditReason = mh.EditReason,
                           Edited = mh.Edited,
                           EditedBy = mh.EditedBy ?? 0,
                           Flags = mh.Flags,
                           IP = mh.IP,
                           IsModeratorChanged = mh.IsModeratorChanged,
                           MessageID = mh.MessageID,
                           Message = mh.Message,
                           Name = u.Name,
                           DisplayName = u.DisplayName,
                           UserStyle = u.UserStyle,
                           Suspended = u.Suspended,
                           ForumID = (int?)t.ForumID ?? 0,
                           TopicID = (int?)t.ID ?? 0,
                           Topic = t.TopicName,
                           MessageIP = m.IP
                       },
                       Posted = (DateTime?)m.Posted
                   }).ToList();

            list = [.. rows.Select(
                r =>
                {
                    r.Row.Posted = r.Posted ?? default;

                    return r.Row;
                })];
        }

        // Load Current Message
        var currentMessage = BoardContext.Current.GetRepository<Message>().GetMessageAsTuple(messageId);

        if (currentMessage is null)
        {
            return [];
        }

        // the current version was written by the user who edited the message last (e.g. a moderator), or by the
        // author if it was never edited
        var editor = currentMessage.Item3;

        if (currentMessage.Item2.EditedBy is { } editedBy && editedBy != editor.ID)
        {
            editor = BoardContext.Current.GetRepository<User>().GetById(editedBy) ?? editor;
        }

        var current = new MessageHistoryTopic
        {
            EditReason = currentMessage.Item2.EditReason,
            Edited = currentMessage.Item2.Edited ?? currentMessage.Item2.Posted,
            EditedBy = editor.ID,
            Flags = currentMessage.Item2.Flags,
            IP = currentMessage.Item2.IP,
            IsModeratorChanged = currentMessage.Item2.IsModeratorChanged,
            MessageID = currentMessage.Item2.ID,
            Message = currentMessage.Item2.MessageText,
            Name = editor.Name,
            DisplayName = editor.DisplayName,
            UserStyle = editor.UserStyle,
            Suspended = editor.Suspended,
            ForumID = currentMessage.Item1.ForumID,
            TopicID = currentMessage.Item1.ID,
            Topic = currentMessage.Item1.TopicName,
            Posted = currentMessage.Item2.Posted,
            MessageIP = currentMessage.Item2.IP
        };

        list.Add(current);

        return list;
    }

    /// <summary>
    /// Delete all message variants older then DaysToClean
    /// </summary>
    /// <param name="daysToClean">
    /// The days to clean.
    /// </param>
    private void DeleteOlderThen(int daysToClean)
    {
        // OrmLite: the whole days since the edit (the days of the interval on PostgreSQL) are more than daysToClean
        var edited = DateTime.UtcNow.AddDays(-(daysToClean + 1));

        using var context = factory.CreateDbContext();

        context.Set<MessageHistory>().Where(x => x.Edited <= edited).ExecuteDelete();
    }
}
