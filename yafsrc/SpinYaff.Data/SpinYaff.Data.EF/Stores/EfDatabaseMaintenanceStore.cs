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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Objects;

/// <summary>
/// The database tools on the EF engine (50-12): the statements of the provider
/// (<see cref="IYafDbProvider.Maintenance"/>), run on the connection of the context. The results are the ones of the
/// OrmLite engine.
/// </summary>
/// <param name="factory">The context factory.</param>
internal class EfDatabaseMaintenanceStore(IYafDbContextFactory factory) : IDatabaseMaintenanceStore
{
    /// <inheritdoc />
    public string ServerName
    {
        get
        {
            using var context = factory.CreateDbContext();

            return Sql(context).ServerName;
        }
    }

    /// <inheritdoc />
    public bool SupportsRecoveryMode
    {
        get
        {
            using var context = factory.CreateDbContext();

            return !string.IsNullOrWhiteSpace(Sql(context).ChangeRecoveryMode(string.Empty, "FULL"));
        }
    }

    /// <inheritdoc />
    public async Task<string> GetVersionAsync()
    {
        await using var context = factory.CreateDbContext();

        var sql = Sql(context);
        var version = Convert.ToString(await ScalarAsync(context, sql.Version));

        return version!.StartsWith(sql.ServerName, StringComparison.Ordinal) ? version : $"{sql.ServerName} {version}";
    }

    /// <inheritdoc />
    public async Task<int> GetSizeAsync()
    {
        await using var context = factory.CreateDbContext();

        return Convert.ToInt32(await ScalarAsync(context, Sql(context).Size));
    }

    /// <inheritdoc />
    public async Task<string> GetFragmentationInfoAsync()
    {
        await using var context = factory.CreateDbContext();

        var sql = Sql(context);

        if (string.IsNullOrWhiteSpace(sql.FragmentationInfo))
        {
            return NotSupportedText(sql);
        }

        var result = new StringBuilder();

        try
        {
            await using var command = await CommandAsync(context, sql.FragmentationInfo);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                // a row was a dictionary on the OrmLite engine: a column name once (the SQL Server statement has one twice)
                var names = new HashSet<string>(StringComparer.Ordinal);

                for (var i = 0; i < reader.FieldCount; i++)
                {
                    if (!names.Add(reader.GetName(i)))
                    {
                        continue;
                    }

                    result.AppendFormat("{0} : {1} ", reader.GetName(i), reader.IsDBNull(i) ? null : reader.GetValue(i));
                }

                result.Append("\r\n");
            }
        }
        catch (Exception)
        {
            return NotSupportedText(sql);
        }

