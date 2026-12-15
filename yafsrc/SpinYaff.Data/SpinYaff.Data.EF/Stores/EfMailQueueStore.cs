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
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The queries of the mail queue (upstream YAF.NET ae02dfc2ee builds them with OrmLite).
/// </summary>
/// <param name="factory">The factory of the contexts.</param>
internal class EfMailQueueStore(IYafDbContextFactory factory) : IMailQueueStore
{
    /// <inheritdoc />
    public async Task<List<MailQueue>> GetDueAsync(int status, DateTime now, int count)
    {
        await using var context = factory.CreateDbContext();

        return await context.Set<MailQueue>()
                   .Where(m => m.Status == status && m.NextAttempt <= now && (m.LockedUntil == null || m.LockedUntil < now))
                   .OrderBy(m => m.NextAttempt).ThenBy(m => m.ID).Take(count).AsNoTracking().ToListAsync();
    }
}
