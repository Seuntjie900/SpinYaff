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

namespace SpinYaff.Data.EF;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

using SpinYaff.Core.Extensibility;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Data.EF.Migrations;

/// <summary>
/// Creates the contexts of an extension (50-15): short-lived, one per operation, disposed at its end (like the
/// contexts of the forum stores). Inside <see cref="IYafUnitOfWork.ExecuteAsync{TResult}"/> a new context joins the
/// connection and transaction of the unit of work.
/// </summary>
/// <typeparam name="TContext">The context.</typeparam>
public interface IYafExtensionDbContextFactory<out TContext>
    where TContext : YafExtensionDbContext
{
    /// <summary>
    /// Creates a context.
    /// </summary>
    /// <returns>The context.</returns>
    TContext CreateDbContext();
}

/// <summary>
/// The registration of an extension context with the forum.
/// </summary>
public static class ForumExtensionBuilderDataExtensions
{
    /// <summary>
    /// Adds the context of an extension with its own tables (50-15): <see cref="IYafExtensionDbContextFactory{TContext}"/>
    /// creates it, and the migrations of the context (in its assembly) run on every start, before the extension is
    /// installed or upgraded for the boards.
    /// </summary>
    /// <typeparam name="TContext">The context.</typeparam>
    /// <param name="forum">The builder.</param>
    /// <returns>The builder.</returns>
    public static IForumExtensionBuilder AddDbContext<TContext>(this IForumExtensionBuilder forum)
        where TContext : YafExtensionDbContext
    {
        ArgumentNullException.ThrowIfNull(forum);

        var extensionName = forum.Extension.Name;

        forum.Services.AddSingleton<IYafExtensionDbContextFactory<TContext>>(
            services => new YafExtensionDbContextFactory<TContext>(
                services.GetRequiredService<IYafDbContextFactory>(),
                extensionName));

        forum.Services.AddSingleton<IForumExtensionDataMigration>(
            services => new YafExtensionDataMigration<TContext>(
                extensionName,
                services.GetRequiredService<IYafExtensionDbContextFactory<TContext>>()));

        return forum;
    }
}

/// <summary>
/// The options of the contexts of <c>dotnet ef migrations add</c> for an extension context (50-15): the model with the
/// placeholder qualifier (see <see cref="YafMigrationNames"/>), so the generated migrations hold no literal qualifier.
/// The extension has a design-time factory, e.g. with the SQLite provider (any provider works, the migrations are
/// adapted to the provider of the forum when they run, see <see cref="YafExtensionMigration"/>):
/// <code>
/// internal class ChatDesignTimeFactory : IDesignTimeDbContextFactory&lt;ChatDbContext&gt;
/// {
///     public ChatDbContext CreateDbContext(string[] args) =&gt;
///         new(SqliteYafDesignTime.CreateOptions&lt;ChatDbContext&gt;("Chat"));
/// }
/// </code>
/// Then change the base class of the new migration to <see cref="YafExtensionMigration"/>.
/// </summary>
internal static class YafExtensionDesignTime
{
    /// <summary>
    /// Creates the design-time options of an extension context.
    /// </summary>
    /// <typeparam name="TContext">The context.</typeparam>
    /// <param name="provider">The provider.</param>
    /// <param name="extensionName">The name of the extension.</param>
    /// <param name="connectionString">A connection string of the provider (no connection is opened).</param>
    /// <returns>The options.</returns>
    public static DbContextOptions<TContext> CreateOptions<TContext>(
        IYafDbProvider provider,
        string extensionName,
        string connectionString)
        where TContext : YafExtensionDbContext
    {
        ArgumentNullException.ThrowIfNull(provider);

        var names = provider.CreateNames(YafMigrationNames.Placeholder, null);
        var options = new DbContextOptionsBuilder<TContext>().UseYaf(provider, connectionString, names);

        YafExtensionOptionsExtension.Apply(options, names, extensionName, typeof(TContext));

        return options.Options;
    }
}

