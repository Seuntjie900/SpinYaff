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

namespace SpinYaff.Data.EF.Migrations;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;

using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

/// <summary>
/// The base of the forum's migrations (50-04). A migration is generated from a model with the placeholder qualifier
/// <see cref="YafMigrationNames.Placeholder"/>; its operations get the qualifier and schema of the forum when they run.
/// So one migration serves every qualifier, and the migrations contain no literal <c>yaf_</c>.
/// </summary>
public abstract class YafMigration : Migration
{
    /// <inheritdoc />
    public override IReadOnlyList<MigrationOperation> UpOperations => this.Build(this.Up);

    /// <inheritdoc />
    public override IReadOnlyList<MigrationOperation> DownOperations => this.Build(this.Down);

    /// <summary>
    /// Builds the operations again for each call (the base class caches them), then puts in the names of the forum.
    /// </summary>
    /// <param name="build">The <see cref="Migration.Up"/> or <see cref="Migration.Down"/> method.</param>
    /// <returns>The operations.</returns>
    private List<MigrationOperation> Build(Action<MigrationBuilder> build)
    {
        var builder = new MigrationBuilder(this.ActiveProvider);

        build(builder);

        var names = YafMigrationNames.Current;

        if (names != null)
        {
            foreach (var operation in builder.Operations)
            {
                YafMigrationNames.Rewrite(operation, names);
            }
        }

        if (this.ActiveProvider?.EndsWith("Sqlite", StringComparison.Ordinal) == true)
        {
            DropColumnsWithSql(builder.Operations);
        }

        return builder.Operations;
    }

    /// <summary>
    /// SQLite: EF drops a column by rebuilding its table from the model, where it doesn't find the table (the model
    /// has the placeholder names). SQLite drops a column itself since 3.35.
    /// </summary>
    /// <param name="operations">The operations.</param>
    private static void DropColumnsWithSql(List<MigrationOperation> operations)
    {
        for (var i = 0; i < operations.Count; i++)
        {
            if (operations[i] is DropColumnOperation drop)
            {
                operations[i] = new SqlOperation { Sql = $"ALTER TABLE \"{drop.Table}\" DROP COLUMN \"{drop.Name}\";" };
            }
        }
    }
}

/// <summary>
/// The names the migrations run with (50-04).
/// </summary>
public static class YafMigrationNames
{
    /// <summary>
    /// The qualifier of the model the migrations are generated from.
    /// </summary>
    public const string Placeholder = "{YafQ}";

    /// <summary>
    /// The placeholder in a name the provider writes in lower case (for example PostgreSQL's composite keys).
    /// </summary>
    public static readonly string LowerPlaceholder = Placeholder.ToLowerInvariant();

    private static readonly AsyncLocal<YafDbNames> CurrentNames = new();

    /// <summary>
    /// Gets the names of the forum whose database is migrated, <see langword="null"/> outside a migration (then the
    /// operations keep the placeholders, for the tests and for <c>dotnet ef migrations script</c>).
    /// </summary>
    public static YafDbNames Current => CurrentNames.Value;

    /// <summary>
    /// Runs the action with the names of the forum.
    /// </summary>
    /// <param name="names">The names.</param>
    /// <returns>The scope; dispose it to end it.</returns>
    public static IDisposable Use(YafDbNames names)
    {
        var previous = CurrentNames.Value;

        CurrentNames.Value = names;

        return new Scope(() => CurrentNames.Value = previous);
    }

    /// <summary>
    /// Puts the qualifier into a name or SQL text: the placeholder becomes the qualifier, the lower-case placeholder
    /// the lower-case qualifier. A quoted name in SQL (<c>"{YafQ}Topic"</c>) also gets the schema.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="names">The names.</param>
    /// <param name="sql">Whether the text is SQL (then the quoted names get the schema).</param>
    /// <returns>The text with the names.</returns>
    public static string Apply(string text, YafDbNames names, bool sql = false)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains(LowerPlaceholder, StringComparison.OrdinalIgnoreCase))
        {
            return text;
        }

        if (sql && names.Schema != null)
        {
            text = text.Replace($"\"{Placeholder}", $"\"{names.Schema}\".\"{Placeholder}", StringComparison.Ordinal)
                .Replace($"\"{LowerPlaceholder}", $"\"{names.Schema}\".\"{LowerPlaceholder}", StringComparison.Ordinal);
        }

        return text.Replace(Placeholder, names.Qualifier, StringComparison.Ordinal)
            .Replace(LowerPlaceholder, names.Qualifier.ToLowerInvariant(), StringComparison.Ordinal);
    }

    /// <summary>
    /// Puts the names of the forum into an operation and the operations, columns and constraints in it: every string
    /// property, and the schema where the operation has none.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <param name="names">The names.</param>
    public static void Rewrite(object operation, YafDbNames names)
    {
        foreach (var property in operation.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            if (property.PropertyType == typeof(string) && property.CanWrite)
            {
                var value = (string)property.GetValue(operation);

                if (property.Name.EndsWith("Schema", StringComparison.Ordinal))
                {
                    if (value == null && names.Schema != null)
                    {
                        property.SetValue(operation, names.Schema);
                    }

                    continue;
                }

                var rewritten = Apply(value, names, operation is SqlOperation);

                if (!ReferenceEquals(rewritten, value))
                {
                    property.SetValue(operation, rewritten);
                }
            }
            else if (property.PropertyType == typeof(string[]) && property.CanWrite &&
                     property.GetValue(operation) is string[] values)
            {
                for (var i = 0; i < values.Length; i++)
                {
                    values[i] = Apply(values[i], names);
                }
            }
            else if (typeof(MigrationOperation).IsAssignableFrom(property.PropertyType) &&
                     property.GetValue(operation) is { } nested)
            {
                Rewrite(nested, names);
            }
            else if (typeof(IEnumerable).IsAssignableFrom(property.PropertyType) && property.PropertyType != typeof(string) &&
                     property.GetValue(operation) is IEnumerable items)
            {
                foreach (var item in items)
                {
                    if (item is MigrationOperation)
                    {
                        Rewrite(item, names);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Ends a <see cref="Use"/>.
    /// </summary>
    /// <param name="end">The end.</param>
    private sealed class Scope(Action end) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            end();
        }
    }
}
