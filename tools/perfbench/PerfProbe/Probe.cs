// A hosting startup assembly for the page benchmark (tools/perfbench): counts the SQL commands of each request,
// for EF Core (DiagnosticListener "Microsoft.EntityFrameworkCore") and for ServiceStack OrmLite
// (OrmLiteConfig.BeforeExecFilter / AfterExecFilter, set by reflection), and serves the counts at /__probe/*.
//
// Enabled with the environment variable ASPNETCORE_HOSTINGSTARTUPASSEMBLIES=PerfProbe; the dll is copied next to the
// forum's dll. Not meant for production: the endpoints are open.

using System.Collections.Concurrent;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

[assembly: HostingStartup(typeof(PerfProbe.ProbeHostingStartup))]

namespace PerfProbe;

/// <summary>
/// Adds the probe middleware in front of the forum's pipeline and hooks the data engines.
/// </summary>
public sealed class ProbeHostingStartup : IHostingStartup
{
    public void Configure(IWebHostBuilder builder)
    {
        Probe.HookEntityFramework();
        Probe.HookSystemDataSqlite();
        Probe.HookOrmLite();

        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, ProbeStartupFilter>());
    }
}

internal sealed class ProbeStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.Use(Probe.InvokeAsync);
            next(app);
        };
    }
}

/// <summary>
/// The SQL commands of one request.
/// </summary>
internal sealed class RequestProbe
{
    public string Key;

    public int Queries;

    public int Pragmas;

    public long DbTicks;

    public readonly ConcurrentQueue<CommandInfo> Commands = new();

    public readonly ConcurrentDictionary<IDbCommand, (long Start, CommandInfo Info)> Started = new();
}

/// <summary>
/// An executed command (OrmLite: the time until the command is disposed, EF: the time of the execution).
/// </summary>
internal sealed class CommandInfo
{
    public string Engine;

    public string Sql;

    public double Ms;
}

/// <summary>
/// The totals of a page (all requests with the same key).
/// </summary>
internal sealed class PageStats
{
    public long Requests;

    public long Queries;

    public long Pragmas;

    public long MinQueries = long.MaxValue;

    public long MaxQueries;

    public long DbTicks;

    public long ElapsedTicks;

    public List<CommandInfo> LastCommands = [];

    public readonly Lock Gate = new();
}

internal static class Probe
{
    private static readonly AsyncLocal<RequestProbe> Current = new();

    private static readonly ConcurrentDictionary<string, PageStats> Pages = new();

    private static long efCommands;

    private static long ormLiteCommands;

    private static long backgroundCommands;

    private static string ormLiteHook = "not found";

    private static string adoHook = "not found";

    private static bool adoHooked;

    private static long adoCommands;

    /// <summary>
    /// Subscribes to the EF Core diagnostic events of executed commands.
    /// </summary>
    public static void HookEntityFramework()
    {
        DiagnosticListener.AllListeners.Subscribe(new ListenerObserver());
    }

    /// <summary>
    /// Sets the before / after filters of OrmLite (if the forum has OrmLite), keeping filters that are already set.
    /// </summary>
    public static void HookOrmLite()
    {
        var config = Type.GetType("ServiceStack.OrmLite.OrmLiteConfig, ServiceStack.OrmLite", throwOnError: false);

        if (config is null)
        {
            ormLiteHook = "ServiceStack.OrmLite not loaded";
            return;
        }

        var before = config.GetProperty("BeforeExecFilter", BindingFlags.Public | BindingFlags.Static);
        var after = config.GetProperty("AfterExecFilter", BindingFlags.Public | BindingFlags.Static);

        if (before is null || after is null)
        {
            ormLiteHook = "OrmLiteConfig has no exec filters";
            return;
        }

        var oldBefore = before.GetValue(null) as Action<IDbCommand>;
        var oldAfter = after.GetValue(null) as Action<IDbCommand>;

        before.SetValue(
            null,
            (Action<IDbCommand>)(cmd =>
            {
                oldBefore?.Invoke(cmd);

                // counted here: the after filter runs when OrmLite disposes the command (not on every path)
                var probe = Current.Value;
                Interlocked.Increment(ref ormLiteCommands);
                // with the ADO hook of System.Data.SQLite the commands are recorded there (OrmLite does not call the
                // filters on all paths, e.g. not for Exists)
                var info = adoHooked ? null : Record(probe, "OrmLite", cmd.CommandText, 0);

                if (info != null)
                {
                    probe.Started.TryAdd(cmd, (Stopwatch.GetTimestamp(), info));
                }
            }));

        after.SetValue(
            null,
            (Action<IDbCommand>)(cmd =>
            {
                oldAfter?.Invoke(cmd);

                var probe = Current.Value;
                var elapsed = 0L;

                if (probe != null && probe.Started.TryRemove(cmd, out var started))
                {
                    elapsed = Stopwatch.GetTimestamp() - started.Start;
                    started.Info.Ms = elapsed * 1000.0 / Stopwatch.Frequency;
                }

                // the time until the command is disposed (the reader is read): not the same as the EF duration
                if (probe != null)
                {
                    Interlocked.Add(ref probe.DbTicks, elapsed);
                }
            }));

        ormLiteHook = "hooked";
    }

