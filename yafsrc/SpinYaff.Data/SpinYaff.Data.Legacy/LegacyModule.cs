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

namespace SpinYaff.Data.Legacy;

using Autofac.Core;

using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;

using global::MySql.Data.MySqlClient;

using Npgsql;

using SpinYaff.Core.Data;
using SpinYaff.Data.Legacy.MySql;
using SpinYaff.Data.Legacy.PostgreSQL;
using SpinYaff.Data.Legacy.Sqlite;
using SpinYaff.Data.Legacy.SqlServer;
using SpinYaff.Types.Interfaces.Data.Stores;

/// <summary>
/// The legacy upgrade (50-14): the OrmLite database access of each database, the OrmLite stores (with the key
/// <see cref="DataEngines.OrmLite"/>, used inside a <see cref="DataEngineScope"/>), the upgrade steps and
/// <see cref="ILegacyUpgrade"/>.
/// </summary>
public class LegacyModule : Module
{
    /// <inheritdoc />
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<DbAccessProvider>().As<IDbAccessProvider>().SingleInstance();
        builder.Register(c => c.Resolve<IComponentContext>().Resolve<IDbAccessProvider>().Instance).As<IDbAccess>()
            .InstancePerDependency().PreserveExistingDefaults();

        RegisterDbAccess<SqlServerDbAccess>(builder, SqlClientFactory.Instance, SqlServerDbAccess.ProviderTypeName);
        RegisterDbAccess<MySqlDbAccess>(builder, MySqlClientFactory.Instance, MySqlDbAccess.ProviderTypeName);
        RegisterDbAccess<PostgreSQLDbAccess>(builder, NpgsqlFactory.Instance, PostgreSQLDbAccess.ProviderTypeName);

        // both SQLite forums (System.Data.SQLite and Microsoft.Data.Sqlite) upgrade with Microsoft.Data.Sqlite, the
        // library of EF Core (50-13)
        RegisterDbAccess<SqliteDbAccess>(builder, SqliteFactory.Instance, [.. SqliteDbAccess.ProviderTypeNames]);

        // the OrmLite stores of the legacy upgrade steps
        builder.RegisterAssemblyTypes(this.ThisAssembly)
            .Where(
                t => t.Namespace == "SpinYaff.Data.Legacy.Stores" && t.Name.StartsWith("OrmLite", StringComparison.Ordinal) &&
                     t.Name.EndsWith("Store", StringComparison.Ordinal) && !t.IsAbstract && !t.IsGenericTypeDefinition)
            .As(t => Array.ConvertAll(t.GetInterfaces(), i => (Service)new KeyedService(DataEngines.OrmLite, i)))
            .InstancePerDependency();

        builder.RegisterGeneric(typeof(Stores.OrmLiteEntityStore<>)).Keyed(DataEngines.OrmLite, typeof(IEntityStore<>))
            .InstancePerDependency();
        builder.RegisterGeneric(typeof(Stores.OrmLiteKeyedEntityStore<>))
            .Keyed(DataEngines.OrmLite, typeof(IKeyedEntityStore<>)).InstancePerDependency();

        // the upgrade steps
        builder.RegisterAssemblyTypes(this.ThisAssembly).AssignableTo<IRepositoryMigration>().AsSelf()
            .PreserveExistingDefaults();

        builder.RegisterType<LegacyUpgrade>().As<ILegacyUpgrade>().InstancePerDependency();
    }

    /// <summary>
    /// Registers the database access of a database, named with its provider names.
    /// </summary>
    /// <typeparam name="TDbAccess">The database access.</typeparam>
    /// <param name="builder">The container builder.</param>
    /// <param name="factory">The ADO.NET provider of the database.</param>
    /// <param name="providerNames">The provider names (<see cref="BoardConfiguration.ConnectionProviderName"/>).</param>
    private static void RegisterDbAccess<TDbAccess>(
        ContainerBuilder builder,
        DbProviderFactory factory,
        params string[] providerNames)
        where TDbAccess : IDbAccess
    {
        foreach (var name in providerNames)
        {
            builder.RegisterType<TDbAccess>().Named<IDbAccess>(name)
                .WithParameter(TypedParameter.From<Func<string, DbProviderFactory>>(_ => factory))
                .InstancePerLifetimeScope();
        }
    }
}
