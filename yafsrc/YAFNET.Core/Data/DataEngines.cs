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
using System.Collections.Concurrent;

using Microsoft.Extensions.Configuration;

/// <summary>
/// The data engines behind the data stores (50-05). Removed with OrmLite (50-14).
/// </summary>
internal static class DataEngines
{
    /// <summary>
    /// The OrmLite stores of <c>YAF.Core.Data.OrmLite</c> (the default).
    /// </summary>
    public const string OrmLite = "OrmLite";

    /// <summary>
    /// The EF Core stores of <c>YAF.Data.EF</c>, registered keyed with this name.
    /// </summary>
    public const string EF = "EF";
}

/// <summary>
/// Runs code on one data engine, whatever the configuration says (50-04): the upgrade of a 1.x/2.x/3.x database runs
/// its legacy steps on OrmLite until the database has the schema of the EF baseline.
/// <code>
/// using (DataEngineScope.Use(DataEngines.OrmLite)) { ... }
/// </code>
/// The scope flows with the async calls (<see cref="System.Threading.AsyncLocal{T}"/>); the stores resolved inside it
/// are of its engine.
/// </summary>
internal static class DataEngineScope
{
    private readonly static System.Threading.AsyncLocal<string> Current = new();

    /// <summary>
    /// Gets the engine of the current scope, null outside a scope.
    /// </summary>
    public static string Engine => Current.Value;

    /// <summary>
    /// Starts a scope of an engine.
    /// </summary>
    /// <param name="engine">The engine (<see cref="DataEngines"/>).</param>
    /// <returns>The scope; disposing it restores the engine of before.</returns>
    public static IDisposable Use(string engine)
    {
        var previous = Current.Value;

        Current.Value = engine;

        return new Restore(previous);
    }

    /// <summary>
    /// Restores the engine of before the scope.
    /// </summary>
    /// <param name="previous">The engine of before.</param>
    private sealed class Restore(string previous) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            Current.Value = previous;
        }
    }
}

/// <summary>
/// Selects the data engine of a data store.
/// </summary>
internal interface IDataEngineSelector
{
    /// <summary>
    /// Gets the engine of a store interface (<see cref="DataEngines"/>).
    /// </summary>
    /// <param name="storeType">The store interface, e.g. <c>ITopicStore</c> or <c>IKeyedEntityStore&lt;Topic&gt;</c>.</param>
    /// <returns>The engine.</returns>
    string EngineOf(Type storeType);
}

/// <summary>
/// The engine switch of the configuration:
/// <code>
/// "Data": {
///   "Engine": "EF",                               // the default of all stores: OrmLite (default) or EF
///   "Stores": { "ITopicStore": "OrmLite" }        // the engine of one store interface (without generic arguments)
/// }
/// </code>
/// A store that has no implementation for the selected engine uses OrmLite.
/// </summary>
/// <param name="configuration">The configuration.</param>
internal class DataEngineSelector(IConfiguration configuration) : IDataEngineSelector
{
    private readonly ConcurrentDictionary<Type, string> engines = new();

    /// <inheritdoc />
    public string EngineOf(Type storeType)
    {
        return this.engines.GetOrAdd(
            storeType,
            type =>
            {
                var name = type.IsGenericType ? type.Name[..type.Name.IndexOf('`')] : type.Name;

                var engine = configuration[$"Data:Stores:{name}"];

                if (string.IsNullOrWhiteSpace(engine))
                {
                    engine = configuration["Data:Engine"];
                }

                return string.Equals(engine?.Trim(), DataEngines.EF, StringComparison.OrdinalIgnoreCase)
                           ? DataEngines.EF
                           : DataEngines.OrmLite;
            });
    }
}
