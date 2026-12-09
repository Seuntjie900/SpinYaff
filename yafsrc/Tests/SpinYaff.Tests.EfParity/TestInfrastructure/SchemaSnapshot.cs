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

namespace SpinYaff.Tests.EfParity.TestInfrastructure;

using System.Text.RegularExpressions;

using Npgsql;

/// <summary>
/// The schema of a PostgreSQL database (schema <c>public</c>) as a set of readable facts, one line each
/// (50-03): tables, columns (type, nullability, default), constraints (primary keys, foreign keys with their
/// delete rule, unique and check constraints), the indexes that are no constraint, views (normalized definition)
/// and sequences. The order of the columns is not compared (EF orders them its own way, the order has no effect).
/// </summary>
public static partial class SchemaSnapshot
{
    /// <summary>
    /// Reads the facts of a database.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The facts, sorted.</returns>
    public async static Task<SortedSet<string>> ReadAsync(string connectionString)
    {
        var facts = new SortedSet<string>(StringComparer.Ordinal);

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await ReadAsync(
            connection,
            """
            select c.relname from pg_class c join pg_namespace n on n.oid = c.relnamespace
            where n.nspname = 'public' and c.relkind in ('r', 'p') and c.relname not like '%__EFMigrationsHistory'
            """,
            r => $"table {r.GetString(0)}",
            facts);

        await ReadAsync(
            connection,
            """
            select c.relname, a.attname, format_type(a.atttypid, a.atttypmod), a.attnotnull,
                   coalesce(pg_get_expr(d.adbin, d.adrelid), ''), a.attidentity
            from pg_attribute a
            join pg_class c on c.oid = a.attrelid
            join pg_namespace n on n.oid = c.relnamespace
            left join pg_attrdef d on d.adrelid = a.attrelid and d.adnum = a.attnum
            where n.nspname = 'public' and c.relkind in ('r', 'p') and a.attnum > 0 and not a.attisdropped
                  and c.relname not like '%__EFMigrationsHistory'
            """,
            r =>
            {
                var fact = $"column {r.GetString(0)}.{r.GetString(1)} {r.GetString(2)}{(r.GetBoolean(3) ? " not null" : " null")}";

                if (r.GetString(4).Length > 0)
                {
                    fact += $" default {r.GetString(4)}";
                }

                var identity = r.GetFieldValue<char>(5);

                if (identity != '\0')
                {
                    fact += $" identity {identity}";
                }

                return fact;
            },
            facts);

        await ReadAsync(
            connection,
            """
            select c.relname, con.conname, con.contype, pg_get_constraintdef(con.oid)
            from pg_constraint con
            join pg_class c on c.oid = con.conrelid
            join pg_namespace n on n.oid = c.relnamespace
            where n.nspname = 'public' and con.contype in ('p', 'f', 'u', 'c', 'x')
                  and c.relname not like '%__EFMigrationsHistory'
            """,
            r => Constraint(r.GetString(0), r.GetString(1), r.GetString(3)),
            facts);

        await ReadAsync(
            connection,
            """
            select t.relname, i.relname, pg_get_indexdef(i.oid)
            from pg_index x
            join pg_class i on i.oid = x.indexrelid
            join pg_class t on t.oid = x.indrelid
            join pg_namespace n on n.oid = t.relnamespace
            where n.nspname = 'public' and t.relname not like '%__EFMigrationsHistory'
                  and not exists (select 1 from pg_constraint con where con.conindid = x.indexrelid)
            """,
            r => Index(r.GetString(0), r.GetString(1), Indexdef(r.GetString(2))),
            facts);

        await ReadAsync(
            connection,
            """
            select c.relname, pg_get_viewdef(c.oid, true) from pg_class c join pg_namespace n on n.oid = c.relnamespace
            where n.nspname = 'public' and c.relkind = 'v'
            """,
            r => $"view {r.GetString(0)}: {Whitespace().Replace(r.GetString(1), " ").Trim()}",
            facts);

        await ReadAsync(
            connection,
            """
            select s.relname, coalesce(t.relname || '.' || a.attname, '')
            from pg_class s
            join pg_namespace n on n.oid = s.relnamespace
            left join pg_depend d on d.objid = s.oid and d.classid = 'pg_class'::regclass and d.deptype in ('a', 'i')
            left join pg_class t on t.oid = d.refobjid
            left join pg_attribute a on a.attrelid = d.refobjid and a.attnum = d.refobjsubid
            where n.nspname = 'public' and s.relkind = 'S' and s.relname not like '%__EFMigrationsHistory%'
            """,
            r => $"sequence {r.GetString(0)} owned by {r.GetString(1)}",
            facts);

        return facts;
    }

