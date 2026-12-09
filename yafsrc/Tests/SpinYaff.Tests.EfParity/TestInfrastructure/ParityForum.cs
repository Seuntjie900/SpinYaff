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

using System.Collections.Concurrent;
using System.Runtime.Caching;
using System.Text;

using Autofac;

using SpinYaff.Core.Context;
using SpinYaff.Core.Data;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Events;

/// <summary>
/// The harness of the store tests (50-06): an installed forum (and its seed) is the template database, each run of an
/// operation starts on a fresh copy of it (<c>CREATE DATABASE ... TEMPLATE</c>). The result of the operation, the rows
/// of the tables and the repository events are compared with the run of the OrmLite stores, recorded before 50-14
/// removed them (<see cref="StoreSnapshots"/>).
/// </summary>
public sealed class ParityForum : IAsyncDisposable
{
    private readonly string template;

    private readonly string working;

    private readonly ForumApplication forum;

    private ParityForum(string template, string working, ForumApplication forum, DateTime reference)
    {
        this.Reference = reference;
        this.template = template;
        this.working = working;
        this.forum = forum;
    }

    /// <summary>
    /// Gets the board context of the forum.
    /// </summary>
    public static BoardContext Locator => BoardContext.Current;

    /// <summary>
    /// Gets the time the forum was seeded: the recorded dates near it are relative to it (<see cref="StoreSnapshots"/>).
    /// </summary>
    public DateTime Reference { get; }

    /// <summary>
    /// Installs the forum into a template database, seeds it, and starts the forum on a copy.
    /// </summary>
    /// <param name="prefix">The prefix of the database names.</param>
    /// <param name="seed">The seed, run after the install.</param>
    /// <returns>The harness.</returns>
    public async static Task<ParityForum> CreateAsync(string prefix, Func<BoardContext, Task> seed = null)
    {
        var reference = DateTime.UtcNow;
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

        var forum = await ForumApplication.StartAsync(
            working,
            builder => builder.RegisterGeneric(typeof(RecordingHandler<>)).As(typeof(IHandleEvent<>)).InstancePerDependency());

        return new ParityForum(template, working, forum, reference);
    }

    /// <summary>
    /// Runs an operation on a fresh copy of the template, and reads the recorded run of OrmLite.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="operation">The operation.</param>
    /// <param name="tables">The tables (model names) whose rows are compared after the operation.</param>
    /// <returns>The recorded and the actual run.</returns>
    public async Task<ParityResult<TResult>> RunAsync<TResult>(Func<BoardContext, Task<TResult>> operation, params string[] tables)
    {
        var key = StoreSnapshots.NextKey();

        var ef = await this.RunAsync("EF", operation, tables);

        if (StoreSnapshots.Recording)
        {
            // an intended change of a result: the run becomes the expected one
            StoreSnapshots.Record(key, ef, this.Reference, DateTime.UtcNow - this.Reference);
        }

        // the result of OrmLite, recorded before 50-14 removed it
        var (expected, elapsed, recorded) = StoreSnapshots.Read<TResult>(key, this.Reference);

        var tolerance = (elapsed > DateTime.UtcNow - this.Reference ? elapsed : DateTime.UtcNow - this.Reference)
                        + TimeSpan.FromMinutes(1);

        return new ParityResult<TResult>(expected, ef)
                   {
                       Reference = this.Reference, Recorded = recorded, RecentTolerance = tolerance
                   };
    }

    /// <summary>
    /// Runs an operation on a fresh copy of the template, and reads the recorded run of OrmLite.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="operation">The operation.</param>
    /// <param name="tables">The tables (model names) whose rows are compared after the operation.</param>
    /// <returns>The recorded and the actual run.</returns>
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
    /// Gets the time the forum was seeded (see <see cref="StoreSnapshots"/>).
    /// </summary>
    public DateTime Reference { get; init; }

    /// <summary>
    /// Gets the time the forum of the recorded run was seeded (see <see cref="StoreSnapshots"/>).
    /// </summary>
    public DateTime Recorded { get; init; }

    /// <summary>
    /// Gets the tolerance of the dates near <see cref="Reference"/>: they differ by the time the calls took.
    /// </summary>
    public TimeSpan RecentTolerance { get; init; }

