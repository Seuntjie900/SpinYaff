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

namespace YAF.Core.Services.Admin;

using System;
using System.Threading.Tasks;

using ServiceStack.OrmLite;

using YAF.Core.Data;
using YAF.Types.Attributes;
using YAF.Types.Constants;
using YAF.Types.Objects;

/// <summary>
/// The maintenance of the database (moved from the ReIndex and RunSql pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
public class MaintenanceService : IMaintenanceService, IHaveServiceLocator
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

    /// <inheritdoc />
    public (string ServerName, bool SupportsRecoveryMode) GetServerInfo(IForumActor host)
    {
        CheckHost(host);

        var dialect = OrmLiteConfig.DialectProvider;

        bool supportsRecoveryMode;

        try
        {
            // the statement is only made, not run (an empty statement: the database has no recovery mode)
            supportsRecoveryMode = dialect.ChangeRecoveryMode(string.Empty, "FULL").IsSet();
        }
        catch (NotImplementedException)
        {
            supportsRecoveryMode = false;
        }

        return (dialect.SQLServerName(), supportsRecoveryMode);
    }

    /// <inheritdoc />
    public Task<string> GetSqlVersionAsync(IForumActor host)
    {
        CheckHost(host);

        return this.Get<IDbAccess>().GetSqlVersionAsync();
    }

    /// <inheritdoc />
    public async Task<int?> GetDatabaseSizeAsync(IForumActor host)
    {
        CheckHost(host);

        try
        {
            return await this.Get<IDbAccess>().GetDatabaseSizeAsync();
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
            return ServiceResult.Ok(await this.Get<IDbAccess>().GetDatabaseFragmentationInfoAsync());
        }
        catch (Exception ex)
        {
            return ServiceResult<string>.From(ServiceResult.FailText($"Failure: {ex}"));
        }
    }

    /// <inheritdoc />
    public Task<ServiceResult<string>> ChangeRecoveryModeAsync(IForumActor host, string mode)
    {
        CheckHost(host);

        return RunAsync(() => this.Get<IDbAccess>().ChangeRecoveryModeAsync(mode));
    }

    /// <inheritdoc />
    public Task<ServiceResult<string>> ReIndexAsync(IForumActor host)
    {
        CheckHost(host);

        return RunAsync(
            () => this.Get<IDbAccess>().ReIndexDatabaseAsync(this.Get<BoardConfiguration>().DatabaseObjectQualifier));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<(string Output, int Size)>> ShrinkAsync(IForumActor host)
    {
        CheckHost(host);

        var size = 0;

        var result = await RunAsync(
                         async () =>
                         {
                             var output = await this.Get<IDbAccess>()
                                              .ShrinkDatabaseAsync(this.Get<BoardConfiguration>().DatabaseObjectQualifier);

                             size = await this.Get<IDbAccess>().GetDatabaseSizeAsync();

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
            this.Get<IDbAccess>().RunSql(
                CommandTextHelpers.GetCommandTextReplaced(sql.Trim()),
                YAF.Configuration.Config.SqlCommandTimeout));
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
