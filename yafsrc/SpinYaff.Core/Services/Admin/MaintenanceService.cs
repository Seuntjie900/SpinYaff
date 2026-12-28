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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Threading.Tasks;

using SpinYaff.Core.Data;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Objects;

/// <summary>
/// The maintenance of the database (moved from the ReIndex and RunSql pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class MaintenanceService : IMaintenanceService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MaintenanceService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public MaintenanceService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <summary>
    /// Gets the database tools (50-12).
    /// </summary>
    private IDatabaseMaintenanceStore Store =>
        this.Get<IDatabaseMaintenanceStore>();

    /// <inheritdoc />
    public (string ServerName, bool SupportsRecoveryMode) GetServerInfo(IForumActor host)
    {
        CheckHost(host);

        var store = this.Store;

        return (store.ServerName, store.SupportsRecoveryMode);
    }

    /// <inheritdoc />
    public Task<string> GetSqlVersionAsync(IForumActor host)
    {
        CheckHost(host);

        return this.Store.GetVersionAsync();
    }

    /// <inheritdoc />
    public async Task<int?> GetDatabaseSizeAsync(IForumActor host)
    {
        CheckHost(host);

        try
        {
            return await this.Store.GetSizeAsync();
        }
        catch (Exception)
        {
            // e.g. the database user can't read the size
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> GetFragmentationInfoAsync(IForumActor host)
    {
        CheckHost(host);

        try
        {
            return ServiceResult.Ok(await this.Store.GetFragmentationInfoAsync());
        }
        catch (Exception ex)
        {
            return ServiceResult<string>.From(ServiceResult.FailText($"Failure: {ex.Message}"));
        }
    }

    /// <inheritdoc />
    public Task<ServiceResult<string>> ChangeRecoveryModeAsync(IForumActor host, string mode)
    {
        CheckHost(host);

        return RunAsync(() => this.Store.ChangeRecoveryModeAsync(mode));
    }

    /// <inheritdoc />
    public Task<ServiceResult<string>> ReIndexAsync(IForumActor host)
    {
        CheckHost(host);

        return RunAsync(
            () => this.Store.ReIndexAsync(this.Get<BoardConfiguration>().DatabaseObjectQualifier));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<(string Output, int Size)>> ShrinkAsync(IForumActor host)
    {
        CheckHost(host);

        var size = 0;

        var result = await RunAsync(
                         async () =>
                         {
                             var output = await this.Store.ShrinkAsync(this.Get<BoardConfiguration>().DatabaseObjectQualifier);

                             // the database user can't always read the size, the shrink is done anyway
                             size = await this.GetDatabaseSizeAsync(host) ?? 0;

                             return output;
                         });

        return result.Succeeded
                   ? ServiceResult.Ok((result.Value, size))
                   : ServiceResult<(string Output, int Size)>.From(result);
    }

    /// <inheritdoc />
    public ServiceResult<RunSqlResult> RunSql(IForumActor host, string sql)
    {
        ArgumentNullException.ThrowIfNull(host);

        if (!host.IsHostAdmin)
        {
            return ServiceResult<RunSqlResult>.From(ServiceResult.AccessDenied());
        }

        return ServiceResult.Ok(
            this.Store.RunSql(
                CommandTextHelpers.GetCommandTextReplaced(sql.Trim()),
                SpinYaff.Configuration.Config.SqlCommandTimeout));
    }

    /// <summary>
    /// Runs an operation of the database with the messages of the page.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The output, a warning for an operation the database doesn't support, or the error.</returns>
    private static async Task<ServiceResult<string>> RunAsync(Func<Task<string>> operation)
    {
        try
        {
            return ServiceResult.Ok(await operation());
        }
        catch (NotSupportedException error)
        {
            return ServiceResult<string>.From(ServiceResult.FailText(error.Message, MessageTypes.warning));
        }
        catch (Exception error)
        {
            // e.g. the database user is not allowed to change it
            return ServiceResult<string>.From(
                ServiceResult.Fail(
                    new ServiceError("ADMIN_REINDEX", "INDEX_STATS_FAIL", [error.Message]),
                    MessageTypes.danger));
        }
    }

    /// <summary>
    /// Only host admins maintain the database.
    /// </summary>
    /// <param name="host">The actor.</param>
    private static void CheckHost(IForumActor host)
    {
        ArgumentNullException.ThrowIfNull(host);

        if (!host.IsHostAdmin)
        {
            throw new UnauthorizedAccessException("Only host admins maintain the database.");
        }
    }
}