    /// <summary>
    /// Counts the commands of System.Data.SQLite (the SQLite driver of OrmLite): every Execute* opens a data reader,
    /// reported by the static SQLiteConnection.Changed event (NewDataReader).
    /// </summary>
    public static void HookSystemDataSqlite()
    {
        var connection = Type.GetType("System.Data.SQLite.SQLiteConnection, System.Data.SQLite", throwOnError: false);

        if (connection is null)
        {
            adoHook = "System.Data.SQLite not loaded";
            return;
        }

        var changed = connection.GetEvent("Changed", BindingFlags.Public | BindingFlags.Static);
        var handler = Delegate.CreateDelegate(
            changed!.EventHandlerType!,
            typeof(Probe).GetMethod(nameof(OnSqliteChanged), BindingFlags.NonPublic | BindingFlags.Static)!);

        changed.AddEventHandler(null, handler);
        adoHooked = true;
        adoHook = "hooked";
    }

    private static readonly ConcurrentDictionary<string, long> AdoEvents = new();

    private static Func<object, object> eventTypeOf;

    private static Func<object, object> commandOf;

    /// <summary>
    /// Reads a public field or property (ConnectionEventArgs has fields).
    /// </summary>
    private static Func<object, object> Member(Type type, string name)
    {
        var field = type.GetField(name);

        if (field != null)
        {
            return field.GetValue;
        }

        var property = type.GetProperty(name);

        return property != null ? property.GetValue : _ => null;
    }

    private static void OnSqliteChanged(object sender, EventArgs e)
    {
        eventTypeOf ??= Member(e.GetType(), "EventType");

        var eventType = eventTypeOf(e)?.ToString() ?? "?";
        AdoEvents.AddOrUpdate(eventType, 1, (_, n) => n + 1);

        if (eventType != "NewDataReader")
        {
            return;
        }

        commandOf ??= Member(e.GetType(), "Command");

        var command = commandOf(e) as IDbCommand;

        Interlocked.Increment(ref adoCommands);
        Record(Current.Value, "OrmLite/ADO", command?.CommandText ?? string.Empty, 0);
    }

    private static CommandInfo Record(RequestProbe probe, string engine, string sql, long elapsedTicks)
    {
        if (probe is null)
        {
            Interlocked.Increment(ref backgroundCommands);
            return null;
        }

        // the PRAGMAs OrmLite runs on every opened connection are counted apart from the queries
        if (sql.TrimStart().StartsWith("PRAGMA", StringComparison.OrdinalIgnoreCase))
        {
            Interlocked.Increment(ref probe.Pragmas);
        }
        else
        {
            Interlocked.Increment(ref probe.Queries);
        }
        Interlocked.Add(ref probe.DbTicks, elapsedTicks);
        var info = new CommandInfo { Engine = engine, Sql = sql, Ms = elapsedTicks * 1000.0 / Stopwatch.Frequency };
        probe.Commands.Enqueue(info);

        return info;
    }

