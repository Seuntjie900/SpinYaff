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

using System;
using System.Data.Common;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore.Diagnostics;

/// <summary>
/// A span ("activity") for each database command of the forum contexts, on the activity source
/// <c>SpinYaff.Data</c>: the forum exports them with its traces (OpenTelemetry). Without a listener of the source the
/// commands start nothing.
/// </summary>
internal sealed class DbCommandActivityInterceptor : DbCommandInterceptor
{
    /// <summary>
    /// The name of the activity source.
    /// </summary>
    public const string ActivitySourceName = "SpinYaff.Data";

    /// <summary>
    /// The activities of the running commands.
    /// </summary>
    private static readonly ConditionalWeakTable<DbCommand, Activity> Activities = new();

    /// <summary>
    /// Gets the activity source of the database commands.
    /// </summary>
    public static ActivitySource Source { get; } = new(ActivitySourceName);

    /// <summary>
    /// Gets the instance.
    /// </summary>
    public static DbCommandActivityInterceptor Instance { get; } = new();

    /// <inheritdoc />
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        Start(command);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Start(command);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result)
    {
        Start(command);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Start(command);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        Start(command);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Start(command);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
    {
        Stop(command, null);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        Stop(command, null);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override object ScalarExecuted(DbCommand command, CommandExecutedEventData eventData, object result)
    {
        Stop(command, null);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<object> ScalarExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        object result,
        CancellationToken cancellationToken = default)
    {
        Stop(command, null);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override int NonQueryExecuted(DbCommand command, CommandExecutedEventData eventData, int result)
    {
        Stop(command, null);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        Stop(command, null);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override void CommandFailed(DbCommand command, CommandErrorEventData eventData)
    {
        Stop(command, eventData.Exception);
    }

    /// <inheritdoc />
    public override Task CommandFailedAsync(
        DbCommand command,
        CommandErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        Stop(command, eventData.Exception);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override void CommandCanceled(DbCommand command, CommandEndEventData eventData)
    {
        Stop(command, null);
    }

    /// <inheritdoc />
    public override Task CommandCanceledAsync(
        DbCommand command,
        CommandEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        Stop(command, null);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Starts the activity of a command.
    /// </summary>
    /// <param name="command">The command.</param>
    private static void Start(DbCommand command)
    {
        if (!Source.HasListeners())
        {
            return;
        }

        var system = SystemName(command.Connection);
        var database = command.Connection?.Database;

        var activity = Source.StartActivity(
            string.IsNullOrEmpty(database) ? $"{Operation(command.CommandText)} {system}" : $"{Operation(command.CommandText)} {database}",
            ActivityKind.Client);

        if (activity is null)
        {
            return;
        }

        if (activity.IsAllDataRequested)
        {
            // the text has the parameters, not their values
            activity.SetTag("db.system.name", system);
            activity.SetTag("db.namespace", database);
            activity.SetTag("db.query.text", command.CommandText);
        }

        Activities.AddOrUpdate(command, activity);
    }

    /// <summary>
    /// Ends the activity of a command.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="exception">The exception of a failed command; the service that called it records it.</param>
    private static void Stop(DbCommand command, Exception exception)
    {
        if (!Activities.TryGetValue(command, out var activity))
        {
            return;
        }

        Activities.Remove(command);

        if (exception is not null)
        {
            activity.SetStatus(ActivityStatusCode.Error, exception.Message);
            activity.SetTag("error.type", exception.GetType().FullName);
        }

        activity.Dispose();
    }

    /// <summary>
    /// The first word of the command text (SELECT, INSERT, ...).
    /// </summary>
    /// <param name="commandText">The command text.</param>
    /// <returns>The operation.</returns>
    private static string Operation(string commandText)
    {
        var text = commandText.AsSpan().TrimStart();
        var end = text.IndexOfAny(' ', '\r', '\n');
        var word = end < 0 ? text : text[..end];

        return word.Length is > 0 and <= 16 ? word.ToString().ToUpperInvariant() : "QUERY";
    }

    /// <summary>
    /// The OpenTelemetry name of the database system of a connection.
    /// </summary>
    /// <param name="connection">The connection.</param>
    /// <returns>The name.</returns>
    private static string SystemName(DbConnection connection)
    {
        var name = connection?.GetType().FullName ?? string.Empty;

        if (name.Contains("SqlClient", StringComparison.Ordinal))
        {
            return "microsoft.sql_server";
        }

        if (name.Contains("Npgsql", StringComparison.Ordinal))
        {
            return "postgresql";
        }

        if (name.Contains("MySql", StringComparison.OrdinalIgnoreCase))
        {
            return "mysql";
        }

        return name.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) ? "sqlite" : "other_sql";
    }
}
