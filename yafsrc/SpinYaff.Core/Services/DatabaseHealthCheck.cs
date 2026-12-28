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

namespace SpinYaff.Core.Services;

using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Diagnostics.HealthChecks;

using SpinYaff.Types.Interfaces.Data.Stores;

/// <summary>
/// The health check of the forum: the database answers. A forum that is not installed yet is healthy too (it shows the
/// install wizard).
/// </summary>
/// <param name="schemaStore">The schema store, created when the check runs.</param>
internal class DatabaseHealthCheck(Func<IDatabaseSchemaStore> schemaStore) : IHealthCheck
{
    /// <summary>
    /// The name of the check.
    /// </summary>
    public const string Name = "spinyaff-database";

    /// <summary>
    /// Opens a connection to the database.
    /// </summary>
    /// <param name="context">The context of the check.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result: healthy, or unhealthy with the error of the database (it is logged, not shown).</returns>
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            schemaStore().TestConnection(out var error)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy(error));
    }
}
