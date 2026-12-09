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

using SpinYaff.Data.Legacy.Migrations;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite schema: the migrations from <see cref="Migration01"/> on and the views of the provider
/// (<see cref="IDbInformation"/>). Moved unchanged from <c>InstallService.InitializeDatabase</c> (50-04).
/// </summary>
/// <param name="dbAccess">The database access.</param>
internal class OrmLiteDatabaseSchemaStore(IDbAccess dbAccess) : IDatabaseSchemaStore
{
    /// <inheritdoc />
    public void Create()
    {
        var migrator = new Migrator(dbAccess.ResolveDbFactory(), typeof(Migration01));

        migrator.Run();

        // the views of a database that was already initialized (an install that is continued) are created again:
        // SQLite, MySQL and PostgreSQL failed with "view already exists" and the install could not be finished
        dbAccess.Execute(
            dbCommand =>
            {
                dbCommand.Connection.DropView<VAccess>();
                dbCommand.Connection.DropView<VAccessFull>();
                dbCommand.Connection.DropView<VaccessGroup>();
                dbCommand.Connection.DropView<VaccessNull>();
                dbCommand.Connection.DropView<VaccessUser>();

                return true;
            });

        // Create views
        dbAccess.Execute(dbCommand => dbAccess.Information.CreateViews(dbAccess, dbCommand));

        dbAccess.Execute(dbCommand => dbAccess.Information.CreateIndexViews(dbAccess, dbCommand));
    }

    /// <inheritdoc />
    public void CompleteUpgrade()
    {
        // the upgrade steps are the OrmLite migrations
    }

    /// <inheritdoc />
    public bool TestConnection(out string errorMessage)
    {
        return dbAccess.TestConnection(out errorMessage);
    }
}