        return result.ToString();
    }

    /// <inheritdoc />
    public async Task<string> ShrinkAsync(string objectQualifier)
    {
        await using var context = factory.CreateDbContext();

        var sql = Sql(context);

        if (sql.TablesQuery != null)
        {
            return await OptimizeAsync(context, sql, objectQualifier, sql.Shrink);
        }

        // SQL Server returns a row for each file, it starts with the id of the database (no message)
        await RunAsync(context, sql, sql.Shrink(Database(context), Tables(context)));

        return null;
    }

    /// <inheritdoc />
    public async Task<string> ReIndexAsync(string objectQualifier)
    {
        await using var context = factory.CreateDbContext();

        var sql = Sql(context);

        if (sql.TablesQuery != null)
        {
            return await OptimizeAsync(context, sql, objectQualifier, sql.ReIndex);
        }

        return await RunAsync(context, sql, sql.ReIndex(Database(context), Tables(context)));
    }

    /// <inheritdoc />
    public async Task<string> ChangeRecoveryModeAsync(string recoveryMode)
    {
        // the mode is added to the statement, only the recovery modes are allowed (it is posted by the page)
        if (recoveryMode is not ("FULL" or "SIMPLE" or "BULK_LOGGED"))
        {
            throw new ArgumentOutOfRangeException(nameof(recoveryMode), recoveryMode, "Unknown recovery mode");
        }

        await using var context = factory.CreateDbContext();

        var sql = Sql(context);

        return await RunAsync(context, sql, sql.ChangeRecoveryMode(Database(context), recoveryMode));
    }

    /// <inheritdoc />
    public RunSqlResult RunSql(string sql, int timeout)
    {
        using var context = factory.CreateDbContext();

        context.Database.OpenConnection();

        using var command = context.Database.GetDbConnection().CreateCommand();

        command.CommandTimeout = timeout;
        command.CommandType = CommandType.Text;
        command.CommandText = sql;

        return RunSqlResult.Read(command);
    }

    /// <summary>
    /// The statements of the provider.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The statements.</returns>
    private static IYafMaintenanceSql Sql(YafDbContext context)
    {
        return context.Provider.Maintenance ?? throw new NotSupportedException(
                   $"The database tools are not available for {context.Provider.ProviderName}.");
    }

    /// <summary>
    /// The text of a tool the server does not have (the text of the OrmLite engine).
    /// </summary>
    /// <param name="sql">The statements.</param>
    /// <returns>The text.</returns>
    private static string NotSupportedText(IYafMaintenanceSql sql)
    {
        return $"Not Supported by {sql.ServerName} Server";
    }

    /// <summary>
    /// The name of the database.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The name.</returns>
    private static string Database(YafDbContext context)
    {
        return context.Database.GetDbConnection().Database;
    }

    /// <summary>
    /// The tables of the forum (of the model, with the qualifier).
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The table names.</returns>
    private static List<string> Tables(YafDbContext context)
    {
        return [.. context.Model.GetEntityTypes().Select(e => e.GetTableName()).Where(t => t != null).Distinct().Order(StringComparer.Ordinal)!];
    }

    /// <summary>
    /// Runs a statement of a tool and returns its output.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="sql">The statements.</param>
    /// <param name="statement">The statement, <see langword="null"/> when the server has no such tool.</param>
    /// <returns>The output (the first value), or <see langword="null"/>.</returns>
    /// <summary>
    /// Optimizes the tables of the database whose name starts with the qualifier (<see cref="IYafMaintenanceSql.TablesQuery"/>):
    /// the errors of the tables, or the number of tables (the texts of the OrmLite engine).
    /// </summary>
    private static async Task<string> OptimizeAsync(
        YafDbContext context,
        IYafMaintenanceSql sql,
        string objectQualifier,
        Func<string, IReadOnlyList<string>, string> statement)
    {
        var tables = new List<string>();

        await using (var command = await CommandAsync(context, sql.TablesQuery))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var table = reader.GetString(0);

                if (table.StartsWith(objectQualifier ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                {
                    tables.Add(table);
                }
            }
        }

        if (tables.Count == 0)
        {
            return "No tables found";
        }

        var errors = new List<string>();

        await using (var command = await CommandAsync(context, statement(Database(context), tables)))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                if (string.Equals(reader["Msg_type"]?.ToString(), "error", StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"{reader["Table"]}: {reader["Msg_text"]}");
                }
            }
        }

        return errors.Count != 0 ? string.Join(Environment.NewLine, errors) : $"{tables.Count} tables optimized";
    }

    private static async Task<string> RunAsync(YafDbContext context, IYafMaintenanceSql sql, string statement)
    {
        // an empty statement can not be run (the text was shown as a success)
        if (string.IsNullOrWhiteSpace(statement))
        {
            throw new NotSupportedException(NotSupportedText(sql));
        }

        return (await ScalarAsync(context, statement))?.ToString();
    }

    /// <summary>
    /// Runs a query and returns its first value.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="statement">The statement.</param>
    /// <returns>The value, <see langword="null"/> for none or a database null.</returns>
    private static async Task<object> ScalarAsync(YafDbContext context, string statement)
    {
        await using var command = await CommandAsync(context, statement);

        var value = await command.ExecuteScalarAsync();

        return value is DBNull ? null : value;
    }

    /// <summary>
    /// A command on the open connection of the context.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="statement">The statement.</param>
    /// <returns>The command.</returns>
    private static async Task<DbCommand> CommandAsync(YafDbContext context, string statement)
    {
        await context.Database.OpenConnectionAsync();

        var command = context.Database.GetDbConnection().CreateCommand();

        command.CommandType = CommandType.Text;
        command.CommandText = statement;

        var commandTimeout = context.Database.GetCommandTimeout();

        if (commandTimeout.HasValue)
        {
            command.CommandTimeout = commandTimeout.Value;
        }

        return command;
    }
}
