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

using System.Collections.Generic;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IUserAchievementStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteUserAchievementStore : IUserAchievementStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<UserAchievement> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteUserAchievementStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteUserAchievementStore(IRepository<UserAchievement> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public Dictionary<int, int> CountUsers(List<int> achievementIds)
    {
        if (achievementIds.Count == 0)
        {
            return [];
        }

        return repository.DbAccess.Execute(
            db =>
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserAchievement>();

                expression.Where(u => Sql.In(u.AchievementID, achievementIds)).GroupBy(u => u.AchievementID)
                    .Select(u => new { u.AchievementID, Count = Sql.Count(u.UserID) });

                return db.Connection.Dictionary<int, int>(expression);
            });
    }
}
