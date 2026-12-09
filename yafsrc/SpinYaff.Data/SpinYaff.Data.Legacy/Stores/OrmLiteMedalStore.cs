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

// the expressions are translated to SQL by OrmLite, they are moved unchanged (50-01)
#pragma warning disable S1125

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Collections.Generic;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IMedalStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteMedalStore : IMedalStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<Medal> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteMedalStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteMedalStore(IRepository<Medal> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public List<(int MedalID, string Name, string Message, string MedalURL, byte SortOrder, bool Hide, int Flags, DateTime DateAwarded)> ListUserMedals(int userId)
    {
        var expressionUser = OrmLiteConfig.DialectProvider.SqlExpression<Medal>();


        expressionUser.Join<UserMedal>((a, b) => b.MedalID == a.ID).Where<UserMedal>(b => b.UserID == userId)
            .Select<Medal, UserMedal>(
                (a, b) => new
                {
                    MedalID = a.ID,
                    a.Name,
                    Message = b.Message ?? a.Message,
                    a.MedalURL,
                    b.SortOrder,
                    // ReSharper disable once SimplifyConditionalTernaryExpression
                    Hide = (a.Flags & 4) == 0 ? false : b.Hide,
                    a.Flags,
                    b.DateAwarded
                });

        var userMedals = repository.DbAccess.Execute(
            db => db.Connection
                .Select<(int MedalID, string Name, string Message, string MedalURL, byte SortOrder, bool Hide, int
                    Flags, DateTime DateAwarded)>(expressionUser));

        var expressionUserGroup = OrmLiteConfig.DialectProvider.SqlExpression<Medal>();

        expressionUserGroup.Join<GroupMedal>((a, b) => b.MedalID == a.ID)
            .Join<GroupMedal, UserGroup>((b, c) => c.GroupID == b.GroupID).Where<UserGroup>(c => c.UserID == userId)
            .Select<Medal, GroupMedal>(
                (a, b) => new
                {
                    MedalID = a.ID,
                    a.Name,
                    Message = b.Message ?? a.Message,
                    a.MedalURL,
                    b.SortOrder,
                    // ReSharper disable once SimplifyConditionalTernaryExpression
                    Hide = (a.Flags & 4) == 0 ? false : b.Hide,
                    a.Flags,
                    DateAwarded = default(DateTime)
                });

        var userGroupMedals = repository.DbAccess.Execute(
            db => db.Connection
                .Select<(int MedalID, string Name, string Message, string MedalURL, byte SortOrder, bool Hide, int
                    Flags, DateTime DateAwarded)>(expressionUserGroup));

        // one entry per medal: a medal can be awarded to the user and to one or more of the user's groups,
        // the personal award comes first (message, date), the medal is hidden if any of its awards is hidden
        return
        [
            .. userMedals.Concat(userGroupMedals).GroupBy(m => m.MedalID).Select(
                g =>
                {
                    var medal = g.First();
                    medal.Hide = g.Any(m => m.Hide);
                    return medal;
                })
        ];
    }

    /// <inheritdoc />
    public void Save(int? medalId, string name, string description, string message, string category, string medalUrl, int flags, int? boardId = null)
    {
        if (medalId is 0)
        {
            medalId = null;
        }

        // the message is optional, the column is not nullable
        message ??= string.Empty;

        if (medalId.HasValue)
        {
            repository.UpdateOnly(
                () => new Medal
                {
                    BoardID = boardId ?? repository.BoardID,
                    Name = name,
                    Description = description,
                    Message = message,
                    Category = category,
                    MedalURL = medalUrl,
                    Flags = flags
                },
                medal => medal.ID == medalId.Value && medal.BoardID == (boardId ?? repository.BoardID));
        }
        else
        {
            repository.Insert(
                new Medal
                {
                    BoardID = boardId ?? repository.BoardID,
                    Name = name,
                    Description = description,
                    Message = message,
                    Category = category,
                    MedalURL = medalUrl,
                    Flags = flags
                });
        }
    }
}
