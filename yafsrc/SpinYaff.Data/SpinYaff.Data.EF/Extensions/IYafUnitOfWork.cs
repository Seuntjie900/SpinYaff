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

namespace SpinYaff.Data.EF;

using System;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Runs work of several contexts in one transaction (50-15): the forum stores and the contexts of the extensions
/// (<see cref="IYafExtensionDbContextFactory{TContext}"/>) that are used inside the action share the connection and the
/// transaction of the unit of work. For example: approve a submission of an extension, create the topic and link both,
/// all or nothing.
/// </summary>
/// <remarks>
/// The action runs through the execution strategy of the provider: on a transient error (a retrying strategy, e.g.
/// PostgreSQL) the whole action is repeated, so it must not have effects outside the database it can't repeat. The
/// events of the forum stores (cache invalidation) are raised when a store writes, also if the unit of work is rolled
/// back later. A unit of work inside a unit of work is part of the outer one.
/// </remarks>
public interface IYafUnitOfWork
{
    /// <summary>
    /// Runs an action in one transaction, committed when the action returns, rolled back when it throws.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>A task.</returns>
    Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken token = default);

    /// <summary>
    /// Runs an action in one transaction, committed when the action returns, rolled back when it throws.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="action">The action.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The result of the action.</returns>
    Task<TResult> ExecuteAsync<TResult>(Func<CancellationToken, Task<TResult>> action, CancellationToken token = default);
}
