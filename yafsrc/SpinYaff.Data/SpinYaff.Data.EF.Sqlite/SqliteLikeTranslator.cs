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

namespace SpinYaff.Data.EF.Sqlite;

using System.Collections.Generic;
using System.Reflection;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// <c>string.Contains</c>, <c>StartsWith</c> and <c>EndsWith</c> as <c>LIKE</c> with escaped wildcards, as OrmLite
/// translates them. EF's SQLite provider uses <c>instr</c> and <c>substr</c>, which tell upper and lower case apart;
/// SQLite's <c>LIKE</c> does not (ASCII letters), so a search for "fri" finds "Friend" on both engines.
/// </summary>
internal sealed class SqliteLikeTranslator(ISqlExpressionFactory sql) : IMethodCallTranslator
{
    /// <summary>
    /// The escape character of the patterns (the one of OrmLite).
    /// </summary>
    private const string Escape = "^";

    private readonly static MethodInfo Contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;

    private readonly static MethodInfo StartsWith = typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string)])!;

    private readonly static MethodInfo EndsWith = typeof(string).GetMethod(nameof(string.EndsWith), [typeof(string)])!;

    /// <inheritdoc />
    public SqlExpression Translate(
        SqlExpression instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger)
    {
        if (instance == null || arguments.Count != 1)
        {
            return null;
        }

        string prefix;
        string suffix;

        if (method.Equals(Contains))
        {
            (prefix, suffix) = ("%", "%");
        }
        else if (method.Equals(StartsWith))
        {
            (prefix, suffix) = (string.Empty, "%");
        }
        else if (method.Equals(EndsWith))
        {
            (prefix, suffix) = ("%", string.Empty);
        }
        else
        {
            return null;
        }

        var typeMapping = Microsoft.EntityFrameworkCore.Query.ExpressionExtensions.InferTypeMapping(instance, arguments[0]);
        var match = sql.ApplyTypeMapping(instance, typeMapping);
        var value = sql.ApplyTypeMapping(arguments[0], typeMapping);

        SqlExpression pattern = this.EscapeWildcards(value);

        if (prefix.Length > 0)
        {
            pattern = sql.Add(sql.Constant(prefix, typeMapping), pattern);
        }

        if (suffix.Length > 0)
        {
            pattern = sql.Add(pattern, sql.Constant(suffix, typeMapping));
        }

        return sql.Like(match, pattern, sql.Constant(Escape, typeMapping));
    }

    /// <summary>
    /// The value with the escape character and the wildcards escaped (in SQL, the value can be a parameter).
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The escaped value.</returns>
    private SqlExpression EscapeWildcards(SqlExpression value)
    {
        foreach (var character in new[] { Escape, "%", "_" })
        {
            value = sql.Function(
                "replace",
                [value, sql.Constant(character, value.TypeMapping), sql.Constant(Escape + character, value.TypeMapping)],
                nullable: true,
                argumentsPropagateNullability: [true, false, false],
                typeof(string),
                value.TypeMapping);
        }

        return value;
    }
}

/// <summary>
/// Adds <see cref="SqliteLikeTranslator"/> to the translators of the provider.
/// </summary>
internal sealed class SqliteLikeTranslatorPlugin(ISqlExpressionFactory sql) : IMethodCallTranslatorPlugin
{
    /// <inheritdoc />
    public IEnumerable<IMethodCallTranslator> Translators { get; } = [new SqliteLikeTranslator(sql)];
}

/// <summary>
/// The options extension of the YAF SQLite services (the <c>LIKE</c> translation).
/// </summary>
internal sealed class SqliteYafOptionsExtension : IDbContextOptionsExtension
{
    /// <inheritdoc />
    public DbContextOptionsExtensionInfo Info => new ExtensionInfo(this);

    /// <inheritdoc />
    public void ApplyServices(IServiceCollection services)
    {
        services.AddScoped<IMethodCallTranslatorPlugin, SqliteLikeTranslatorPlugin>();
    }

    /// <inheritdoc />
    public void Validate(IDbContextOptions options)
    {
        // nothing to validate
    }

    /// <summary>
    /// The info of the extension.
    /// </summary>
    private sealed class ExtensionInfo(IDbContextOptionsExtension extension) : DbContextOptionsExtensionInfo(extension)
    {
        /// <inheritdoc />
        public override bool IsDatabaseProvider => false;

        /// <inheritdoc />
        public override string LogFragment => "using YAF SQLite LIKE ";

        /// <inheritdoc />
        public override int GetServiceProviderHashCode() => 0;

        /// <inheritdoc />
        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other) => other is ExtensionInfo;

        /// <inheritdoc />
        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo)
        {
            debugInfo["YAF:SqliteLike"] = "1";
        }
    }
}
