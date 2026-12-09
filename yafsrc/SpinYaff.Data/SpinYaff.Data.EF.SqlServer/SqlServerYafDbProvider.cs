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

namespace SpinYaff.Data.EF.SqlServer;

using System;
using System.Globalization;
using System.Linq;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

/// <summary>
/// The SQL Server provider of the EF data layer (50-13).
/// </summary>
internal class SqlServerYafDbProvider : IYafDbProvider
{
    /// <summary>
    /// The provider name (<c>BoardConfiguration.ConnectionProviderName</c>), the same as the OrmLite provider's.
    /// </summary>
    public const string Name = "Microsoft.Data.SqlClient";

    /// <summary>
    /// The UTC dates: OrmLite writes and reads the dates as UTC (<c>DateStyle = Utc</c>).
    /// </summary>
    private readonly static ValueConverter<DateTime, DateTime> UtcDateTime = new(
        v => DateTime.SpecifyKind(v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v, DateTimeKind.Unspecified),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    /// <inheritdoc />
    public string ProviderName => Name;

    /// <inheritdoc />
    public YafDbNames CreateNames(string qualifier, string schema)
    {
        return new YafDbNames(qualifier, schema);
    }

    /// <inheritdoc />
    public void Configure(DbContextOptionsBuilder options, string connectionString, YafDbNames names, int? commandTimeout)
    {
        options.UseSqlServer(
            connectionString,
            sql =>
            {
                sql.MigrationsHistoryTable(names.Table("__EFMigrationsHistory"), names.Schema);
                sql.MigrationsAssembly(typeof(SqlServerYafDbProvider).Assembly.GetName().Name);

                // transient errors are retried; a transaction of a store runs through the execution strategy
                sql.EnableRetryOnFailure();

                if (commandTimeout is > 0)
                {
                    sql.CommandTimeout(commandTimeout.Value);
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
                if (property.IsMaxTextColumn)
                {
                    property.SetColumnType("nvarchar(max)");
                }
                else if (property.IsDefaultLengthTextColumn)
                {
                    property.SetColumnType("nvarchar(4000)");
                }
                else if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                {
                    property.SetColumnType("datetime");
                    property.SetValueConverter(UtcDateTime);
                }
                else if ((Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType) is var type && (type == typeof(short) || type == typeof(byte)))
                {
                    // the SQL Server dialect of OrmLite creates the short and byte columns as int
                    property.SetProviderClrType(typeof(int));
                }

                // OrmLite writes a default as a plain value (DEFAULT (1)), EF as CONVERT([bit],(1))
                if (property.FindAnnotation(RelationalAnnotationNames.DefaultValue)?.Value is { } value and (bool or short or byte or int or long))
                {
                    property.SetDefaultValue(null);
                    property.SetDefaultValueSql(Convert.ToString(value is bool flag ? Convert.ToInt32(flag) : value, CultureInfo.InvariantCulture));
                }
            }

            // a unique index of OrmLite is a unique constraint: NULL is a value (EF filters out the NULLs of a
            // nullable column by default)
            foreach (var index in entityType.GetIndexes().Where(i => i.IsUnique))
            {
                index.SetFilter(null);
            }
        }
    }

    /// <inheritdoc />
    public IYafFullTextSearchSql FullTextSearch => null;

    /// <inheritdoc />
    public IYafMaintenanceSql Maintenance { get; } = new SqlServerMaintenanceSql();

    /// <inheritdoc />
    public FormattableString TableExistsQuery(string table, string schema)
    {
        if (schema == null)
        {
            return $"SELECT COUNT(*) AS [Value] FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = SCHEMA_NAME() AND TABLE_NAME = {table}";
        }

        return $"SELECT COUNT(*) AS [Value] FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = {schema} AND TABLE_NAME = {table}";
    }
}
