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
using System.Linq;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

/// <summary>
/// The EF Core context of the forum tables (50-02). The model depends on the object qualifier and the schema (runtime
/// configuration), so both are part of the model cache key. Configure it with
/// <see cref="YafDbContextOptionsExtensions.UseYaf"/>.
/// </summary>
public class YafDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="YafDbContext"/> class.
    /// </summary>
    /// <param name="options">The options (with the forum provider and names).</param>
    public YafDbContext(DbContextOptions<YafDbContext> options)
        : base(options)
    {
        var extension = options.FindExtension<YafDbContextOptionsExtension>() ??
                        throw new InvalidOperationException("The YafDbContext options have no UseYaf(...).");

        this.Names = extension.Names;
        this.Provider = extension.Provider;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="YafDbContext"/> class, for derived contexts with their own options
    /// type (the contexts of extensions, 50-15).
    /// </summary>
    /// <param name="options">The options (with the forum provider and names).</param>
    /// <param name="names">The names.</param>
    /// <param name="provider">The provider.</param>
    protected YafDbContext(DbContextOptions options, YafDbNames names, IYafDbProvider provider)
        : base(options)
    {
        this.Names = names;
        this.Provider = provider;
    }

    /// <summary>
    /// Gets the names of the database objects.
    /// </summary>
    public YafDbNames Names { get; }

    /// <summary>
    /// Gets the database provider.
    /// </summary>
    public IYafDbProvider Provider { get; }

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // OrmLite creates no index for a foreign key, only the indexes of the model (50-03)
        configurationBuilder.Conventions.Remove<Microsoft.EntityFrameworkCore.Metadata.Conventions.ForeignKeyIndexConvention>();
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        YafModel.Configure(modelBuilder, this.Names);

        ApplyForumConventions(modelBuilder);

        this.Provider.ConfigureModel(modelBuilder);
    }

    /// <summary>
    /// The conventions of the forum tables, also used by the extension contexts (50-15).
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    internal static void ApplyForumConventions(ModelBuilder modelBuilder)
    {
        // OrmLite leaves a column with a default value out of an insert only when the value is null, every other value
        // is written, also the default of the type (EF would leave a false to the database default, which can be
        // true): the properties of a value type are always written, the nullable ones are left out when null
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
        {
            if (!property.IsKey() && property.ValueGenerated == ValueGenerated.OnAdd && property.ClrType.IsValueType &&
                Nullable.GetUnderlyingType(property.ClrType) == null)
            {
                property.ValueGenerated = ValueGenerated.Never;
            }
        }

        // the columns of a table in the order of OrmLite, the order of the class properties (EF puts the key first):
        // the migrations create the tables of a new install as OrmLite did (50-04)
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var order = entityType.ClrType.GetProperties().Select(p => p.Name).ToList();

            foreach (var property in entityType.GetProperties().Where(p => p.PropertyInfo != null))
            {
                property.SetColumnOrder(order.IndexOf(property.PropertyInfo!.Name));
            }
        }
    }
}

/// <summary>
/// The options extension that carries the forum names and provider into the context and its model cache key.
/// </summary>
internal sealed class YafDbContextOptionsExtension : IDbContextOptionsExtension
{
    /// <summary>
    /// Initializes a new instance of the <see cref="YafDbContextOptionsExtension"/> class.
    /// </summary>
    /// <param name="names">The names.</param>
    /// <param name="provider">The provider.</param>
    public YafDbContextOptionsExtension(YafDbNames names, IYafDbProvider provider)
    {
        this.Names = names;
        this.Provider = provider;
        this.Info = new ExtensionInfo(this);
    }

    /// <summary>
    /// Gets the names.
    /// </summary>
    public YafDbNames Names { get; }

    /// <summary>
    /// Gets the provider.
    /// </summary>
    public IYafDbProvider Provider { get; }

    /// <inheritdoc />
    public DbContextOptionsExtensionInfo Info { get; }

    /// <inheritdoc />
    public void ApplyServices(Microsoft.Extensions.DependencyInjection.IServiceCollection services)
    {
        // no services
    }

    /// <inheritdoc />
    public void Validate(IDbContextOptions options)
    {
        // nothing to validate
    }

