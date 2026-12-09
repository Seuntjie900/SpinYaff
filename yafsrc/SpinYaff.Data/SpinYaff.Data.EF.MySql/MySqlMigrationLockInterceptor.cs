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

namespace SpinYaff.Data.EF.MySql;

using System.Data.Common;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore.Diagnostics;

/// <summary>
/// The lock of the migrations on MariaDB (50-13): the provider waits for it with <c>GET_LOCK(name, -1)</c>, which
/// MySQL takes as no timeout and MariaDB answers with NULL (the migrations failed on MariaDB, the database of the
/// upgrade tests). The wait gets a timeout of a day (an other install or upgrade of the forum runs), and the result
/// is a BIGINT as on MySQL (MariaDB returns an INT, the provider reads a long).
/// </summary>
internal sealed partial class MySqlMigrationLockInterceptor : DbCommandInterceptor
{
    /// <summary>
    /// The instance.
    /// </summary>
    public static readonly MySqlMigrationLockInterceptor Instance = new();

    /// <inheritdoc />
    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result)
    {
        Rewrite(command);

        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Rewrite(command);

        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        Rewrite(command);

        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Rewrite(command);

        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        Rewrite(command);

        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Rewrite(command);

        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override object ScalarExecuted(DbCommand command, CommandExecutedEventData eventData, object result)
    {
        return Widen(command, result);
    }

    /// <inheritdoc />
    public override ValueTask<object> ScalarExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        object result,
        CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(Widen(command, result));
    }

    private static void Rewrite(DbCommand command)
    {
        if (command.CommandText.Contains("GET_LOCK", System.StringComparison.OrdinalIgnoreCase))
        {
            command.CommandText = NoTimeout().Replace(command.CommandText, "GET_LOCK($1, 86400)");
        }
    }

    private static object Widen(DbCommand command, object result)
    {
        return result is int value && command.CommandText.Contains("GET_LOCK", System.StringComparison.OrdinalIgnoreCase) ? (long)value : result;
    }

    [GeneratedRegex(@"GET_LOCK\(([^,()]+),\s*-1\s*\)", RegexOptions.IgnoreCase)]
    private static partial Regex NoTimeout();
}
