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

namespace YAF.Core.Data;

using System;
using System.Collections.Generic;

/// <summary>
/// The basic repository.
/// </summary>
/// <typeparam name="T">
/// </typeparam>
public class BasicRepository<T> : IRepository<T>, IDataStoreHost
    where T : IEntity
{
    /// <summary>
    /// The scope the data stores of this repository are resolved from.
    /// </summary>
    private readonly ILifetimeScope scope;

    /// <summary>
    /// The data stores of this repository (one per store type, bound to this repository).
    /// </summary>
    private readonly Dictionary<Type, object> stores = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="BasicRepository{T}"/> class.
    /// </summary>
    /// <param name="dbAccess">The database access.</param>
    /// <param name="raiseEvent">The raise event.</param>
    /// <param name="raiseAsyncEvent">The raise asynchronous event.</param>
    /// <param name="haveBoardId">The have board identifier.</param>
    /// <param name="scope">The scope the data stores are resolved from.</param>
    public BasicRepository(
        IDbAccess dbAccess,
        IRaiseEvent raiseEvent,
        IRaiseEventAsync raiseAsyncEvent,
        IHaveBoardID haveBoardId,
        ILifetimeScope scope)
    {
        this.scope = scope;
        this.DbAccess = dbAccess;
        this.DbEvent = raiseEvent;
        this.DbAsyncEvent = raiseAsyncEvent;
        this.BoardID = haveBoardId.BoardID;
    }

    /// <summary>
    ///     Gets or sets the board id.
    /// </summary>
    public int BoardID { get; set; }

    /// <summary>
    /// Gets the database access.
    /// </summary>
    public IDbAccess DbAccess { get; }

    /// <summary>
    ///     Gets the database event.
    /// </summary>
    public IRaiseEvent DbEvent { get; }

    /// <summary>
    /// Gets the database asynchronous event.
    /// </summary>
    /// <value>The database asynchronous event.</value>
    public IRaiseEventAsync DbAsyncEvent { get; }

    /// <summary>
    /// Gets the data store <typeparamref name="TStore"/> bound to this repository (50-01): it is resolved once per
    /// repository, with this repository as its <see cref="IRepository{T}"/>.
    /// </summary>
    /// <typeparam name="TStore">The store interface.</typeparam>
    /// <returns>The store.</returns>
    public TStore Get<TStore>()
        where TStore : class
    {
        lock (this.stores)
        {
            if (!this.stores.TryGetValue(typeof(TStore), out var store))
            {
                var repository = new TypedParameter(typeof(IRepository<T>), this);
                var engine = this.scope.TryResolve<IDataEngineSelector>(out var selector) ? selector.EngineOf(typeof(TStore)) : DataEngines.OrmLite;

                // the engine of the configuration (50-05), OrmLite when the engine has no such store
                store = engine != DataEngines.OrmLite && this.scope.IsRegisteredWithKey<TStore>(engine)
                            ? this.scope.ResolveKeyed<TStore>(engine, repository)
                            : this.scope.Resolve<TStore>(repository);
                this.stores[typeof(TStore)] = store;
            }

            return (TStore)store;
        }
    }
}