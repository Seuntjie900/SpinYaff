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
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The queries of the mail queue with OrmLite (upstream YAF.NET ae02dfc2ee); the legacy store only runs during the
/// upgrade.
/// </summary>
internal class OrmLiteMailQueueStore : IMailQueueStore
{
    /// <summary>
    /// The repository.
    /// </summary>
    private readonly IRepository<MailQueue> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteMailQueueStore"/> class.
    /// </summary>
    /// <param name="repository">The repository.</param>
    public OrmLiteMailQueueStore(IRepository<MailQueue> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public Task<List<MailQueue>> GetDueAsync(int status, DateTime now, int count)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<MailQueue>();

        expression.Where(m => m.Status == status && m.NextAttempt <= now && (m.LockedUntil == null || m.LockedUntil < now))
            .OrderBy(m => m.NextAttempt).ThenBy(m => m.ID).Limit(count);

        return this.repository.DbAccess.ExecuteAsync(db => db.SelectAsync(expression));
    }
}
