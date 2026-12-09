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
/// The OrmLite implementation of <see cref="IUserMedalStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteUserMedalStore : IUserMedalStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<UserMedal> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteUserMedalStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteUserMedalStore(IRepository<UserMedal> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public List<Tuple<Medal, UserMedal, User>> List(int? userId, int medalId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Medal>();

        if (userId.HasValue)
        {
            expression.Join<UserMedal>((a, b) => b.MedalID == a.ID)
                .Join<UserMedal, User>((b, c) => c.ID == b.UserID)
                .Where<UserMedal>(b => b.MedalID == medalId && b.UserID == userId.Value).OrderBy<User>(x => x.Name)
                .ThenBy<UserMedal>(x => x.SortOrder);
        }
        else
        {
            expression.Join<UserMedal>((a, b) => b.MedalID == a.ID)
                .Join<UserMedal, User>((b, c) => c.ID == b.UserID).Where(a => a.ID == medalId)
                .OrderBy<User>(x => x.Name).ThenBy<UserMedal>(x => x.SortOrder);
        }

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Medal, UserMedal, User>(expression));
    }

    /// <inheritdoc />
    public void Save(int userId, int medalId, string message, bool hide, byte sortOrder)
    {
        repository.UpdateOnly(
            () => new UserMedal { Message = message, Hide = hide, SortOrder = sortOrder },
            m => m.UserID == userId && m.MedalID == medalId);
    }

    /// <inheritdoc />
    public void SaveNew(int userId, int medalId, string message, bool hide, byte sortOrder)
    {
        repository.Insert(
            new UserMedal
            {
                UserID = userId,
                MedalID = medalId,
                Message = message,
                Hide = hide,
                SortOrder = sortOrder,
                DateAwarded = DateTime.UtcNow
            });
    }
}
