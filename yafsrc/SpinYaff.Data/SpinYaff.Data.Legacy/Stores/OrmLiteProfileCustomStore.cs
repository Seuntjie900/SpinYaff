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
/// The OrmLite implementation of <see cref="IProfileCustomStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteProfileCustomStore : IProfileCustomStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<ProfileCustom> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteProfileCustomStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteProfileCustomStore(IRepository<ProfileCustom> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public List<Tuple<ProfileCustom, ProfileDefinition>> ListByUser(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<ProfileCustom>();

        expression.Join<ProfileDefinition>((c, d) => d.ID == c.ProfileDefinitionID)
            .Where<ProfileCustom>(
                c => c.UserID == userId);

        return repository.DbAccess.Execute(
            db => db.Connection.SelectMulti<ProfileCustom, ProfileDefinition>(expression));
    }

    /// <inheritdoc />
    public Task<Dictionary<int, int>> UsageCountsAsync(int boardId)
    {
        return this.repository.DbAccess.ExecuteAsync(
            db =>
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<ProfileCustom>()
                    .Join<ProfileDefinition>((c, d) => d.ID == c.ProfileDefinitionID)
                    .Where<ProfileDefinition>(d => d.BoardID == boardId)
                    .GroupBy(c => c.ProfileDefinitionID)
                    .Select(c => new { c.ProfileDefinitionID, Count = Sql.CountDistinct(c.UserID) });

                return db.DictionaryAsync<int, int>(expression);
            });
    }
}
