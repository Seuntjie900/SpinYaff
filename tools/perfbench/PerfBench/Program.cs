// The page benchmark of SpinYaff (tools/perfbench, see README.md):
//
//   PerfBench seed   --db <forum.db> [--users 500 --topics 4000 --mega 2000] -> <forum.db>.manifest.json
//   PerfBench seed   --provider SqlServer|MySql|PostgreSql --cs <connection string> --manifest <file> [...]
//   PerfBench run    --url http://localhost:5100 --label <name> --manifest <file> --password <admin password>
//                    [--requests 200 --warmup 30 --concurrency 8 --concurrent-requests 400 --only Index,Search]
//                    --out <result.json>
//   PerfBench report --out <report.md> <result.json> ...   (the first result is the baseline of the comparison)

using System.Globalization;
using System.Text.Json;

using PerfBench;

var json = new JsonSerializerOptions { WriteIndented = true, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };

if (args.Length == 0)
{
    Console.WriteLine("PerfBench seed|run|report ... (see Program.cs)");
    return 1;
}

var command = args[0];
var named = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
var positional = new List<string>();

for (var i = 1; i < args.Length; i++)
{
    if (args[i].StartsWith("--", StringComparison.Ordinal) && i + 1 < args.Length)
    {
        named[args[i][2..]] = args[++i];
    }
    else
    {
        positional.Add(args[i]);
    }
}

string Arg(string name, string fallback = null) => named.TryGetValue(name, out var value) ? value : fallback;
int IntArg(string name, int fallback) => int.Parse(Arg(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);

try
{
switch (command)
{
    case "seed":
    {
        var provider = Arg("provider", "Sqlite");
        var file = Arg("db");
        var connection = string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase) ? file ?? throw new ArgumentException("--db is needed") : Arg("cs") ?? throw new ArgumentException("--cs is needed");
        var manifestFile = Arg("manifest") ?? (file ?? throw new ArgumentException("--manifest is needed")) + ".manifest.json";
        var options = new SeedOptions
        {
            AdminName = Arg("admin", "admin"),
            Users = IntArg("users", 500),
            Topics = IntArg("topics", 4000),
            MegaTopicPosts = IntArg("mega", 2000)
        };

        using var db = Db.Open(provider, connection);

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var manifest = new Seeder(db, options).Run();

        File.WriteAllText(manifestFile, manifest.ToJson());
        Console.WriteLine(
            $"seeded {manifest.Users} users, {manifest.Forums} forums, {manifest.Topics} topics, {manifest.Messages} posts in {watch.Elapsed.TotalSeconds:F0} s (big forum {manifest.BigForumId}, mega topic {manifest.MegaTopicId}, dates {manifest.DateFormat})");
        return 0;
    }

    case "run":
    {
        var manifest = JsonSerializer.Deserialize<SeedManifest>(File.ReadAllText(Arg("manifest") ?? throw new ArgumentException("--manifest is needed")));
        var options = new RunOptions
        {
            Url = Arg("url", "http://localhost:5100"),
            Label = Arg("label", "run"),
            User = Arg("user", "admin"),
            Password = Arg("password") ?? throw new ArgumentException("--password is needed"),
            Warmup = IntArg("warmup", 30),
            Requests = IntArg("requests", 200),
            Concurrency = IntArg("concurrency", 8),
            ConcurrentRequests = IntArg("concurrent-requests", 400),
            Only = [.. (Arg("only") ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries)]
        };

        var result = await new Runner(options, manifest).RunAsync();
        var output = Arg("out") ?? $"{options.Label}.json";

        File.WriteAllText(output, JsonSerializer.Serialize(result, json));
        Console.WriteLine($"[{options.Label}] EF commands {result.EfCommands}, OrmLite commands {result.OrmLiteCommands}, System.Data.SQLite commands {result.AdoCommands} (hook: {result.OrmLiteHook}) -> {output}");
        return 0;
    }

    case "report":
    {
        var results = positional.Select(f => JsonSerializer.Deserialize<RunResult>(File.ReadAllText(f), json)).ToList();
        var output = Arg("out") ?? "report.md";

        File.WriteAllText(output, Report.Write(results));

        // the SQL of the last request of each page, per run (for the query analysis)
        var folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, "sql");
        Directory.CreateDirectory(folder);

        foreach (var run in results)
        {
            foreach (var page in run.Pages)
            {
                File.WriteAllLines(
                    Path.Combine(folder, $"{run.Label}.{page.Name}.sql.txt"),
                    page.LastRequestSql.Select((c, i) => $"-- #{i + 1} {c.Engine} {c.Ms.ToString("F2", CultureInfo.InvariantCulture)} ms\n{c.Sql}\n"));
            }
        }

        Console.WriteLine($"report -> {output}, sql -> {folder}");
        return 0;
    }

    case "sql":
    {
        // a query on the database, for checks: PerfBench sql --db <file> "select ..."
        // (or --provider SqlServer|MySql|PostgreSql --cs <connection string>; {Name} is a quoted name)
        var provider = Arg("provider", "Sqlite");
        using var db = Db.Open(provider, string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase) ? Arg("db") : Arg("cs"));

        using var query = db.Command(positional[0], null);

        using var reader = query.ExecuteReader();
        Console.WriteLine(string.Join(" | ", Enumerable.Range(0, reader.FieldCount).Select(reader.GetName)));

        while (reader.Read())
        {
            Console.WriteLine(string.Join(" | ", Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetValue(i)?.ToString())));
        }

        return 0;
    }

    default:
        Console.WriteLine($"unknown command {command}");
        return 1;
}
}
catch (Exception x)
{
    // on stdout: the script logs only the output
    Console.WriteLine($"error: {x}");
    return 2;
}
