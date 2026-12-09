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

namespace SpinYaff.Core.Data;

using System;

/// <summary>
/// The data engines behind the data stores. The stores of the forum are the EF stores (50-14); the OrmLite stores are
/// only used by the legacy upgrade steps (50-04), registered with the key <see cref="OrmLite"/>.
/// </summary>
internal static class DataEngines
{
    /// <summary>
    /// The key of the OrmLite stores of the legacy upgrade steps.
    /// </summary>
    public const string OrmLite = "OrmLite";
}

/// <summary>
/// Runs code on the OrmLite stores of the legacy upgrade (50-04): the upgrade of a 1.x/2.x/3.x database runs its legacy
/// steps on OrmLite until the database has the schema of the EF baseline.
/// <code>
/// using (DataEngineScope.Use(DataEngines.OrmLite)) { ... }
/// </code>
/// The scope flows with the async calls (<see cref="System.Threading.AsyncLocal{T}"/>); the stores resolved inside it
/// are of its engine, where it has one.
/// </summary>
internal static class DataEngineScope
{
    private readonly static System.Threading.AsyncLocal<string> Current = new();

    /// <summary>
    /// Gets the engine of the current scope, null outside a scope (the EF stores).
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
