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

namespace SpinYaff.Types.Interfaces;

using System.ComponentModel;

/// <summary>
/// The access to the repositories through the service locator (<c>this.GetRepository&lt;T&gt;()</c>). Not part of the
/// public API of the forum: pages, extensions and controllers use the services
/// (<c>docs/refactor-plan/20-13-public-api.md</c>). Kept apart from <see cref="IServiceLocatorExtensions"/> so the
/// supported <c>Get&lt;T&gt;()</c> does not bring the data layer into the public API.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ServiceLocatorRepositoryExtensions
{
    /// <param name="haveLocator">
    /// The object with the service locator.
    /// </param>
    extension(IHaveServiceLocator haveLocator)
    {
        /// <summary>
        /// Gets the repository of the entity.
        /// </summary>
        /// <typeparam name="T">
        /// The entity.
        /// </typeparam>
        /// <returns>
        /// The <see cref="IRepository{T}"/>.
        /// </returns>
        public IRepository<T> GetRepository<T>()
            where T : IEntity
        {
            return haveLocator.Get<IRepository<T>>();
        }
    }
}
