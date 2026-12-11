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
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

/// <summary>
/// The base of the context of an extension with its own tables (50-15), on the database of the forum:
/// <list type="bullet">
///   <item>the provider, connection string and qualifier of the forum (<see cref="IYafDbProvider"/>);</item>
///   <item>the tables of the extension are named <c>&lt;qualifier&gt;&lt;extension&gt;_&lt;table&gt;</c>
///     (<c>yaf_Chat_Message</c>), the table being the one EF chooses (the name of the <c>DbSet</c> property) or the
///     one of <c>ToTable</c>;</item>
///   <item>the entities of the forum (<c>User</c>, <c>Topic</c>, ...) the context uses, as a <c>DbSet</c> property or as
///     the target of a navigation or foreign key, are mapped to the forum's tables, read-only for the migrations
///     (<c>ExcludeFromMigrations</c>): the extension can join them but does not own them;</item>
///   <item>its own migrations (<see cref="YafExtensionMigration"/>) in its own assembly, with the history table
///     <c>&lt;qualifier&gt;__EFMigrationsHistory_&lt;extension&gt;</c>.</item>
/// </list>
/// Register it with <c>forum.AddDbContext&lt;TContext&gt;()</c> in <c>IForumExtension.ConfigureForum</c> and create it
/// with <see cref="IYafExtensionDbContextFactory{TContext}"/>. The constructor of the context takes the options:
/// <c>public ChatDbContext(DbContextOptions&lt;ChatDbContext&gt; options) : base(options)</c>.
/// </summary>
public abstract class YafExtensionDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="YafExtensionDbContext"/> class.
    /// </summary>
    /// <param name="options">The options of <see cref="IYafExtensionDbContextFactory{TContext}"/> or of
    /// <c>SqliteYafDesignTime.CreateOptions</c>.</param>
    protected YafExtensionDbContext(DbContextOptions options)
        : base(options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var forum = options.FindExtension<YafDbContextOptionsExtension>() ??
                    throw new InvalidOperationException(
                        "The options of an extension context have no UseYaf(...): create the context with IYafExtensionDbContextFactory<TContext>.");

        var extension = options.FindExtension<YafExtensionOptionsExtension>() ??
                        throw new InvalidOperationException(
                            "The options of an extension context have no extension name: create the context with IYafExtensionDbContextFactory<TContext>.");

        this.Names = forum.Names;
        this.Provider = forum.Provider;
        this.ExtensionName = extension.ExtensionName;
    }

    /// <summary>
    /// Gets the name of the extension (the prefix of its tables).
    /// </summary>
    public string ExtensionName { get; }

    /// <summary>
    /// Gets the names of the forum's database objects (qualifier, schema).
    /// </summary>
    internal YafDbNames Names { get; }

    /// <summary>
    /// Gets the provider of the forum's database.
    /// </summary>
    internal IYafDbProvider Provider { get; }

    /// <summary>
    /// Gets the name of the database provider of the forum (the <c>ConnectionProviderName</c> of the board configuration:
    /// <c>Microsoft.Data.SqlClient</c>, <c>Npgsql Data Provider</c>, ...), for SQL that differs between them.
    /// </summary>
    public string ProviderName => this.Provider.ProviderName;

    /// <summary>
    /// Gets the name of a table of the forum's database with the qualifier and the schema, delimited for raw SQL
    /// (<c>ForumTable("ChatMessage")</c> is <c>[yaf_ChatMessage]</c> on SQL Server, <c>"yaf_ChatMessage"</c> on
    /// PostgreSQL).
    /// </summary>
    /// <param name="name">The name without qualifier.</param>
    /// <returns>The delimited name.</returns>
    public string ForumTable(string name)
    {
        return this.GetService<ISqlGenerationHelper>().DelimitIdentifier(this.Names.Table(name), this.Names.Schema);
    }

    /// <summary>
    /// Gets whether a table exists in the forum's database (e.g. a table of an older version of the extension).
    /// </summary>
    /// <param name="name">The name without qualifier.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>Returns if the table exists.</returns>
    public async Task<bool> ForumTableExistsAsync(string name, CancellationToken token = default)
    {
        var count = await this.Database.SqlQuery<int>(this.Provider.TableExistsQuery(this.Names.Table(name), this.Names.Schema))
                        .ToListAsync(token);

        return count.Single() > 0;
    }

    /// <summary>
    /// Gets whether a type is an entity of the forum (the models of <c>SpinYaff.Types</c>).
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>Returns if the type belongs to the forum.</returns>
    public static bool IsForumEntity(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type.Assembly == typeof(SpinYaff.Types.Models.Registry).Assembly;
    }

    /// <inheritdoc />
    protected sealed override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // the tables of the forum, as the forum maps them
        YafModel.Configure(modelBuilder, this.Names);

        this.OnExtensionModelCreating(modelBuilder);

        var own = modelBuilder.Model.GetEntityTypes().Where(e => !IsForumEntity(e.ClrType)).ToList();

        // only the entities of the forum the extension uses
        var used = this.UsedForumEntities(own);

        foreach (var type in modelBuilder.Model.GetEntityTypes().Select(e => e.ClrType)
                     .Where(t => IsForumEntity(t) && !used.Contains(t)).ToList())
        {
            modelBuilder.Ignore(type);
        }

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (IsForumEntity(entityType.ClrType))
            {
                // the forum owns them: no migration of an extension creates or changes them
                if (entityType.GetTableName() != null)
                {
                    entityType.SetIsTableExcludedFromMigrations(true);
                }

                continue;
            }

            if (entityType.IsOwned() || entityType.GetTableName() is not { } table)
            {
                continue;
            }

            entityType.SetTableName(this.Names.Table($"{this.ExtensionName}_{table}"));

            if (this.Names.Schema != null && entityType.GetSchema() == null)
            {
                entityType.SetSchema(this.Names.Schema);
            }
        }

        YafDbContext.ApplyForumConventions(modelBuilder);

        this.Provider.ConfigureModel(modelBuilder);
    }

    /// <summary>
    /// Configures the model of the extension (in place of <see cref="DbContext.OnModelCreating"/>, which the base class
    /// uses for the forum entities and the names).
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    protected virtual void OnExtensionModelCreating(ModelBuilder modelBuilder)
    {
        // the entities of the DbSet properties, by convention
    }

    /// <summary>
    /// The entities of the forum the extension uses: its <c>DbSet</c> properties and the targets of the navigations and
    /// foreign keys of its own entities.
    /// </summary>
    /// <param name="own">The entities of the extension.</param>
    /// <returns>The types.</returns>
    private HashSet<Type> UsedForumEntities(IEnumerable<Microsoft.EntityFrameworkCore.Metadata.IMutableEntityType> own)
    {
        var used = new HashSet<Type>(
            this.GetType().GetProperties()
                .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
                .Select(p => p.PropertyType.GetGenericArguments()[0])
                .Where(IsForumEntity));

        foreach (var entityType in own)
        {
            used.UnionWith(
                entityType.GetForeignKeys().Select(k => k.PrincipalEntityType.ClrType)
                    .Concat(entityType.GetNavigations().Select(n => n.TargetEntityType.ClrType))
                    .Where(IsForumEntity));
        }

        return used;
    }
}
