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

namespace SpinYaff.Tests.TestInfrastructure;

using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

using SpinYaff.Data.EF;

/// <summary>
/// The commands the forum sends to the test database: a test can run code right before a command, e.g. the insert of
/// a parallel request (<see cref="TestDatabase.Commands"/>).
/// </summary>
public sealed class TestCommands : DbCommandInterceptor
{
    /// <summary>
    /// Gets or sets the code that runs before each command of the forum, on its connection.
    /// </summary>
    public Action<DbCommand> BeforeExecute { get; set; }

    /// <inheritdoc />
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        this.BeforeExecute?.Invoke(command);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        this.BeforeExecute?.Invoke(command);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        this.BeforeExecute?.Invoke(command);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        this.BeforeExecute?.Invoke(command);
        return ValueTask.FromResult(result);
    }

    /// <summary>
    /// The EF provider of the tests: the SQLite provider with the interceptor.
    /// </summary>
    /// <param name="inner">The SQLite provider.</param>
    /// <param name="commands">The interceptor.</param>
    internal sealed class Provider(IYafDbProvider inner, TestCommands commands) : IYafDbProvider
    {
        /// <inheritdoc />
        public string ProviderName => inner.ProviderName;

        /// <inheritdoc />
        public IYafFullTextSearchSql FullTextSearch => inner.FullTextSearch;

        /// <inheritdoc />
        public IYafMaintenanceSql Maintenance => inner.Maintenance;

        /// <inheritdoc />
        public YafDbNames CreateNames(string qualifier, string schema) => inner.CreateNames(qualifier, schema);

        /// <inheritdoc />
        public void Configure(DbContextOptionsBuilder options, string connectionString, YafDbNames names, int? commandTimeout)
        {
            inner.Configure(options, connectionString, names, commandTimeout);
            options.AddInterceptors(commands);
        }

        /// <inheritdoc />
        public void ConfigureModel(ModelBuilder modelBuilder) => inner.ConfigureModel(modelBuilder);

        /// <inheritdoc />
        public FormattableString TableExistsQuery(string table, string schema) => inner.TableExistsQuery(table, schema);

        /// <inheritdoc />
        public void Initialize(string connectionString) => inner.Initialize(connectionString);
    }
}