    /// <summary>
    /// Asserts that both engines did the same: the same exception type or none, equivalent results, the same rows and
    /// the same repository events.
    /// </summary>
    /// <param name="ignoreColumns">Columns whose values differ by nature (e.g. the time of the run).</param>
    /// <returns>This result.</returns>
    public ParityResult<TResult> ShouldBeTheSame(params string[] ignoreColumns)
    {
        ErrorName(this.Ef.Error).Should().Be(ErrorName(this.OrmLite.Error), this.Ef.Error?.ToString());

        // a date that OrmLite sends as a parameter and reads back has milliseconds (PageLoad.PreviousVisit), EF keeps
        // the exact value
        this.Ef.Result.Should().BeEquivalentTo(
            this.OrmLite.Result,
            options => options.PreferringRuntimeMemberTypes()
                .Excluding(member => StoreSnapshots.RandomColumns.Contains(member.Name))
                .Using<string>(
                    text =>
                    {
                        // a value made at random: only its kind is the same
                        if (Guid.TryParse(text.Expectation, out _))
                        {
                            Guid.TryParse(text.Subject, out _).Should().BeTrue($"{text.Subject} is a Guid");
                            return;
                        }

                        if (text.Subject == text.Expectation)
                        {
                            return;
                        }

                        // a date (as text) made from the time of the run
                        var expected = StoreSnapshots.RelatedOffset(text.Expectation, this.Recorded);

                        if (expected != null)
                        {
                            var actual = StoreSnapshots.RelatedOffset(text.Subject, this.Reference);

                            actual.Should().NotBeNull($"{text.Subject} is a date as {text.Expectation}");
                            actual!.Value.Should().BeCloseTo(expected.Value, this.RecentTolerance);
                            return;
                        }

                        text.Subject.Should().Be(text.Expectation);
                    })
                .WhenTypeIs<string>()
                .Using<DateTime>(
                    date =>
                    {
                        // a date near the seed time is recorded relative to it, the calls took their time
                        var tolerance = (date.Expectation - this.Reference).Duration() <= StoreSnapshots.RecentWindow
                                            ? this.RecentTolerance
                                            : TimeSpan.FromMilliseconds(1);

                        // a known read difference of the provider (SQLite: OrmLite reads a date without time zone as
                        // local time; it wrote the date as an SQL literal, which has no fraction of a second)
                        var shift = DatabaseServer.Current.OrmLiteDateShift(date.Subject);

                        if (shift != TimeSpan.Zero
                            && date.Subject > DateTime.MinValue.AddDays(1)
                            && date.Subject < DateTime.MaxValue.AddDays(-1)
                            && (date.Subject + shift - date.Expectation).Duration() < tolerance + TimeSpan.FromSeconds(1))
                        {
                            return;
                        }

                        // a date further away made from the time of the recorded run (e.g. a topic posted 60 days
                        // before it): the same time before the seed time of this run
                        if ((date.Expectation - this.Recorded).Duration() <= StoreSnapshots.RelatedWindow
                            && (date.Subject - (date.Expectation + (this.Reference - this.Recorded))).Duration()
                            <= this.RecentTolerance)
                        {
                            return;
                        }

                        date.Subject.Should().BeCloseTo(date.Expectation, tolerance);
                    })
                .WhenTypeIs<DateTime>());

        foreach (var (table, rows) in this.OrmLite.Rows)
        {
            // SearchVector: the full text column of PostgreSQL, computed by the database; the EF migrations add it,
            // the OrmLite install of the recorded run had none
            var actual = Strip(
                StoreSnapshots.MaskRows(this.Ef.Rows[table], this.Reference),
                [.. ignoreColumns, "SearchVector"]);
            var expected = Strip(rows, ignoreColumns);

            if (!this.SameRows(actual, expected))
            {
                actual.Should().Equal(expected, $"the rows of {table} are the same");
            }
        }

        this.Ef.Events.Should().Equal(this.OrmLite.Events, "the repository events are the same");

        return this;
    }

    private static string ErrorName(Exception error)
    {
        return error is RecordedError recorded ? recorded.TypeName : error?.GetType().FullName;
    }

    /// <summary>
    /// Compares the rows cell by cell: a date of the recorded run made from its time (e.g. a topic posted 60 days
    /// before the seed) matches the same time before the seed of this run.
    /// </summary>
    private bool SameRows(List<string> actual, List<string> expected)
    {
        if (actual.Count != expected.Count)
        {
            return false;
        }

        // the rows are sorted by their text, which starts with the key: a moved date keeps the order
        for (var row = 0; row < actual.Count; row++)
        {
            var actualCells = actual[row].Split("; ");
            var expectedCells = expected[row].Split("; ");

            if (actualCells.Length != expectedCells.Length)
            {
                return false;
            }

            for (var cell = 0; cell < actualCells.Length; cell++)
            {
                if (actualCells[cell] != expectedCells[cell] && !this.SameDate(actualCells[cell], expectedCells[cell]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool SameDate(string actualCell, string expectedCell)
    {
        var separator = actualCell.IndexOf('=');

        if (separator < 0 || separator != expectedCell.IndexOf('=')
            || actualCell[..separator] != expectedCell[..separator])
        {
            return false;
        }

        var expected = StoreSnapshots.RelatedOffset(expectedCell[(separator + 1)..], this.Recorded);
        var actual = StoreSnapshots.RelatedOffset(actualCell[(separator + 1)..], this.Reference);

        return expected != null && actual != null
               && (actual.Value - expected.Value).Duration() <= this.RecentTolerance;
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
            RecordingHandler.Events.Enqueue($"{type.GetGenericArguments()[0].Name}.{type.GetProperty(nameof(RepositoryEvent<SpinYaff.Types.Models.Tag>.RepositoryEventType))!.GetValue(@event)}");
        }
    }
}
