namespace PerfBench;

using System.Globalization;
using System.Text;

/// <summary>
/// The markdown tables of the results: one row per page and run, the first run is the baseline of the ratios.
/// </summary>
internal static class Report
{
    public static string Write(List<RunResult> rounds)
    {
        // several rounds of a run (same label): per page the round with the lowest median (the least disturbed one)
        var runs = rounds.GroupBy(r => r.Label).Select(g => Merge(g.ToList())).ToList();

        var text = new StringBuilder();

        text.AppendLine($"Rounds per run: {string.Join(", ", rounds.GroupBy(r => r.Label).Select(g => $"{g.Key} {g.Count()}"))}; per page the round with the lowest median.");
        var baseline = runs[0];

        text.AppendLine($"Baseline of the ratios: **{baseline.Label}**.");
        text.AppendLine();
        text.AppendLine("| Run | SQL commands: EF / OrmLite filter / System.Data.SQLite | Working set |");
        text.AppendLine("|---|---|---|");

        foreach (var run in runs)
        {
            text.AppendLine($"| {run.Label} | {run.EfCommands} / {run.OrmLiteCommands} / {run.AdoCommands} | {F(run.WorkingSetMb, 0)} MB |");
        }

        text.AppendLine();
        text.AppendLine("| Page | Run | Median ms | p95 ms | Median vs base | req/s (seq) | req/s (concurrent) | Conc. p95 ms | SQL / request | SQL ms / server ms | CPU ms / request | HTML KB |");
        text.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");

        foreach (var page in baseline.Pages)
        {
            foreach (var run in runs)
            {
                var result = run.Pages.FirstOrDefault(p => p.Name == page.Name);

                if (result is null)
                {
                    continue;
                }

                var ratio = run == baseline ? "" : $"{result.Sequential.Median / page.Sequential.Median:F2}x";
                var queries = result.MinQueries == result.MaxQueries
                                  ? F(result.QueriesPerRequest, 0)
                                  : $"{F(result.QueriesPerRequest, 1)} ({result.MinQueries}-{result.MaxQueries})";

                if (result.PragmasPerRequest > 0)
                {
                    queries += $" (+{F(result.PragmasPerRequest, 0)} PRAGMA)";
                }

                text.AppendLine(
                    $"| {(run == baseline ? page.Name : "")} | {run.Label} | {F(result.Sequential.Median, 1)} | {F(result.Sequential.P95, 1)} | {ratio} | {F(result.Sequential.RequestsPerSecond, 0)} | {F(result.Concurrent.RequestsPerSecond, 0)} | {F(result.Concurrent.P95, 1)} | {queries} | {Sql(run, result.DbMsPerRequest)} / {F(result.ServerMsPerRequest, 1)} | {F(result.CpuMsPerRequest, 1)} | {F(result.Bytes / 1024.0, 0)} |");
            }
        }

        // the first request of each page after the start: what a single visit (or a Lighthouse audit) of a page
        // that nobody opened yet costs
        text.AppendLine();
        text.AppendLine("First request of each page since the start (round 1):");
        text.AppendLine();
        text.AppendLine("| Page | Run | First request ms | Server ms | SQL ms | SQL commands | CPU ms | Warm median ms |");
        text.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|");

        var firstRounds = rounds.GroupBy(r => r.Label).Select(g => g.First()).ToList();

        foreach (var page in baseline.Pages)
        {
            foreach (var run in firstRounds)
            {
                var result = run.Pages.FirstOrDefault(p => p.Name == page.Name);
                var warm = runs.First(r => r.Label == run.Label).Pages.FirstOrDefault(p => p.Name == page.Name);

                if (result is null || result.FirstMs <= 0)
                {
                    continue;
                }

                text.AppendLine(
                    $"| {(run.Label == baseline.Label ? page.Name : "")} | {run.Label} | {F(result.FirstMs, 1)} | {F(result.FirstServerMs, 1)} | {Sql(run, result.FirstDbMs)} | {result.FirstQueries} | {F(result.FirstCpuMs, 1)} | {F(warm?.Sequential.Median ?? double.NaN, 1)} |");
            }
        }

        return text.ToString();
    }

    private static RunResult Merge(List<RunResult> rounds)
    {
        var first = rounds[0];

        return new RunResult
        {
            Label = first.Label,
            Url = first.Url,
            Started = rounds.Min(r => r.Started),
            Finished = rounds.Max(r => r.Finished),
            EfCommands = rounds.Sum(r => r.EfCommands),
            OrmLiteCommands = rounds.Sum(r => r.OrmLiteCommands),
            AdoCommands = rounds.Sum(r => r.AdoCommands),
            OrmLiteHook = first.OrmLiteHook,
            WorkingSetMb = rounds.Max(r => r.WorkingSetMb),
            Pages = first.Pages
                .Select(p => rounds.SelectMany(r => r.Pages).Where(x => x.Name == p.Name).OrderBy(x => x.Sequential.Median).First())
                .ToList()
        };
    }

    // the SQL time comes from EF's events; the OrmLite hooks count the commands but don't time them
    private static string Sql(RunResult run, double ms) => run.EfCommands > 0 ? F(ms, 1) : "n/a";

    private static string F(double value, int digits) => double.IsNaN(value) ? "n/a" : value.ToString($"F{digits}", CultureInfo.InvariantCulture);
}
