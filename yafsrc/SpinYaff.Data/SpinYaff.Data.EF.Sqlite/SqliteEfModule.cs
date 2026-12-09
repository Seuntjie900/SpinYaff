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

using Autofac;

using SpinYaff.Types.Interfaces.Data;

/// <summary>
/// Registers the SQLite provider of the EF data layer (50-13), once for each provider name of the SQLite forums.
/// </summary>
internal class SqliteEfModule : Module
{
    /// <inheritdoc />
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterInstance(new SqliteYafDbProvider(SqliteYafDbProvider.SystemDataSqlite)).As<IYafDbProvider>();
        builder.RegisterInstance(new SqliteYafDbProvider(SqliteYafDbProvider.MicrosoftDataSqlite)).As<IYafDbProvider>();

        foreach (var name in (string[])[SqliteYafDbProvider.SystemDataSqlite, SqliteYafDbProvider.MicrosoftDataSqlite])
        {
            builder.RegisterType<SqliteDbBackupProvider>().Named<IDbBackupProvider>(name).InstancePerLifetimeScope();
        }
    }
}
