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

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IGroupMedalStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteGroupMedalStore : IGroupMedalStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<GroupMedal> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteGroupMedalStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteGroupMedalStore(IRepository<GroupMedal> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public List<Tuple<Medal, GroupMedal, Group>> List(int? groupId, int medalId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Medal>();

        if (groupId.HasValue)
        {
            expression.Join<GroupMedal>((a, b) => b.MedalID == a.ID)
                .Join<GroupMedal, Group>((b, c) => c.ID == b.GroupID)
                .Where<GroupMedal>(b => b.MedalID == medalId && b.GroupID == groupId.Value).OrderBy<Group>(x => x.Name)
                .ThenBy<GroupMedal>(x => x.SortOrder);
        }
        else
        {
            expression.Join<GroupMedal>((a, b) => b.MedalID == a.ID)
                .Join<GroupMedal, Group>((b, c) => c.ID == b.GroupID)
                .Where(a => a.ID == medalId).OrderBy<Group>(x => x.Name).ThenBy<GroupMedal>(x => x.SortOrder);
        }

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Medal, GroupMedal, Group>(expression));
    }

    /// <inheritdoc />
    public void Save(int groupId, int medalId, string message, bool hide, byte sortOrder)
    {
        repository.UpdateOnly(
            () => new GroupMedal
            {
                Message = message,
                Hide = hide,
                SortOrder = sortOrder
            },
            m => m.GroupID == groupId && m.MedalID == medalId);
    }

    /// <inheritdoc />
    public void SaveNew(int groupId, int medalId, string message, bool hide, byte sortOrder)
    {
        repository.Insert(
            new GroupMedal
            {
                GroupID = groupId,
                MedalID = medalId,
                Message = message,
                Hide = hide,
                SortOrder = sortOrder
            });
    }
}
