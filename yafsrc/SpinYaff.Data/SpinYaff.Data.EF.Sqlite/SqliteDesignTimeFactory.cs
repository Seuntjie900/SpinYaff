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

namespace SpinYaff.Data.EF.Sqlite;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using SpinYaff.Data.EF.Migrations;

/// <summary>
/// The context of <c>dotnet ef migrations add</c> (50-04, 50-13): the model with the placeholder qualifier, so the
/// generated migrations hold no literal qualifier (see <see cref="YafMigration"/>). Generate with the provider project
/// as the startup project:
/// <code>
/// dotnet ef migrations add &lt;Name&gt; -p SpinYaff.Data/SpinYaff.Data.EF.Sqlite -s SpinYaff.Data/SpinYaff.Data.EF.Sqlite -o Migrations
/// </code>
/// Then change the base class of the new migration to <see cref="YafMigration"/>.
/// </summary>
internal class SqliteDesignTimeFactory : IDesignTimeDbContextFactory<YafDbContext>
{
    /// <inheritdoc />
    public YafDbContext CreateDbContext(string[] args)
    {
        var provider = new SqliteYafDbProvider(SqliteYafDbProvider.MicrosoftDataSqlite);

        var options = new DbContextOptionsBuilder<YafDbContext>()
            .UseYaf(provider, "Data Source=:memory:", provider.CreateNames(YafMigrationNames.Placeholder, null));

        return new YafDbContext(options.Options);
    }
}
