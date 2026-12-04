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

namespace YAF.Data.EF.PostgreSQL;

using System;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

/// <summary>
/// The PostgreSQL provider of the EF data layer (50-02).
/// </summary>
public class PostgreSqlYafDbProvider : IYafDbProvider
{
    /// <summary>
    /// The provider name (<c>BoardConfiguration.ConnectionProviderName</c>), the same as the OrmLite provider's.
    /// </summary>
    public const string Name = "Npgsql Data Provider";

    /// <summary>
    /// The UTC dates: OrmLite writes and reads the dates as UTC (<c>DateStyle = Utc</c>) into
    /// <c>timestamp without time zone</c> columns. The values are written without a kind (in UTC) and read as UTC.
    /// </summary>
    private readonly static ValueConverter<DateTime, DateTime> UtcDateTime = new(
        v => DateTime.SpecifyKind(v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v, DateTimeKind.Unspecified),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    /// <inheritdoc />
    public string ProviderName => Name;

    /// <inheritdoc />
    public YafDbNames CreateNames(string qualifier, string schema)
    {
        return new PostgreSqlYafDbNames(qualifier, schema);
    }

    /// <inheritdoc />
    public void Configure(DbContextOptionsBuilder options, string connectionString, YafDbNames names, int? commandTimeout)
    {
        options.UseNpgsql(
            connectionString,
            npgsql =>
            {
                npgsql.MigrationsHistoryTable(names.Table("__EFMigrationsHistory"), names.Schema);
                npgsql.MigrationsAssembly(typeof(PostgreSqlYafDbProvider).Assembly.GetName().Name);

                if (commandTimeout is > 0)
                {
                    npgsql.CommandTimeout(commandTimeout.Value);
                }
            });
    }

    /// <inheritdoc />
    public void ConfigureModel(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.IsMaxTextColumn || property.IsDefaultLengthTextColumn)
                {
                    property.SetColumnType("text");
                }
                else if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                {
                    property.SetColumnType("timestamp without time zone");
                    property.SetValueConverter(UtcDateTime);
                }
            }

            // OrmLite creates the auto increment keys as serial columns
            foreach (var key in entityType.GetKeys())
            {
                foreach (var property in key.Properties)
                {
                    if (property.ValueGenerated == ValueGenerated.OnAdd &&
                        property.ClrType == typeof(int))
                    {
                        property.SetValueGenerationStrategy(NpgsqlValueGenerationStrategy.SerialColumn);
                    }
                }
            }
        }
    }
}

/// <summary>
/// The PostgreSQL names: the primary keys are named <c>{table}_pkey</c> (the PostgreSQL default, which the OrmLite
/// dialect uses too).
/// </summary>
/// <param name="qualifier">The object qualifier.</param>
/// <param name="schema">The schema.</param>
public class PostgreSqlYafDbNames(string qualifier, string schema) : YafDbNames(qualifier, schema)
{
    /// <inheritdoc />
    public override string PrimaryKey(string modelName)
    {
        return $"{this.Table(modelName)}_pkey";
    }
}
