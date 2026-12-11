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
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

using SpinYaff.Data.EF.Migrations;

/// <summary>
/// The base of the migrations of an extension context (50-15). An extension has one set of migrations for every
/// database: generate them with SQLite (<c>SqliteYafDesignTime.CreateOptions</c>), and when they run, the
/// operations are adapted to the provider and the names of the forum:
/// <list type="bullet">
///   <item>the placeholder qualifier becomes the qualifier (and schema) of the forum, as in <see cref="YafMigration"/>;</item>
///   <item>a column of the current model of the context gets the store type and the provider annotations (identity,
///     auto increment, ...) of the forum's provider, a column the model no longer has the default type of its CLR
///     type; the provider annotations of the generating provider are removed.</item>
/// </list>
/// Raw SQL (<c>migrationBuilder.Sql</c>) is not adapted: write it for every provider or check
/// <c>migrationBuilder.ActiveProvider</c>.
/// </summary>
public abstract class YafExtensionMigration : Migration
{
    /// <summary>
    /// The context whose migrations run in the current async flow.
    /// </summary>
    private readonly static AsyncLocal<Target> Current = new();

    /// <inheritdoc />
    public override IReadOnlyList<MigrationOperation> UpOperations => Adapt(this.Build(this.Up));

    /// <inheritdoc />
    public override IReadOnlyList<MigrationOperation> DownOperations => Adapt(this.Build(this.Down));

    /// <inheritdoc />
    public override IModel TargetModel => Current.Value?.Model ?? base.TargetModel;

    /// <summary>
    /// Runs the migrations of an extension context that are not applied yet.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>A task.</returns>
    internal static async Task MigrateAsync(YafExtensionDbContext context, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var previous = Current.Value;

        Current.Value = new Target(
            context.GetService<IDesignTimeModel>().Model,
            context.GetService<IRelationalAnnotationProvider>());

        try
        {
            using (YafMigrationNames.Use(context.Names))
            {
                await context.Database.MigrateAsync(token);
            }
        }
        finally
        {
            Current.Value = previous;
        }
    }

    /// <summary>
    /// The operations of <c>Up</c> or <c>Down</c>, with the names of the forum (as <see cref="YafMigration"/>).
    /// </summary>
    /// <param name="build">The method.</param>
    /// <returns>The operations.</returns>
    private List<MigrationOperation> Build(Action<MigrationBuilder> build)
    {
        var builder = new MigrationBuilder(this.ActiveProvider);

        build(builder);

        if (YafMigrationNames.Current is { } names)
        {
            foreach (var operation in builder.Operations)
            {
                YafMigrationNames.Rewrite(operation, names);
            }
        }

        return builder.Operations;
    }

    /// <summary>
    /// Adapts the operations to the provider of the forum.
    /// </summary>
    /// <param name="operations">The operations.</param>
    /// <returns>The operations.</returns>
    private static IReadOnlyList<MigrationOperation> Adapt(IReadOnlyList<MigrationOperation> operations)
    {
        if (Current.Value is not { } target)
        {
            return operations;
        }

        var model = target.Model.GetRelationalModel();

        foreach (var operation in operations)
        {
            switch (operation)
            {
                case CreateTableOperation create:
                    var table = model.FindTable(create.Name, create.Schema);

                    ReplaceProviderAnnotations(create, table == null ? [] : target.Annotations.For(table, true));

                    foreach (var column in create.Columns)
                    {
                        AdaptColumn(column, table?.FindColumn(column.Name), target);
                    }

                    break;
                case AlterColumnOperation alter:
                    AdaptColumn(alter, model.FindTable(alter.Table, alter.Schema)?.FindColumn(alter.Name), target);
                    AdaptColumn(alter.OldColumn, null, target);
                    break;
                case AddColumnOperation add:
                    AdaptColumn(add, model.FindTable(add.Table, add.Schema)?.FindColumn(add.Name), target);
                    break;
                case CreateIndexOperation index:
                    var tableIndex = model.FindTable(index.Table, index.Schema)?.Indexes.FirstOrDefault(i => i.Name == index.Name);

                    ReplaceProviderAnnotations(index, tableIndex == null ? [] : target.Annotations.For(tableIndex, true));
                    break;
                default:
                    ReplaceProviderAnnotations(operation, []);
                    break;
            }
        }

        return operations;
    }

    /// <summary>
    /// The store type and the provider annotations of the column of the model, the default type when the model has no
    /// such column.
    /// </summary>
    /// <param name="operation">The column operation.</param>
    /// <param name="column">The column of the model.</param>
    /// <param name="target">The target.</param>
    private static void AdaptColumn(ColumnOperation operation, IColumn column, Target target)
    {
        operation.ColumnType = column?.StoreType;

        ReplaceProviderAnnotations(operation, column == null ? [] : target.Annotations.For(column, true));
    }

    /// <summary>
    /// Removes the annotations of the providers (<c>Sqlite:Autoincrement</c>, <c>SqlServer:Identity</c>, ...) and adds the
    /// ones of the forum's provider.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <param name="annotations">The annotations of the forum's provider.</param>
    private static void ReplaceProviderAnnotations(MigrationOperation operation, IEnumerable<IAnnotation> annotations)
    {
        foreach (var name in operation.GetAnnotations()
                     .Select(a => a.Name)
                     .Where(n => n.Contains(':', StringComparison.Ordinal) &&
                                 !n.StartsWith("Relational:", StringComparison.Ordinal))
                     .ToList())
        {
            operation.RemoveAnnotation(name);
        }

        foreach (var annotation in annotations)
        {
            operation[annotation.Name] = annotation.Value;
        }
    }

    /// <summary>
    /// The model and the annotations of the provider of the context whose migrations run.
    /// </summary>
    /// <param name="Model">The design-time model of the context.</param>
    /// <param name="Annotations">The annotation provider of the provider.</param>
    private sealed record Target(IModel Model, IRelationalAnnotationProvider Annotations);
}
