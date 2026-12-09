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

namespace SpinYaff.Data.EF.Migrations;

using System.Linq;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

/// <summary>
/// Runs the EF migrations of the forum (50-04).
/// </summary>
public static class YafMigrator
{
    /// <summary>
    /// Whether the database has a migration of the forum (its qualifier) in its history. Not the history repository's
    /// <c>Exists()</c>: Npgsql's is always true (it creates the table and catches the error).
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>Whether the history exists.</returns>
    public static bool HasHistory(YafDbContext context)
    {
        return context.Database.GetAppliedMigrations().Any();
    }

    /// <summary>
    /// The migrations not applied yet.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The ids of the migrations.</returns>
    public static string[] PendingMigrations(YafDbContext context)
    {
        return [.. context.Database.GetPendingMigrations()];
    }

    /// <summary>
    /// Applies the migrations not applied yet, with the names (qualifier, schema) of the context.
    /// </summary>
    /// <param name="context">The context.</param>
    public static void Migrate(YafDbContext context)
    {
        using (YafMigrationNames.Use(context.Names))
        {
            context.Database.Migrate();
        }
    }

    /// <summary>
    /// Marks the baseline (the first migration) as applied without running it: the schema of a database that the
    /// OrmLite installer created or the legacy upgrade brought to the baseline.
    /// </summary>
    /// <param name="context">The context.</param>
    public static void StampBaseline(YafDbContext context)
    {
        var history = context.GetService<IHistoryRepository>();

        history.CreateIfNotExists();

        var baseline = context.Database.GetMigrations().First();

        if (history.GetAppliedMigrations().Any(m => m.MigrationId == baseline))
        {
            return;
        }

        context.Database.ExecuteSqlRaw(history.GetInsertScript(new HistoryRow(baseline, ProductInfo.GetVersion())));
    }
}
