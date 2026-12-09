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

/// <summary>
/// The EF implementation of <see cref="IGroupMedalStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfGroupMedalStore(IRepository<GroupMedal> repository, IYafDbContextFactory factory) : IGroupMedalStore
{
    /// <inheritdoc />
    public List<Tuple<Medal, GroupMedal, Group>> List(int? groupId, int medalId)
    {
        using var context = factory.CreateDbContext();

        var query = from a in context.Set<Medal>()
                    join b in context.Set<GroupMedal>() on a.ID equals b.MedalID
                    join c in context.Set<Group>() on b.GroupID equals c.ID
                    select new { Medal = a, GroupMedal = b, Group = c };

        query = groupId.HasValue
                    ? query.Where(x => x.GroupMedal.MedalID == medalId && x.GroupMedal.GroupID == groupId.Value)
                    : query.Where(x => x.Medal.ID == medalId);

        return
        [
            .. query.OrderBy(x => x.Group.Name).ThenBy(x => x.GroupMedal.SortOrder).AsEnumerable()
                .Select(x => Tuple.Create(x.Medal, x.GroupMedal, x.Group))
        ];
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