    public static async Task InvokeAsync(HttpContext context, Func<Task> next)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (path.StartsWith("/__probe/", StringComparison.OrdinalIgnoreCase))
        {
            await ServeAsync(context, path);
            return;
        }

        var key = context.Request.Headers["X-Probe-Key"].ToString();

        if (string.IsNullOrEmpty(key))
        {
            key = path;
        }

        var probe = new RequestProbe { Key = key };
        Current.Value = probe;

        var start = Stopwatch.GetTimestamp();

        try
        {
            await next();
        }
        finally
        {
            var elapsed = Stopwatch.GetTimestamp() - start;
            Current.Value = null;

            var stats = Pages.GetOrAdd(key, _ => new PageStats());

            lock (stats.Gate)
            {
                stats.Requests++;
                stats.Queries += probe.Queries;
                stats.Pragmas += probe.Pragmas;
                stats.MinQueries = Math.Min(stats.MinQueries, probe.Queries);
                stats.MaxQueries = Math.Max(stats.MaxQueries, probe.Queries);
                stats.DbTicks += probe.DbTicks;
                stats.ElapsedTicks += elapsed;
                stats.LastCommands = [.. probe.Commands];
            }
        }
    }

    private static async Task ServeAsync(HttpContext context, string path)
    {
        object result;

        switch (path.ToLowerInvariant())
        {
            case "/__probe/reset":
                Pages.Clear();
                result = new { reset = true };
                break;

            case "/__probe/gc":
                // a full collection before an allocation / memory measurement
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                result = Memory();
                break;

            case "/__probe/stats":
                result = new
                {
                    memory = Memory(),
                    efCommands = Interlocked.Read(ref efCommands),
                    ormLiteCommands = Interlocked.Read(ref ormLiteCommands),
                    backgroundCommands = Interlocked.Read(ref backgroundCommands),
                    ormLiteHook,
                    adoHook,
                    adoCommands = Interlocked.Read(ref adoCommands),
                    adoEvents = AdoEvents,
                    connectionOpens = Interlocked.Read(ref connectionOpens),
                    busyChecks = Interlocked.Read(ref busyChecks),
                    busyTimeoutValues = BusyTimeoutValues,
                    pages = Pages.ToDictionary(
                        p => p.Key,
                        p =>
                        {
                            lock (p.Value.Gate)
                            {
                                var s = p.Value;
                                return new
                                {
                                    requests = s.Requests,
                                    queries = s.Queries,
                                    pragmas = s.Pragmas,
                                    minQueries = s.Requests == 0 ? 0 : s.MinQueries,
                                    maxQueries = s.MaxQueries,
                                    dbMs = s.DbTicks * 1000.0 / Stopwatch.Frequency,
                                    elapsedMs = s.ElapsedTicks * 1000.0 / Stopwatch.Frequency
                                };
                            }
                        })
                };
                break;

            case "/__probe/sql":
                var key = context.Request.Query["key"].ToString();
                result = Pages.TryGetValue(key, out var page)
                             ? page.LastCommands.Select(c => new { engine = c.Engine, ms = c.Ms, sql = c.Sql }).ToList()
                             : null;
                break;

            default:
                context.Response.StatusCode = 404;
                return;
        }

        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(result));
    }

    private static object Memory()
    {
        using var process = Process.GetCurrentProcess();

        return new
        {
            allocatedBytes = GC.GetTotalAllocatedBytes(true),
            gen0 = GC.CollectionCount(0),
            gen1 = GC.CollectionCount(1),
            gen2 = GC.CollectionCount(2),
            heapBytes = GC.GetTotalMemory(false),
            workingSetBytes = process.WorkingSet64,
            cpuMs = process.TotalProcessorTime.TotalMilliseconds
        };
    }

    /// <summary>
    /// Subscribes to the EF Core listener when it is created.
    /// </summary>
    /// <summary>
    /// An experiment, off by default: PERFPROBE_SQLITE_BUSY_TIMEOUT=5000 runs <c>PRAGMA busy_timeout=5000</c> on every
    /// connection EF opens (what OrmLite did), to see what SQLite's busy handler changes against the 150 ms retry
    /// loop of Microsoft.Data.Sqlite. Not counted as a query.
    /// </summary>
    internal static readonly string BusyTimeout =
        int.TryParse(Environment.GetEnvironmentVariable("PERFPROBE_SQLITE_BUSY_TIMEOUT"), out var ms) ? ms.ToString(System.Globalization.CultureInfo.InvariantCulture) : null;

    /// <summary>
    /// A check, off by default: PERFPROBE_CHECK_BUSY=1 counts the connections EF opens and reads
    /// <c>PRAGMA busy_timeout</c> on the first command after each open (the value the forum's own interceptor set).
    /// The read is not counted as a query.
    /// </summary>
    internal static readonly bool CheckBusy = Environment.GetEnvironmentVariable("PERFPROBE_CHECK_BUSY") == "1";

    internal static long connectionOpens;

    internal static long busyChecks;

    internal static readonly ConcurrentDictionary<string, long> BusyTimeoutValues = new();

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DbConnection, object> JustOpened = new();

    private sealed class ListenerObserver : IObserver<DiagnosticListener>
    {
        public void OnNext(DiagnosticListener value)
        {
            if (value.Name == "Microsoft.EntityFrameworkCore")
            {
                value.Subscribe(
                    new EventObserver(),
                    name => name.EndsWith(".CommandExecuted", StringComparison.Ordinal)
                            || name.EndsWith(".CommandError", StringComparison.Ordinal)
                            || ((BusyTimeout is not null || CheckBusy) && name.EndsWith(".ConnectionOpened", StringComparison.Ordinal)));
            }
        }

        public void OnError(Exception error)
        {
        }

        public void OnCompleted()
        {
        }
    }

    /// <summary>
    /// Records the executed commands of EF Core (CommandExecutedEventData / CommandErrorEventData).
    /// </summary>
    private sealed class EventObserver : IObserver<KeyValuePair<string, object>>
    {
        private static readonly ConcurrentDictionary<Type, (PropertyInfo Command, PropertyInfo Duration)> Properties = new();

        public void OnNext(KeyValuePair<string, object> value)
        {
            if (value.Value is null)
            {
                return;
            }

            if (value.Key.EndsWith(".ConnectionOpened", StringComparison.Ordinal))
            {
                if (CheckBusy && value.Value.GetType().GetProperty("Connection")?.GetValue(value.Value) is DbConnection opened)
                {
                    Interlocked.Increment(ref connectionOpens);
                    JustOpened.AddOrUpdate(opened, null);
                }

                if (BusyTimeout is null)
                {
                    return;
                }

                if (value.Value.GetType().GetProperty("Connection")?.GetValue(value.Value) is DbConnection connection
                    && connection.GetType().Name == "SqliteConnection")
                {
                    using var pragma = connection.CreateCommand();
                    pragma.CommandText = $"PRAGMA busy_timeout={BusyTimeout};";
                    pragma.ExecuteNonQuery();
                }

                return;
            }

            var (commandProperty, durationProperty) = Properties.GetOrAdd(
                value.Value.GetType(),
                t => (t.GetProperty("Command"), t.GetProperty("Duration")));

            var command = commandProperty?.GetValue(value.Value) as DbCommand;
            var duration = durationProperty?.GetValue(value.Value) is TimeSpan d ? d : TimeSpan.Zero;

            if (CheckBusy && command?.Connection is { } used && JustOpened.Remove(used))
            {
                string timeout;

                try
                {
                    using var read = used.CreateCommand();
                    read.CommandText = "PRAGMA busy_timeout;";
                    timeout = Convert.ToString(read.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
                }
                catch (Exception e)
                {
                    timeout = "error: " + e.GetType().Name;
                }

                Interlocked.Increment(ref busyChecks);
                BusyTimeoutValues.AddOrUpdate(timeout, 1, (_, n) => n + 1);
            }

            Interlocked.Increment(ref efCommands);
            Record(
                Current.Value,
                "EF",
                command?.CommandText ?? string.Empty,
                (long)(duration.TotalSeconds * Stopwatch.Frequency));
        }

        public void OnError(Exception error)
        {
        }

        public void OnCompleted()
        {
        }
    }
}

