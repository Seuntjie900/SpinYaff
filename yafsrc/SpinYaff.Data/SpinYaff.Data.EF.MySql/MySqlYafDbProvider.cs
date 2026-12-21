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

namespace SpinYaff.Data.EF.MySql;

using System;
using System.Globalization;
using System.Linq;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using SpinYaff.Types.Models;

/// <summary>
/// The MySQL provider of the EF data layer (50-13), on Oracle's MySql.EntityFrameworkCore (Pomelo has no version for
/// EF Core 10).
/// </summary>
internal class MySqlYafDbProvider : IYafDbProvider
{
    /// <summary>
    /// The provider name (<c>BoardConfiguration.ConnectionProviderName</c>), the same as the OrmLite provider's.
    /// </summary>
    public const string Name = "MySql.Data.MySqlClient";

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
        // a MySQL schema is the database
        return new YafDbNames(qualifier, null);
    }

    /// <inheritdoc />
    public void Configure(DbContextOptionsBuilder options, string connectionString, YafDbNames names, int? commandTimeout)
    {
        options.UseMySQL(
            connectionString,
            mySql =>
            {
                mySql.MigrationsHistoryTable(names.Table("__EFMigrationsHistory"));
                mySql.MigrationsAssembly(typeof(MySqlYafDbProvider).Assembly.GetName().Name);

                // transient errors are retried; a transaction of a store runs through the execution strategy
                mySql.EnableRetryOnFailure();

                if (commandTimeout is > 0)
                {
                    mySql.CommandTimeout(commandTimeout.Value);
                }
            });

        options.AddInterceptors(MySqlMigrationLockInterceptor.Instance);
    }

    /// <inheritdoc />
    public void ConfigureModel(ModelBuilder modelBuilder)
    {
        // the types of the MySQL dialect of OrmLite (MySqlDialectProvider): the text of the default length has 255
        // characters, the max text is longtext, bool is tinyint(1), short and byte are int, byte[] is blob
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;

                if (property.IsMaxTextColumn)
                {
                    property.SetColumnType("longtext");
                }
                else if (type == typeof(DateTime))
                {
                    property.SetColumnType("datetime");
                    property.SetValueConverter(UtcDateTime);
                }
                else if (type == typeof(bool))
                {
                    property.SetColumnType("tinyint(1)");
                }
                else if (type == typeof(short) || type == typeof(byte))
                {
                    property.SetColumnType("int");
                    property.SetProviderClrType(typeof(int));
                }
                else if (type == typeof(byte[]))
                {
                    property.SetColumnType("blob");
                }
                else if (type == typeof(Guid))
                {
                    property.SetColumnType("char(36)");
                }

                // OrmLite creates the varchar columns as NVARCHAR: utf8mb3, the national character set of MySQL and
                // MariaDB (the tables and the text columns have utf8mb4; Migration01 converts the topics to utf8mb4)
                if (type == typeof(string) && !property.IsMaxTextColumn && (property.IsDefaultLengthTextColumn ? 255 : property.GetMaxLength()) is { } length)
                {
                    property.SetColumnType(entityType.ClrType == typeof(Topic) ? $"varchar({length})" : $"nvarchar({length})");
                }

                // OrmLite writes a default as a plain value (DEFAULT 1), the EF provider a bool as TRUE/FALSE
                if (property.FindAnnotation(RelationalAnnotationNames.DefaultValue)?.Value is { } value and (bool or short or byte or int or long))
                {
                    property.SetDefaultValue(null);
                    property.SetDefaultValueSql(Convert.ToString(value is bool flag ? Convert.ToInt32(flag) : value, CultureInfo.InvariantCulture));
                }
            }
        }

        // Migration01 makes the subject of a topic TEXT (and the topics utf8mb4_unicode_ci, Baseline.Views.sql)
        modelBuilder.Entity<Topic>().Property(t => t.TopicName).HasColumnType("text");

        // the indexes of migration LookupIndexes on a foreign key column: InnoDB already keeps an index for each
        // foreign key (named like the key, the databases of OrmLite have it too), the column would be indexed twice
        // and the index could not be dropped again (the key needs an index)
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var covered = entityType.GetIndexes()
                .Where(
                    index => ForeignKeyLookupIndexes.Contains(index.GetDatabaseName())
                             && entityType.GetForeignKeys().Any(key => key.Properties.SequenceEqual(index.Properties)))
                .ToList();

            covered.ForEach(index => entityType.RemoveIndex(index));
        }
    }

    /// <summary>
    /// The indexes of migration LookupIndexes (version 1026) that MySQL has as the index of a foreign key.
    /// </summary>
    private readonly static string[] ForeignKeyLookupIndexes =
        ["idx_privatemessage_fromuserid", "idx_privatemessage_touserid", "idx_attachment_userid", "idx_attachment_messageid", "idx_activity_topicid", "idx_activity_messageid"];

    /// <inheritdoc />
    public IYafFullTextSearchSql FullTextSearch => null;

    /// <inheritdoc />
    public IYafMaintenanceSql Maintenance { get; } = new MySqlMaintenanceSql();

    /// <inheritdoc />
    public FormattableString TableExistsQuery(string table, string schema)
    {
        return $"SELECT COUNT(*) AS `Value` FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = {table}";
    }
}
