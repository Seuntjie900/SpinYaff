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

namespace SpinYaff.Data.EF.Infrastructure;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using ForumConfiguration = SpinYaff.Types.Objects.BoardConfiguration;

/// <summary>
/// Creates the contexts of the EF stores (50-05).
/// </summary>
internal interface IYafDbContextFactory
{
    /// <summary>
    /// Gets whether an EF provider is installed for the database of the forum
    /// (<c>BoardConfiguration.ConnectionProviderName</c>).
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Gets the names of the tables and constraints.
    /// </summary>
    YafDbNames Names { get; }

    /// <summary>
    /// Creates a short-lived context (from the pool): one per store operation, disposed at its end, like the
    /// connection of an OrmLite call.
    /// </summary>
    /// <returns>The context.</returns>
    YafDbContext CreateDbContext();

    /// <summary>
    /// Runs an action in a transaction of a new context, through the execution strategy of the provider
    /// (a retrying strategy does not allow transactions outside of it): the whole action is repeated on a transient
    /// error.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="action">The action.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The result of the action.</returns>
    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<YafDbContext, Task<TResult>> action, CancellationToken token = default);
}

/// <summary>
/// The context factory: a pooled factory of the provider of the forum's database, with the qualifier and the command
/// timeout of the board configuration and the connection string <c>DefaultConnection</c>. The contexts do not track
/// the entities they read (OrmLite is stateless as well): the writes attach, update or use <c>ExecuteUpdate</c>.
/// </summary>
internal class YafDbContextFactory : IYafDbContextFactory
{
    /// <summary>
    /// The size of the context pool.
    /// </summary>
    private const int PoolSize = 256;

    private readonly Lazy<(IDbContextFactory<YafDbContext> Factory, YafDbNames Names)> pool;

    private readonly IYafDbProvider provider;

    /// <summary>
    /// Initializes a new instance of the <see cref="YafDbContextFactory"/> class.
    /// </summary>
    /// <param name="boardConfiguration">The board configuration.</param>
    /// <param name="configuration">The configuration (connection string).</param>
    /// <param name="providers">The EF providers that are installed.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="environment">The host environment.</param>
    public YafDbContextFactory(
        ForumConfiguration boardConfiguration,
        IConfiguration configuration,
        IEnumerable<IYafDbProvider> providers,
        ILoggerFactory loggerFactory,
        IHostEnvironment environment)
    {
        this.provider = providers.FirstOrDefault(
            p => string.Equals(p.ProviderName, boardConfiguration.ConnectionProviderName, StringComparison.OrdinalIgnoreCase));

        this.pool = new Lazy<(IDbContextFactory<YafDbContext>, YafDbNames)>(
            () =>
            {
                if (this.provider == null)
                {
                    throw new InvalidOperationException(
                        $"There is no EF provider for the database provider '{boardConfiguration.ConnectionProviderName}'.");
                }

                var connectionString = configuration.GetConnectionString("DefaultConnection");

                // once per start, before the first context opens a connection
                this.provider.Initialize(connectionString);

                var names = this.provider.CreateNames(boardConfiguration.DatabaseObjectQualifier, null);

                var options = new DbContextOptionsBuilder<YafDbContext>()
                    .UseYaf(
                        this.provider,
                        connectionString,
                        names,
                        boardConfiguration.SqlCommandTimeout)
                    .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                    .UseLoggerFactory(loggerFactory);

                if (environment.IsDevelopment())
                {
                    options.EnableSensitiveDataLogging();
                }

                return (new PooledDbContextFactory<YafDbContext>(options.Options, PoolSize), names);
            },
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <inheritdoc />
    public bool IsAvailable => this.provider != null;

    /// <inheritdoc />
    public YafDbNames Names => this.pool.Value.Names;

    /// <inheritdoc />
    public YafDbContext CreateDbContext()
    {
        return this.pool.Value.Factory.CreateDbContext();
    }

    /// <inheritdoc />
    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<YafDbContext, Task<TResult>> action,
        CancellationToken token = default)
    {
        await using var context = this.CreateDbContext();

        return await context.Database.CreateExecutionStrategy().ExecuteAsync(
            async ct =>
            {
                context.ChangeTracker.Clear();

                await using var transaction = await context.Database.BeginTransactionAsync(ct);

                var result = await action(context);

                await transaction.CommitAsync(ct);

                return result;
            },
            token);
    }
}