    /// <summary>
    /// The extension info: the names are part of the model cache key.
    /// </summary>
    private sealed class ExtensionInfo(YafDbContextOptionsExtension extension) : DbContextOptionsExtensionInfo(extension)
    {
        /// <inheritdoc />
        public override bool IsDatabaseProvider => false;

        /// <inheritdoc />
        public override string LogFragment => $"YafNames={extension.Names} ";

        /// <inheritdoc />
        public override int GetServiceProviderHashCode()
        {
            return 0;
        }

        /// <inheritdoc />
        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other)
        {
            return other is ExtensionInfo;
        }

        /// <inheritdoc />
        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo)
        {
            debugInfo["Yaf:Names"] = extension.Names.ToString();
        }
    }
}

/// <summary>
/// The model cache key factory: one model per context type, names (qualifier, schema) and provider.
/// </summary>
internal sealed class YafModelCacheKeyFactory : IModelCacheKeyFactory
{
    /// <inheritdoc />
    public object Create(DbContext context, bool designTime)
    {
        return context switch
        {
            YafDbContext yaf => (context.GetType(), yaf.Names.ModelKey(), yaf.Provider.ProviderName, designTime),
            YafExtensionDbContext extension => (context.GetType(), extension.Names.ModelKey(), extension.Provider.ProviderName,
                                                   extension.ExtensionName, designTime),
            _ => (context.GetType(), designTime)
        };
    }
}

/// <summary>
/// The <c>UseYaf</c> option.
/// </summary>
public static class YafDbContextOptionsExtensions
{
    /// <param name="options">The options builder.</param>
    extension(DbContextOptionsBuilder options)
    {
        /// <summary>
        /// Configures a forum context: the provider (<c>UseNpgsql</c>, ...), the names and the model cache key.
        /// </summary>
        /// <param name="provider">The provider.</param>
        /// <param name="connectionString">The connection string.</param>
        /// <param name="names">The names of the database objects.</param>
        /// <param name="commandTimeout">The command timeout in seconds, <see langword="null"/> for the default.</param>
        /// <returns>The options builder.</returns>
        public DbContextOptionsBuilder UseYaf(
            IYafDbProvider provider,
            string connectionString,
            YafDbNames names,
            int? commandTimeout = null)
        {
            provider.Configure(options, connectionString, names, commandTimeout);

            ((IDbContextOptionsBuilderInfrastructure)options).AddOrUpdateExtension(
                new YafDbContextOptionsExtension(names, provider));

            options.ReplaceService<IModelCacheKeyFactory, YafModelCacheKeyFactory>();

            // the SQL null semantics of OrmLite: column != value leaves out the nulls
            options.AddInterceptors(Infrastructure.OrmLiteNullSemanticsInterceptor.Instance);

            // a span for each command (the traces of the forum, OpenTelemetry)
            options.AddInterceptors(Infrastructure.DbCommandActivityInterceptor.Instance);

            // the model snapshot of the migrations has the placeholder qualifier (50-04), the model of a forum its own:
            // the names always differ. The tests check that the model has no change the migrations miss.
            options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));

            return options;
        }
    }

    /// <param name="options">The options builder.</param>
    /// <typeparam name="TContext">The context type.</typeparam>
    extension<TContext>(DbContextOptionsBuilder<TContext> options)
        where TContext : DbContext
    {
        /// <summary>
        /// Configures a forum context: the provider (<c>UseNpgsql</c>, ...), the names and the model cache key.
        /// </summary>
        /// <param name="provider">The provider.</param>
        /// <param name="connectionString">The connection string.</param>
        /// <param name="names">The names of the database objects.</param>
        /// <param name="commandTimeout">The command timeout in seconds, <see langword="null"/> for the default.</param>
        /// <returns>The options builder.</returns>
        public DbContextOptionsBuilder<TContext> UseYaf(
            IYafDbProvider provider,
            string connectionString,
            YafDbNames names,
            int? commandTimeout = null)
        {
            ((DbContextOptionsBuilder)options).UseYaf(provider, connectionString, names, commandTimeout);

            return options;
        }
    }
}