    /// <summary>
    /// The view definitions of a database, to create the same views in another database.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The view names and their definitions.</returns>
    public async static Task<Dictionary<string, string>> ReadViewsAsync(string connectionString)
    {
        var views = new Dictionary<string, string>(StringComparer.Ordinal);

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            select c.relname, pg_get_viewdef(c.oid) from pg_class c join pg_namespace n on n.oid = c.relnamespace
            where n.nspname = 'public' and c.relkind = 'v'
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            views[reader.GetString(0)] = reader.GetString(1);
        }

        return views;
    }

    /// <summary>
    /// The differences of two snapshots, without the expected ones.
    /// </summary>
    /// <param name="left">The name of the first database (as in the allow-list).</param>
    /// <param name="leftFacts">The facts of the first database.</param>
    /// <param name="right">The name of the second database.</param>
    /// <param name="rightFacts">The facts of the second database.</param>
    /// <param name="expected">The expected differences.</param>
    /// <param name="used">Collects the expected differences that matched.</param>
    /// <returns>The unexpected differences, readable.</returns>
    public static List<string> Diff(
        string left,
        SortedSet<string> leftFacts,
        string right,
        SortedSet<string> rightFacts,
        IReadOnlyList<ExpectedDifference> expected,
        ISet<ExpectedDifference> used)
    {
        var differences = new List<string>();

        void Add(string only, IEnumerable<string> facts)
        {
            foreach (var fact in facts)
            {
                var match = expected.FirstOrDefault(e => e.Matches(only, fact));

                if (match != null)
                {
                    used.Add(match);
                }
                else
                {
                    differences.Add($"only in {only}: {fact}");
                }
            }
        }

        Add(left, leftFacts.Except(rightFacts, StringComparer.Ordinal));
        Add(right, rightFacts.Except(leftFacts, StringComparer.Ordinal));

        return differences;
    }

    private async static Task ReadAsync(
        NpgsqlConnection connection,
        string sql,
        Func<NpgsqlDataReader, string> fact,
        SortedSet<string> facts)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            facts.UnionWith(fact(reader).Split(Environment.NewLine));
        }
    }

    /// <summary>
    /// A constraint; a unique constraint is a <c>unique</c> fact (the same as a unique index) and a
    /// <c>unique-kind</c> fact.
    /// </summary>
    private static string Constraint(string table, string name, string definition)
    {
        return definition.StartsWith("UNIQUE (", StringComparison.Ordinal)
                   ? $"unique {table} {name}: {definition["UNIQUE ".Length..]}{Environment.NewLine}unique-kind {table} {name}: constraint"
                   : $"constraint {table} {name}: {definition}";
    }

    /// <summary>
    /// An index that is no constraint; a unique btree index without a predicate is a <c>unique</c> fact (the same as
    /// a unique constraint) and a <c>unique-kind</c> fact.
    /// </summary>
    private static string Index(string table, string name, string definition)
    {
        return definition.StartsWith("UNIQUE btree (", StringComparison.Ordinal) && definition.EndsWith(')')
                                                                                    && !definition.Contains(" WHERE ", StringComparison.Ordinal)
                   ? $"unique {table} {name}: {definition["UNIQUE btree ".Length..]}{Environment.NewLine}unique-kind {table} {name}: index"
                   : $"index {table} {name}: {definition}";
    }

    /// <summary>
    /// The definition of an index without the schema: <c>UNIQUE btree ("A", "B")</c>.
    /// </summary>
    private static string Indexdef(string definition)
    {
        var match = IndexDefinition().Match(definition);

        return match.Success ? $"{match.Groups["unique"].Value}{match.Groups["rest"].Value}" : definition;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"^CREATE (?<unique>UNIQUE )?INDEX \S+ ON \S+ USING (?<rest>.*)$")]
    private static partial Regex IndexDefinition();
}

/// <summary>
/// A difference of the schemas that is expected (<c>expected-differences.json</c>).
/// </summary>
/// <param name="Only">The database the fact is only in: <c>OrmLite</c> or <c>EF</c> (new install against the EF schema), <c>Upgraded</c> or <c>NewInstall</c> (upgraded 3.2.19 database against a new install).</param>
/// <param name="Pattern">A regular expression that matches the whole fact.</param>
/// <param name="Reason">Why the difference is expected.</param>
public sealed record ExpectedDifference(string Only, string Pattern, string Reason)
{
    /// <summary>
    /// Gets whether the difference matches a fact.
    /// </summary>
    /// <param name="only">The database the fact is only in.</param>
    /// <param name="fact">The fact.</param>
    /// <returns>Whether it matches.</returns>
    public bool Matches(string only, string fact)
    {
        return string.Equals(this.Only, only, StringComparison.Ordinal)
               && Regex.IsMatch(fact, $"^(?:{this.Pattern})$", RegexOptions.None, TimeSpan.FromSeconds(1));
    }
}
