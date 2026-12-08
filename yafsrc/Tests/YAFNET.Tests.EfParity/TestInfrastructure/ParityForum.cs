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


namespace YAF.Tests.EfParity.TestInfrastructure;

using System.Collections.Concurrent;
using System.Runtime.Caching;
using System.Text;

using Autofac;

using YAF.Core.Context;
using YAF.Core.Data;
using YAF.Types.EventProxies;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Events;

/// <summary>
/// The parity harness of the data stores (50-06): an installed forum (and its seed) is the template database, each
/// run of an operation starts on a fresh copy of it (<c>CREATE DATABASE ... TEMPLATE</c>). An operation runs once with
/// the OrmLite stores and once with the EF stores, and the results, the rows of the tables and the repository events
/// are compared.
/// </summary>
public sealed class ParityForum : IAsyncDisposable
{
    private readonly string template;

    private readonly string working;

    private readonly ParityEngineSelector selector;

    private readonly ForumApplication forum;

    private ParityForum(string template, string working, ParityEngineSelector selector, ForumApplication forum)
    {
        this.template = template;
        this.working = working;
        this.selector = selector;
        this.forum = forum;
    }

    /// <summary>
    /// Gets the board context of the forum.
    /// </summary>
    public static BoardContext Locator => BoardContext.Current;

    /// <summary>
    /// Installs the forum into a template database, seeds it, and starts the forum on a copy.
    /// </summary>
    /// <param name="prefix">The prefix of the database names.</param>
    /// <param name="seed">The seed, run with OrmLite after the install.</param>
    /// <returns>The harness.</returns>
    public async static Task<ParityForum> CreateAsync(string prefix, Func<BoardContext, Task> seed = null)
    {
        var template = DatabaseServer.Current.CreateDatabase($"{prefix}_t");

        await using (var install = await ForumApplication.InstallAsync(template))
        {
            if (seed != null)
            {
                await seed(BoardContext.Current);
            }
        }

        DatabaseServer.Current.ClearPools();

        var working = DatabaseServer.Current.WithDatabase(template, $"{DatabaseServer.Current.DatabaseName(template)}_w");

        CopyDatabase(template, working);

        var selector = new ParityEngineSelector();

        var forum = await ForumApplication.StartAsync(
            working,
            builder =>
            {
                builder.RegisterInstance(selector).As<IDataEngineSelector>();
                builder.RegisterGeneric(typeof(RecordingHandler<>)).As(typeof(IHandleEvent<>)).InstancePerDependency();
            });

        return new ParityForum(template, working, selector, forum);
    }

    /// <summary>
    /// Runs an operation with both engines, each on a fresh copy of the template.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="operation">The operation.</param>
    /// <param name="tables">The tables (model names) whose rows are compared after the operation.</param>
    /// <returns>The results of both engines.</returns>
    public async Task<ParityResult<TResult>> RunAsync<TResult>(Func<BoardContext, Task<TResult>> operation, params string[] tables)
    {
        var ormLite = await this.RunAsync(DataEngines.OrmLite, operation, tables);
        var ef = await this.RunAsync(DataEngines.EF, operation, tables);

        return new ParityResult<TResult>(ormLite, ef);
    }

    /// <summary>
    /// Runs an operation with both engines, each on a fresh copy of the template.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="operation">The operation.</param>
    /// <param name="tables">The tables (model names) whose rows are compared after the operation.</param>
    /// <returns>The results of both engines.</returns>
    public Task<ParityResult<TResult>> RunAsync<TResult>(Func<BoardContext, TResult> operation, params string[] tables)
    {
        return this.RunAsync(locator => Task.FromResult(operation(locator)), tables);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await this.forum.DisposeAsync();

        DatabaseServer.Current.DropDatabase(this.working);
        DatabaseServer.Current.DropDatabase(this.template);
    }

    private static void CopyDatabase(string template, string target)
    {
        DatabaseServer.Current.CopyDatabase(template, target);
    }

    private async Task<EngineRun<TResult>> RunAsync<TResult>(string engine, Func<BoardContext, Task<TResult>> operation, string[] tables)
    {
        CopyDatabase(this.template, this.working);

        // the caches of the forum hold the data of the other run
        foreach (var key in MemoryCache.Default.Select(item => item.Key).ToList())
        {
            MemoryCache.Default.Remove(key);
        }

        Locator.Get<IDataCache>().Clear();
        RecordingHandler.Events.Clear();

        this.selector.Engine = engine;

        TResult result;
        Exception error = null;

        RecordingHandler.InRun.Value = true;

        try
        {
            result = await operation(Locator);
        }
        catch (Exception exception)
        {
            result = default;
            error = exception;
        }

        RecordingHandler.InRun.Value = false;

        var events = RecordingHandler.Events.ToList();
        var rows = new Dictionary<string, List<string>>();

        foreach (var table in tables)
        {
            rows[table] = await ReadRowsAsync(this.working, $"{ForumApplication.Qualifier}{table}");
        }

        return new EngineRun<TResult>(engine, result, error, rows, events);
    }

    /// <summary>
    /// Reads the rows of a table, sorted, a row as <c>column=value</c> pairs (separated by <see cref="ParityResult.Separator"/>).
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <param name="table">The table name.</param>
    /// <returns>The rows.</returns>
    public async static Task<List<string>> ReadRowsAsync(string connectionString, string table)
    {
        await using var connection = await DatabaseServer.Current.OpenAsync(connectionString);

        await using var command = connection.CreateCommand();

        command.CommandText = $"select * from {DatabaseServer.Current.Quote(table)}";
        await using var reader = await command.ExecuteReaderAsync();

        var rows = new List<string>();

        while (await reader.ReadAsync())
        {
            var row = new StringBuilder();

            for (var i = 0; i < reader.FieldCount; i++)
            {
                row.Append(reader.GetName(i)).Append('=').Append(reader.IsDBNull(i) ? "null" : DatabaseServer.Current.NormalizeCell(Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture))).Append(ParityResult.Separator);
            }

            rows.Add(row.ToString());
        }

