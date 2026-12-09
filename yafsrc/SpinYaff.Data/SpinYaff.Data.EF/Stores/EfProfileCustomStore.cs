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
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF implementation of <see cref="IProfileCustomStore"/> (50-07).
/// </summary>
/// <param name="factory">The context factory.</param>
internal class EfProfileCustomStore(IYafDbContextFactory factory) : IProfileCustomStore
{
    /// <inheritdoc />
    public List<Tuple<ProfileCustom, ProfileDefinition>> ListByUser(int userId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from c in context.Set<ProfileCustom>()
                join d in context.Set<ProfileDefinition>() on c.ProfileDefinitionID equals d.ID
                where c.UserID == userId
                select new { Custom = c, Definition = d }).AsEnumerable()
                .Select(x => Tuple.Create(x.Custom, x.Definition))
        ];
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> UsageCountsAsync(int boardId)
    {
        await using var context = factory.CreateDbContext();

        return await (from c in context.Set<ProfileCustom>()
                      join d in context.Set<ProfileDefinition>() on c.ProfileDefinitionID equals d.ID
                      where d.BoardID == boardId
                      group c by c.ProfileDefinitionID
                      into g
                      select new { g.Key, Count = g.Select(c => c.UserID).Distinct().Count() })
                   .ToDictionaryAsync(x => x.Key, x => x.Count);
    }
}
