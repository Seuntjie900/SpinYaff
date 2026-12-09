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

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Threading.Tasks;

using ServiceStack.OrmLite;

using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Objects;

/// <summary>
/// The database tools on the OrmLite engine: the statements of its dialect provider, run through
/// <see cref="IDbAccess"/> (moved from <c>MaintenanceService</c>, 50-12).
/// </summary>
internal class OrmLiteDatabaseMaintenanceStore : IDatabaseMaintenanceStore
{
    /// <summary>
    /// The database access.
    /// </summary>
    private readonly IDbAccess dbAccess;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteDatabaseMaintenanceStore"/> class.
    /// </summary>
    /// <param name="dbAccess">The database access.</param>
    public OrmLiteDatabaseMaintenanceStore(IDbAccess dbAccess)
    {
        this.dbAccess = dbAccess;
    }

    /// <inheritdoc />
    public string ServerName => OrmLiteConfig.DialectProvider.SQLServerName();

    /// <inheritdoc />
    public bool SupportsRecoveryMode
    {
        get
        {
            try
            {
                // the statement is only made, not run (an empty statement: the database has no recovery mode)
                return OrmLiteConfig.DialectProvider.ChangeRecoveryMode(string.Empty, "FULL").IsSet();
            }
            catch (NotImplementedException)
            {
                return false;
            }
        }
    }

    /// <inheritdoc />
    public Task<string> GetVersionAsync()
    {
        return this.dbAccess.GetSqlVersionAsync();
    }

    /// <inheritdoc />
    public Task<int> GetSizeAsync()
    {
        return this.dbAccess.GetDatabaseSizeAsync();
    }

    /// <inheritdoc />
    public Task<string> GetFragmentationInfoAsync()
    {
        return this.dbAccess.GetDatabaseFragmentationInfoAsync();
    }

    /// <inheritdoc />
    public Task<string> ShrinkAsync(string objectQualifier)
    {
        return this.dbAccess.ShrinkDatabaseAsync(objectQualifier);
    }

    /// <inheritdoc />
    public Task<string> ReIndexAsync(string objectQualifier)
    {
        return this.dbAccess.ReIndexDatabaseAsync(objectQualifier);
    }

    /// <inheritdoc />
    public Task<string> ChangeRecoveryModeAsync(string recoveryMode)
    {
        return this.dbAccess.ChangeRecoveryModeAsync(recoveryMode);
    }

    /// <inheritdoc />
    public RunSqlResult RunSql(string sql, int timeout)
    {
        return this.dbAccess.RunSql(sql, timeout);
    }
}
