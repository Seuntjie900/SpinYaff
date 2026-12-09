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

namespace SpinYaff.Data.EF.PostgreSQL;

using System;
using System.Linq;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

/// <summary>
/// The PostgreSQL provider of the EF data layer (50-02).
/// </summary>
internal class PostgreSqlYafDbProvider : IYafDbProvider
{
    /// <summary>
    /// The provider name (<c>BoardConfiguration.ConnectionProviderName</c>), the same as the OrmLite provider's.
    /// </summary>
    public const string Name = "Npgsql Data Provider";

    /// <summary>
    /// Initializes static members of the <see cref="PostgreSqlYafDbProvider"/> class.
    /// </summary>
    static PostgreSqlYafDbProvider()
    {
        UseNpgsqlSwitches();
    }

    /// <summary>
    /// Sets the Npgsql switches the forum's database was made with, for the whole process: the legacy timestamp
    /// behaviour (<c>timestamp without time zone</c> columns hold UTC dates without a kind) and the parameter names
    /// that ignore case. Before 50-14 the OrmLite PostgreSQL dialect set them at startup, and the EF engine ran with
    /// them. Npgsql reads them at its first use, so they are set when the module is loaded.
    /// </summary>
    internal static void UseNpgsqlSwitches()
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        AppContext.SetSwitch("Npgsql.EnableLegacyCaseInsensitiveDbParameters", true);
    }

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

                // transient errors are retried; a transaction of a store runs through the execution strategy
                // (IYafDbContextFactory.ExecuteInTransactionAsync)
                npgsql.EnableRetryOnFailure();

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
                else if ((Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType) is var type && (type == typeof(short) || type == typeof(byte)))
                {
                    // the PostgreSQL dialect of OrmLite creates the short and byte columns as integer
                    property.SetProviderClrType(typeof(int));
                }
            }

            MergeUniqueIndexIntoPrimaryKey(entityType);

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

    /// <inheritdoc />
    public IYafFullTextSearchSql FullTextSearch { get; } = new PostgreSqlFullTextSearchSql();

    /// <inheritdoc />
    public IYafMaintenanceSql Maintenance { get; } = new PostgreSqlMaintenanceSql();

    /// <inheritdoc />
    public FormattableString TableExistsQuery(string table, string schema)
    {
        if (schema == null)
        {
            return $"""SELECT COUNT(*)::int AS "Value" FROM information_schema.tables WHERE table_schema = current_schema() AND table_name = {table}""";
        }

        return $"""SELECT COUNT(*)::int AS "Value" FROM information_schema.tables WHERE table_schema = {schema} AND table_name = {table}""";
    }

    /// <summary>
    /// A unique constraint on the primary key columns (<c>[UniqueConstraint(nameof(ID))]</c>): PostgreSQL creates
    /// one constraint, the primary key, with the name of the unique constraint.
    /// </summary>
    private static void MergeUniqueIndexIntoPrimaryKey(IMutableEntityType entityType)
    {
        var primaryKey = entityType.FindPrimaryKey();

        if (primaryKey == null)
        {
            return;
        }

        foreach (var index in entityType.GetIndexes().Where(i => i.IsUnique && i.Properties.SequenceEqual(primaryKey.Properties)).ToList())
        {
            primaryKey.SetName(index.GetDatabaseName());
            entityType.RemoveIndex(index);
        }
    }
}

/// <summary>
/// The PostgreSQL names: the primary keys are named <c>{table}_pkey</c> (the PostgreSQL default, which the OrmLite
/// dialect uses too).
/// </summary>
/// <param name="qualifier">The object qualifier.</param>
/// <param name="schema">The schema.</param>
internal class PostgreSqlYafDbNames(string qualifier, string schema) : YafDbNames(qualifier, schema)
{
    /// <inheritdoc />
    public override string PrimaryKey(string modelName)
    {
        return $"{this.Table(modelName)}_pkey";
    }

    /// <summary>
    /// The composite primary keys: the dialect writes the name without quotes, PostgreSQL folds it to lower case.
    /// </summary>
    /// <param name="modelName">The model name.</param>
    /// <returns>The constraint name.</returns>
    public override string CompositePrimaryKey(string modelName)
    {
        return this.PrimaryKey(modelName).ToLowerInvariant();
    }

    /// <summary>
    /// The unique constraints: the dialect writes the name without quotes, PostgreSQL folds it to lower case.
    /// </summary>
    /// <param name="modelName">The model name.</param>
    /// <param name="columnNames">The column names.</param>
    /// <returns>The constraint name.</returns>
    public override string UniqueConstraint(string modelName, params string[] columnNames)
    {
        return base.UniqueConstraint(modelName, columnNames).ToLowerInvariant();
    }

    /// <summary>
    /// The named constraints: the dialect writes the name without quotes, PostgreSQL folds it to lower case.
    /// </summary>
    /// <param name="name">The name in the model.</param>
    /// <returns>The constraint name.</returns>
    public override string NamedConstraint(string name)
    {
        return name.ToLowerInvariant();
    }
}
