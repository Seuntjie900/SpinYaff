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

namespace SpinYaff.Data.EF.Infrastructure;

using System.Data.Common;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

/// <summary>
/// The connection of the forum for the code that talks to the database without EF (the database backups, 50-14).
/// </summary>
internal static class YafDbConnectionExtensions
{
    /// <param name="factory">The context factory.</param>
    extension(IYafDbContextFactory factory)
    {
        /// <summary>
        /// Runs an action on an open connection of the forum.
        /// </summary>
        /// <typeparam name="T">The result type.</typeparam>
        /// <param name="action">The action.</param>
        /// <returns>The result of the action.</returns>
        public async Task<T> WithConnectionAsync<T>(Func<DbConnection, Task<T>> action)
        {
            await using var context = factory.CreateDbContext();

            await context.Database.OpenConnectionAsync();

            try
            {
                return await action(context.Database.GetDbConnection());
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }
        }
    }
}