        rows.Sort(StringComparer.Ordinal);

        return rows;
    }

    /// <summary>
    /// The engine of the test.
    /// </summary>
    internal sealed class ParityEngineSelector : IDataEngineSelector
    {
        public string Engine { get; set; } = DataEngines.OrmLite;

        public string EngineOf(Type storeType) => this.Engine;
    }
}

/// <summary>
/// The run of an operation with one engine.
/// </summary>
/// <typeparam name="TResult">The result type.</typeparam>
/// <param name="Engine">The engine.</param>
/// <param name="Result">The result.</param>
/// <param name="Error">The exception of the operation.</param>
/// <param name="Rows">The rows of the compared tables.</param>
/// <param name="Events">The repository events.</param>
public sealed record EngineRun<TResult>(
    string Engine,
    TResult Result,
    Exception Error,
    Dictionary<string, List<string>> Rows,
    List<string> Events);

/// <summary>
/// The constants of the parity results.
/// </summary>
public static class ParityResult
{
    /// <summary>
    /// The separator of the columns of a row (the unit separator: no column value contains it).
    /// </summary>
    public const char Separator = (char)31;
}

/// <summary>
/// The runs of an operation with both engines.
/// </summary>
/// <typeparam name="TResult">The result type.</typeparam>
/// <param name="OrmLite">The OrmLite run.</param>
/// <param name="Ef">The EF run.</param>
public sealed record ParityResult<TResult>(EngineRun<TResult> OrmLite, EngineRun<TResult> Ef)
{
    /// <summary>
    /// Asserts that both engines did the same: the same exception type or none, equivalent results, the same rows and
    /// the same repository events.
    /// </summary>
    /// <param name="ignoreColumns">Columns whose values differ by nature (e.g. the time of the run).</param>
    /// <returns>This result.</returns>
    public ParityResult<TResult> ShouldBeTheSame(params string[] ignoreColumns)
    {
        this.Ef.Error?.GetType().Should().Be(this.OrmLite.Error?.GetType(), this.Ef.Error?.ToString());
        this.OrmLite.Error?.GetType().Should().Be(this.Ef.Error?.GetType(), this.OrmLite.Error?.ToString());

        // a date that OrmLite sends as a parameter and reads back has milliseconds (PageLoad.PreviousVisit), EF keeps
        // the exact value
        this.Ef.Result.Should().BeEquivalentTo(
            this.OrmLite.Result,
            options => options.PreferringRuntimeMemberTypes()
                .Using<DateTime>(
                    date =>
                    {
                        // a known read difference of the provider (SQLite: OrmLite reads a date without time zone as
                        // local time; it wrote the date as an SQL literal, which has no fraction of a second)
                        var shift = DatabaseServer.Current.OrmLiteDateShift(date.Subject);

                        if (shift != TimeSpan.Zero
                            && date.Subject > DateTime.MinValue.AddDays(1)
                            && date.Subject < DateTime.MaxValue.AddDays(-1)
                            && (date.Subject + shift - date.Expectation).Duration() < TimeSpan.FromSeconds(1))
                        {
                            return;
                        }

                        date.Subject.Should().BeCloseTo(date.Expectation, TimeSpan.FromMilliseconds(1));
                    })
                .WhenTypeIs<DateTime>());

        foreach (var (table, rows) in this.OrmLite.Rows)
        {
            Strip(this.Ef.Rows[table], ignoreColumns).Should().Equal(Strip(rows, ignoreColumns), $"the rows of {table} are the same");
        }

        this.Ef.Events.Should().Equal(this.OrmLite.Events, "the repository events are the same");

        return this;
    }

    private static List<string> Strip(List<string> rows, string[] ignoreColumns)
    {
        return [.. rows.Select(
            row => string.Join(
                "; ",
                row.Split(ParityResult.Separator, StringSplitOptions.RemoveEmptyEntries)
                    .Where(cell => !ignoreColumns.Contains(cell[..cell.IndexOf('=')], StringComparer.Ordinal))))
            .Order(StringComparer.Ordinal)];
    }
}

/// <summary>
/// Records the repository events.
/// </summary>
public static class RecordingHandler
{
    /// <summary>
    /// Gets the events of the current run.
    /// </summary>
    public static ConcurrentQueue<string> Events { get; } = new();

    /// <summary>
    /// Gets the flag of the async flow of a run: only its events are recorded. A background task of the forum (for
    /// example one that logs the error of a connection closed by the database copy) is not part of the run.
    /// </summary>
    public static System.Threading.AsyncLocal<bool> InRun { get; } = new();
}

/// <summary>
/// Records the repository events (<see cref="RepositoryEvent{T}"/>) of the runs.
/// </summary>
/// <typeparam name="TEvent">The event type.</typeparam>
public sealed class RecordingHandler<TEvent> : IHandleEvent<TEvent>
    where TEvent : IAmEvent
{
    /// <inheritdoc />
    public int Order => int.MinValue;

    /// <inheritdoc />
    public void Handle(TEvent @event)
    {
        var type = @event.GetType();

        if (RecordingHandler.InRun.Value && type.IsGenericType && type.GetGenericTypeDefinition() == typeof(RepositoryEvent<>))
        {
            RecordingHandler.Events.Enqueue($"{type.GetGenericArguments()[0].Name}.{type.GetProperty(nameof(RepositoryEvent<YAF.Types.Models.Tag>.RepositoryEventType))!.GetValue(@event)}");
        }
    }
}