/// <summary>
/// The factory of the contexts of an extension.
/// </summary>
/// <typeparam name="TContext">The context.</typeparam>
internal sealed class YafExtensionDbContextFactory<TContext> : IYafExtensionDbContextFactory<TContext>
    where TContext : YafExtensionDbContext
{
    private readonly IYafDbContextFactory forum;

    private readonly Lazy<DbContextOptions<TContext>> options;

    /// <summary>
    /// Initializes a new instance of the <see cref="YafExtensionDbContextFactory{TContext}"/> class.
    /// </summary>
    /// <param name="forum">The factory of the forum's contexts.</param>
    /// <param name="extensionName">The name of the extension.</param>
    public YafExtensionDbContextFactory(IYafDbContextFactory forum, string extensionName)
    {
        this.forum = forum;

        this.options = new Lazy<DbContextOptions<TContext>>(
            () =>
            {
                var builder = new DbContextOptionsBuilder<TContext>();

                forum.ConfigureOptions(builder);

                YafExtensionOptionsExtension.Apply(builder, forum.Names, extensionName, typeof(TContext));

                return builder.Options;
            },
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <inheritdoc />
    public TContext CreateDbContext()
    {
        var context = (TContext)Activator.CreateInstance(typeof(TContext), this.options.Value)!;

        this.forum.Enlist(context);

        return context;
    }
}

/// <summary>
/// Runs the migrations of an extension context.
/// </summary>
/// <typeparam name="TContext">The context.</typeparam>
/// <param name="extensionName">The name of the extension.</param>
/// <param name="factory">The context factory.</param>
internal sealed class YafExtensionDataMigration<TContext>(string extensionName, IYafExtensionDbContextFactory<TContext> factory)
    : IForumExtensionDataMigration
    where TContext : YafExtensionDbContext
{
    /// <inheritdoc />
    public string ExtensionName { get; } = extensionName;

    /// <inheritdoc />
    public async Task MigrateAsync(CancellationToken token = default)
    {
        await using var context = factory.CreateDbContext();

        await YafExtensionMigration.MigrateAsync(context, token);
    }
}

/// <summary>
/// The options extension of an extension context: its name, and on the relational options of the provider the
/// migrations assembly and history table of the extension.
/// </summary>
internal sealed class YafExtensionOptionsExtension : IDbContextOptionsExtension
{
    /// <summary>
    /// Initializes a new instance of the <see cref="YafExtensionOptionsExtension"/> class.
    /// </summary>
    /// <param name="extensionName">The name of the extension.</param>
    public YafExtensionOptionsExtension(string extensionName)
    {
        this.ExtensionName = extensionName;
        this.Info = new ExtensionInfo(this);
    }

    /// <summary>
    /// Gets the name of the extension.
    /// </summary>
    public string ExtensionName { get; }

    /// <inheritdoc />
    public DbContextOptionsExtensionInfo Info { get; }

    /// <summary>
    /// The name of the migrations history table of an extension, without qualifier.
    /// </summary>
    /// <param name="extensionName">The name of the extension.</param>
    /// <returns>The model name of the table.</returns>
    public static string HistoryTable(string extensionName) => $"__EFMigrationsHistory_{extensionName}";

    /// <summary>
    /// Adds the extension options to the options of a context: the name, the migrations assembly (the one of the
    /// context) and the history table.
    /// </summary>
    /// <param name="options">The options, configured with <c>UseYaf</c>.</param>
    /// <param name="names">The names of the forum.</param>
    /// <param name="extensionName">The name of the extension.</param>
    /// <param name="contextType">The context type.</param>
    public static void Apply(DbContextOptionsBuilder options, YafDbNames names, string extensionName, Type contextType)
    {
        if (string.IsNullOrWhiteSpace(extensionName))
        {
            throw new ArgumentException("An extension context needs the name of its extension.", nameof(extensionName));
        }

        var infrastructure = (IDbContextOptionsBuilderInfrastructure)options;

        infrastructure.AddOrUpdateExtension(new YafExtensionOptionsExtension(extensionName));

        // the relational options of the provider (SqliteOptionsExtension, ...): stored by their own type
        var relational = Microsoft.EntityFrameworkCore.Infrastructure.RelationalOptionsExtension.Extract(options.Options)
            .WithMigrationsAssembly(contextType.Assembly.GetName().Name)
            .WithMigrationsHistoryTableName(names.Table(HistoryTable(extensionName)))
            .WithMigrationsHistoryTableSchema(names.Schema);

        typeof(IDbContextOptionsBuilderInfrastructure)
            .GetMethod(nameof(IDbContextOptionsBuilderInfrastructure.AddOrUpdateExtension))!
            .MakeGenericMethod(relational.GetType())
            .Invoke(infrastructure, [relational]);
    }

    /// <inheritdoc />
    public void ApplyServices(IServiceCollection services)
    {
        // no services
    }

    /// <inheritdoc />
    public void Validate(IDbContextOptions options)
    {
        // nothing to validate
    }

    /// <summary>
    /// The info of the extension.
    /// </summary>
    private sealed class ExtensionInfo(YafExtensionOptionsExtension extension) : DbContextOptionsExtensionInfo(extension)
    {
        /// <inheritdoc />
        public override bool IsDatabaseProvider => false;

        /// <inheritdoc />
        public override string LogFragment => $"YafExtension={extension.ExtensionName} ";

        /// <inheritdoc />
        public override int GetServiceProviderHashCode() => 0;

        /// <inheritdoc />
        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other) => other is ExtensionInfo;

        /// <inheritdoc />
        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo)
        {
            debugInfo["Yaf:Extension"] = extension.ExtensionName;
        }
    }
}
