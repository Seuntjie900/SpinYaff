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

using Microsoft.EntityFrameworkCore;

using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Data.EF.Migrations;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF schema (50-04): the migrations of the provider assembly (the baseline and the ones after it).
/// </summary>
/// <param name="factory">The context factory.</param>
internal class EfDatabaseSchemaStore(IYafDbContextFactory factory) : IDatabaseSchemaStore
{
    /// <inheritdoc />
    public void Create()
    {
        using var context = factory.CreateDbContext();

        // an install that is continued on a database with the tables of the OrmLite installer (no EF history): its
        // schema is the baseline
        if (!YafMigrator.HasHistory(context) && RegistryExists(context))
        {
            YafMigrator.StampBaseline(context);
        }

        YafMigrator.Migrate(context);
    }

    /// <inheritdoc />
    public void CompleteUpgrade()
    {
        using var context = factory.CreateDbContext();

        // the OrmLite migrations brought the database to the baseline
        if (!YafMigrator.HasHistory(context))
        {
            YafMigrator.StampBaseline(context);
        }

        YafMigrator.Migrate(context);
    }

    /// <inheritdoc />
    public bool TestConnection(out string errorMessage)
    {
        errorMessage = string.Empty;

        try
        {
            using var context = factory.CreateDbContext();

            // the connection itself, not through the execution strategy: a missing database is a transient error on
            // SQL Server, the retries took minutes and wrapped the error (50-13)
            // (closed, not disposed: the connection belongs to the context of the pool)
            var connection = context.Database.GetDbConnection();

            connection.Open();
            connection.Close();

            return true;
        }
        catch (Exception x) when (x is System.Data.Common.DbException or ArgumentException or InvalidOperationException)
        {
            // unable to connect, or a wrong or missing connection string
            // the message of the OrmLite engine: the one of the database
            errorMessage = x.Message;

            return false;
        }
    }

    /// <summary>
    /// Whether the forum's tables are there (its registry table).
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>Whether the registry table exists.</returns>
    private static bool RegistryExists(YafDbContext context)
    {
        var entityType = context.Model.FindEntityType(typeof(Registry))!;

        return context.Database
                   .SqlQuery<int>(context.Provider.TableExistsQuery(entityType.GetTableName()!, entityType.GetSchema()))
                   .AsEnumerable().Single() > 0;
    }
}
