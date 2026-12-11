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
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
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
    /// connection of an OrmLite call. Inside <see cref="IYafUnitOfWork.ExecuteAsync{TResult}"/> the context uses the
    /// connection and the transaction of the unit of work.
    /// </summary>
    /// <returns>The context.</returns>
    YafDbContext CreateDbContext();

    /// <summary>
    /// Runs an action in a transaction of a new context, through the execution strategy of the provider
    /// (a retrying strategy does not allow transactions outside of it): the whole action is repeated on a transient
    /// error. Inside a unit of work, the action is part of its transaction.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="action">The action.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The result of the action.</returns>
    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<YafDbContext, Task<TResult>> action, CancellationToken token = default);

    /// <summary>
    /// Configures the options of another context type on the database of the forum (the extension contexts, 50-15):
    /// the provider, connection string, names, command timeout, logging and tracking of the forum's contexts.
    /// </summary>
    /// <param name="options">The options builder.</param>
    void ConfigureOptions(DbContextOptionsBuilder options);

    /// <summary>
    /// Lets a new context of another type join the unit of work that is running, if there is one: its connection and
    /// its transaction.
    /// </summary>
    /// <param name="context">The context.</param>
    void Enlist(DbContext context);
}

/// <summary>
/// The context factory: a pooled factory of the provider of the forum's database, with the qualifier and the command
/// timeout of the board configuration and the connection string <c>DefaultConnection</c>. The contexts do not track
/// the entities they read (OrmLite is stateless as well): the writes attach, update or use <c>ExecuteUpdate</c>.
/// It is also the unit of work (<see cref="IYafUnitOfWork"/>, 50-15).
/// </summary>
internal class YafDbContextFactory : IYafDbContextFactory, IYafUnitOfWork
{
    /// <summary>
    /// The size of the context pool.
    /// </summary>
    private const int PoolSize = 256;

    /// <summary>
    /// The connection and transaction of the unit of work that runs in the current async flow.
    /// </summary>
    private readonly static AsyncLocal<AmbientTransaction> Ambient = new();

    private readonly Lazy<Settings> settings;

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

        this.settings = new Lazy<Settings>(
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

                var result = new Settings(
                    this.provider,
                    connectionString,
                    names,
                    boardConfiguration.SqlCommandTimeout,
                    loggerFactory,
                    environment.IsDevelopment());

                var options = new DbContextOptionsBuilder<YafDbContext>();

                result.Configure(options);

                result.Options = options.Options;
                result.Pool = new PooledDbContextFactory<YafDbContext>(options.Options, PoolSize);

                return result;
            },
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <inheritdoc />
    public bool IsAvailable => this.provider != null;

    /// <inheritdoc />
    public YafDbNames Names => this.settings.Value.Names;

    /// <inheritdoc />
    public YafDbContext CreateDbContext()
    {
        if (Ambient.Value == null)
        {
            return this.settings.Value.Pool.CreateDbContext();
        }

        // not from the pool: the context of the pool keeps its own connection
        var context = new YafDbContext(this.settings.Value.Options);

        this.Enlist(context);

        return context;
    }

    /// <inheritdoc />
    public void ConfigureOptions(DbContextOptionsBuilder options)
    {
        this.settings.Value.Configure(options);
    }

    /// <inheritdoc />
    public void Enlist(DbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (Ambient.Value is not { } ambient)
        {
            return;
        }

        context.Database.SetDbConnection(ambient.Connection, false);
        context.Database.UseTransaction(ambient.Transaction);
    }

    /// <inheritdoc />
    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<YafDbContext, Task<TResult>> action,
        CancellationToken token = default)
    {
        await using var context = this.CreateDbContext();

        // part of the unit of work: its transaction, its retries
        if (Ambient.Value != null)
        {
            return await action(context);
        }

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

    /// <inheritdoc />
    public async Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        await this.ExecuteAsync(
            async ct =>
            {
                await action(ct);

                return true;
            },
            token);
    }

    /// <inheritdoc />
    public async Task<TResult> ExecuteAsync<TResult>(Func<CancellationToken, Task<TResult>> action, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        // a unit of work in a unit of work is part of it
        if (Ambient.Value != null)
        {
            return await action(token);
        }

        await using var context = this.settings.Value.Pool.CreateDbContext();

        // through the execution strategy: a retrying strategy repeats the whole unit of work on a transient error, and
        // the contexts of the action run their commands inside it (a retrying strategy refuses a transaction it did
        // not start itself)
        return await context.Database.CreateExecutionStrategy().ExecuteAsync(
            async ct =>
            {
                await context.Database.OpenConnectionAsync(ct);

                try
                {
                    await using var transaction = await context.Database.BeginTransactionAsync(ct);

                    Ambient.Value = new AmbientTransaction(context.Database.GetDbConnection(), transaction.GetDbTransaction());

                    try
                    {
                        var result = await action(ct);

                        await transaction.CommitAsync(ct);

                        return result;
                    }
                    finally
                    {
                        Ambient.Value = null;
                    }
                }
                finally
                {
                    await context.Database.CloseConnectionAsync();
                }
            },
            token);
    }

    /// <summary>
    /// The connection and the transaction of a unit of work.
    /// </summary>
    /// <param name="Connection">The connection.</param>
    /// <param name="Transaction">The transaction.</param>
    private sealed record AmbientTransaction(DbConnection Connection, DbTransaction Transaction);

    /// <summary>
    /// The settings of the contexts of the forum's database.
    /// </summary>
    private sealed class Settings(
        IYafDbProvider provider,
        string connectionString,
        YafDbNames names,
        int? commandTimeout,
        ILoggerFactory loggerFactory,
        bool sensitiveDataLogging)
    {
        public YafDbNames Names { get; } = names;

        public DbContextOptions<YafDbContext> Options { get; set; }

        public IDbContextFactory<YafDbContext> Pool { get; set; }

        public void Configure(DbContextOptionsBuilder options)
        {
            options.UseYaf(provider, connectionString, this.Names, commandTimeout)
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .UseLoggerFactory(loggerFactory);

            if (sensitiveDataLogging)
            {
                options.EnableSensitiveDataLogging();
            }
        }
    }
}
