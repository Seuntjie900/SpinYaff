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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Data.EF.Sqlite;

using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore.Diagnostics;

/// <summary>
/// Sets SQLite's busy timeout on every connection EF opens, so a request that finds the database locked by a writer
/// waits in SQLite just until the lock is free. Without it Microsoft.Data.Sqlite retries a locked command itself and
/// sleeps 150 ms between the tries, which halved the requests per second of the pages that write under parallel
/// requests (docs/perf/ormlite-vs-efcore.md, finding 1). The OrmLite provider did the same with System.Data.SQLite.
/// </summary>
internal sealed class SqliteBusyTimeoutInterceptor : DbConnectionInterceptor
{
    /// <summary>
    /// The busy timeout in milliseconds, the one of the OrmLite provider (<c>SqliteDbInformation.WithConcurrencySettings</c>).
    /// </summary>
    public const int BusyTimeoutMilliseconds = 5000;

    /// <summary>
    /// The instance, the interceptor keeps no state.
    /// </summary>
    public static readonly SqliteBusyTimeoutInterceptor Instance = new();

    /// <summary>
    /// The pragma.
    /// </summary>
    private static readonly string Pragma = $"PRAGMA busy_timeout={BusyTimeoutMilliseconds};";

    /// <inheritdoc />
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = connection.CreateCommand();
        command.CommandText = Pragma;
        command.ExecuteNonQuery();
    }

    /// <inheritdoc />
    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = Pragma;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
