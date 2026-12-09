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

namespace SpinYaff.Data.Legacy;

using SpinYaff.Core.Data;

/// <summary>
/// The OrmLite database access of a repository (50-14: <see cref="IRepository{T}"/> has no database access, the
/// OrmLite stores and the upgrade steps get it here).
/// </summary>
internal static class LegacyRepositoryExtensions
{
    /// <param name="repository">The repository.</param>
    /// <typeparam name="T">The entity type.</typeparam>
    extension<T>(IRepository<T> repository)
    {
        /// <summary>
        /// Gets the OrmLite database access, from the scope of the repository.
        /// </summary>
        public IDbAccess DbAccess =>
            repository is IScopedRepository scoped
                ? scoped.Scope.Resolve<IDbAccess>()
                : BoardContext.Current.Get<IDbAccess>();
    }
}
