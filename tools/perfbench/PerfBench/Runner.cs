namespace PerfBench;

using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

/// <summary>
/// Runs the pages of a running forum (with the PerfProbe startup assembly): warm-up, sequential requests,
/// concurrent requests; per page the latency, requests/s, SQL commands, allocated bytes and CPU time per request.
/// </summary>
internal sealed partial class Runner
{
    private readonly RunOptions options;

    private readonly SeedManifest manifest;

    public Runner(RunOptions options, SeedManifest manifest)
    {
        this.options = options;
        this.manifest = manifest;
    }

    public async Task<RunResult> RunAsync()
    {
        var result = new RunResult { Label = this.options.Label, Url = this.options.Url, Started = DateTime.UtcNow };

        using var anonymous = CreateClient(this.options.Url, out _);
        using var signedIn = CreateClient(this.options.Url, out var signedInCookies);

        // the first page starts the background tasks (search index): wait until the forum is idle
        await GetAsync(anonymous, "/");
        await this.WaitIdleAsync(anonymous);

        await this.SignInAsync(signedIn, signedInCookies);

        var pages = await this.PagesAsync(anonymous, signedIn);

        foreach (var page in pages.Where(p => this.options.Only.Count == 0 || this.options.Only.Contains(p.Name)))
        {
            var client = page.SignedIn ? signedIn : anonymous;

            Console.WriteLine($"[{this.options.Label}] {page.Name}: {page.Path}");

            result.Pages.Add(await this.MeasureAsync(client, page));
        }

        var stats = await GetJsonAsync(anonymous, "/__probe/stats");
        result.EfCommands = stats["efCommands"]!.GetValue<long>();
        result.OrmLiteCommands = stats["ormLiteCommands"]!.GetValue<long>();
        result.OrmLiteHook = stats["ormLiteHook"]!.GetValue<string>();
        result.AdoCommands = stats["adoCommands"]?.GetValue<long>() ?? 0;
        result.WorkingSetMb = stats["memory"]!["workingSetBytes"]!.GetValue<long>() / 1024.0 / 1024.0;

        // PERFPROBE_CHECK_BUSY=1: the connections EF opened and the busy_timeout their first command saw
        if (stats["connectionOpens"]?.GetValue<long>() is > 0 and var opens)
        {
            result.BusyCheck = $"connections opened {opens}, checked {stats["busyChecks"]}, busy_timeout values {stats["busyTimeoutValues"]?.ToJsonString()}";
            Console.WriteLine($"[{this.options.Label}] {result.BusyCheck}");
        }
        result.Finished = DateTime.UtcNow;

        return result;
    }

    private async Task<List<PageDef>> PagesAsync(HttpClient anonymous, HttpClient signedIn)
    {
        // the links of the forum's own pages give the exact urls (the routes changed between versions)
        var bigForumPath = await this.FindLinkAsync(anonymous, "/", $@"/forum/{this.manifest.BigForumId}/[^""/?#]+", $"forum {this.manifest.BigForumId}");
        var megaTopicPath = await this.FindLinkAsync(anonymous, bigForumPath, $@"/topic/{this.manifest.MegaTopicId}/[^""/?#]+", $"topic {this.manifest.MegaTopicId}", alsoPages: 3, fallback: $"/topic/{this.manifest.MegaTopicId}/the-mega-topic-with-many-posts");

        // the search results come from the search api (the search page loads them with a script), with the
        // antiforgery token of the search page
        // the report form of a post (the topic page links it for a signed-in user)
        var reportPostPath = await this.FindLinkAsync(signedIn, megaTopicPath, @"/ReportPost/\d+", "a report link", fallback: "/ReportPost/1");

        const string searchBody = """{"ForumId":0,"TopicId":0,"PageSize":20,"Page":0,"SearchTerm":"performance","SearchType":0}""";

        // the topic page: page 1, a middle page and the last page (20 posts a page)
        return
        [
            new PageDef("Index", "/", false),
            new PageDef("TopicList", bigForumPath, false),
            new PageDef("TopicList_p10", PagePath(bigForumPath, 10), false),
            new PageDef("Topic_p1", megaTopicPath, false),
            new PageDef("Topic_p50", PagePath(megaTopicPath, 50), false),
            new PageDef("Topic_p100", PagePath(megaTopicPath, 100), false),

            new PageDef("SearchPage", "/Search", false),
            new PageDef("SearchResults", "/api/Search/GetSearchResults", false, searchBody, "/Search"),
            new PageDef("Index_signedin", "/", true),
            new PageDef("TopicList_signedin", bigForumPath, true),
            new PageDef("Topic_p1_signedin", megaTopicPath, true),
            new PageDef("ActiveTopics_signedin", "/MyTopics", true),
            new PageDef("Members_signedin", "/members", true),
            new PageDef("UserProfile_signedin", "/user/27/member0025", true),
            new PageDef("MyAccount_signedin", "/MyAccount", true),
            new PageDef("SearchResults_signedin", "/api/Search/GetSearchResults", true, searchBody, "/Search"),

            // pages that were slow in the Lighthouse reports (the admin is the host admin)
            new PageDef("ReportPost_signedin", reportPostPath, true),
            new PageDef("Admin_SpamWords", "/Admin/SpamWords", true),
            new PageDef("Admin_Groups", "/Admin/Groups", true),
            new PageDef("Admin_Ranks", "/Admin/Ranks", true),
            new PageDef("Admin_Languages", "/Admin/Languages", true),
            new PageDef("Admin_HostSettings", "/Admin/HostSettings", true),
            new PageDef("Admin_RestartApp", "/Admin/RestartApp", true)
        ];
    }

    private static string PagePath(string forumPath, int page)
    {
        // /Topics/{f}/{name}/{p}: the page is the last segment
        var match = Regex.Match(forumPath, @"^(.*/\d+/[^/?]+)(/\d+)?$");

        return match.Success ? $"{match.Groups[1].Value}/{page}" : $"{forumPath}?p={page}";
    }

    private async Task<string> FindLinkAsync(HttpClient client, string path, string pattern, string what, int alsoPages = 0, string fallback = null)
    {
        for (var p = 0; p <= alsoPages; p++)
        {
            var html = await GetAsync(client, p == 0 ? path : PagePath(path, p + 1));

            foreach (Match match in Regex.Matches(html, $@"href=""({pattern})"""))
            {
                var href = WebUtility.HtmlDecode(match.Groups[1].Value);

                if (!href.Contains("PostTopic", StringComparison.OrdinalIgnoreCase)
                    && !href.Contains("PostMessage", StringComparison.OrdinalIgnoreCase)
                    && !href.Contains("rss", StringComparison.OrdinalIgnoreCase)
                    && !href.Contains("#", StringComparison.Ordinal))
                {
                    return href;
                }
            }
        }

        if (fallback is not null)
        {
            return fallback;
        }

        throw new InvalidOperationException($"No link to {what} on {path}.");
    }

    private async Task<PageResult> MeasureAsync(HttpClient client, PageDef page)
    {
        var result = new PageResult { Name = page.Name, Path = page.Path, SignedIn = page.SignedIn };

        string token = null;

        if (page.TokenPage is not null)
        {
            var input = AntiForgery().Match(await GetAsync(client, page.TokenPage));
            token = input.Success ? WebUtility.HtmlDecode(InputValue().Match(input.Value).Groups[1].Value) : null;
        }

        // the first request of the page since the start (cold: JIT of its page model and view, first use of its
        // caches and language texts), with its server time, SQL time and CPU time
        await GetJsonAsync(client, "/__probe/reset");
        var cold = (await GetJsonAsync(client, "/__probe/stats"))!;
        var coldStart = Stopwatch.GetTimestamp();
        await RequestAsync(client, page, token);
        result.FirstMs = Stopwatch.GetElapsedTime(coldStart).TotalMilliseconds;
        var coldAfter = (await GetJsonAsync(client, "/__probe/stats"))!;
        result.FirstCpuMs = coldAfter["memory"]!["cpuMs"]!.GetValue<double>() - cold["memory"]!["cpuMs"]!.GetValue<double>();

        if (coldAfter["pages"]?[page.Name] is { } first)
        {
            result.FirstQueries = first["queries"]!.GetValue<long>();
            result.FirstDbMs = first["dbMs"]!.GetValue<double>();
            result.FirstServerMs = first["elapsedMs"]!.GetValue<double>();
        }

        // warm-up
        for (var i = 0; i < this.options.Warmup; i++)
        {
            var (status, length, finalPath, text) = await RequestAsync(client, page, token);

            result.Status = status;
            result.Bytes = length;
            result.FinalPath = finalPath;
            result.Sample = text.Length > 300 ? text[..300] : text;
        }

        if (result.Status != 200)
        {
            Console.WriteLine($"  warning: status {result.Status}");
        }

        if (page.Body is null && result.FinalPath != page.Path)
        {
            Console.WriteLine($"  warning: redirected to {result.FinalPath}");
        }

        // sequential: latency, allocations, CPU, SQL commands
        await GetJsonAsync(client, "/__probe/reset");
        var before = (await GetJsonAsync(client, "/__probe/gc"))!;

        var times = new List<double>(this.options.Requests);
        var watch = Stopwatch.StartNew();

        for (var i = 0; i < this.options.Requests; i++)
        {
            var start = Stopwatch.GetTimestamp();
            await RequestAsync(client, page, token);
            times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }

        watch.Stop();

        var after = (await GetJsonAsync(client, "/__probe/stats"))!;
        var memory = after["memory"]!;
        var probe = after["pages"]![page.Name];

        result.Sequential = Summary.Of(times, watch.Elapsed.TotalSeconds);
        result.AllocatedKbPerRequest = (memory["allocatedBytes"]!.GetValue<long>() - before["allocatedBytes"]!.GetValue<long>()) / 1024.0 / this.options.Requests;

        // GC.GetTotalAllocatedBytes went back a few times (seen on .NET 10): no value then
        if (result.AllocatedKbPerRequest < 0)
        {
            result.AllocatedKbPerRequest = double.NaN;
        }
        result.CpuMsPerRequest = (memory["cpuMs"]!.GetValue<double>() - before["cpuMs"]!.GetValue<double>()) / this.options.Requests;
        result.Gen2 = memory["gen2"]!.GetValue<int>() - before["gen2"]!.GetValue<int>();

        if (probe != null)
        {
            var requests = probe["requests"]!.GetValue<long>();
            result.QueriesPerRequest = (double)probe["queries"]!.GetValue<long>() / requests;
            result.PragmasPerRequest = (double)(probe["pragmas"]?.GetValue<long>() ?? 0) / requests;
            result.MinQueries = probe["minQueries"]!.GetValue<long>();
            result.MaxQueries = probe["maxQueries"]!.GetValue<long>();
            result.DbMsPerRequest = probe["dbMs"]!.GetValue<double>() / requests;
            result.ServerMsPerRequest = probe["elapsedMs"]!.GetValue<double>() / requests;
        }

        var sql = await GetJsonAsync(client, $"/__probe/sql?key={Uri.EscapeDataString(page.Name)}");

        if (sql is JsonArray commands)
        {
            result.LastRequestSql = commands
                .Select(c => new SqlCommandInfo(c!["engine"]!.GetValue<string>(), c["ms"]!.GetValue<double>(), c["sql"]!.GetValue<string>()))
                .ToList();
        }

        // concurrent: throughput
        var concurrentTimes = new List<double>(this.options.ConcurrentRequests);
        var next = 0;
        var gate = new Lock();

        watch.Restart();

        await Task.WhenAll(Enumerable.Range(0, this.options.Concurrency).Select(async _ =>
        {
            while (Interlocked.Increment(ref next) <= this.options.ConcurrentRequests)
            {
                var start = Stopwatch.GetTimestamp();
                await RequestAsync(client, page, token);
                var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

                lock (gate)
                {
                    concurrentTimes.Add(elapsed);
                }
            }
        }));

        watch.Stop();

        result.Concurrent = Summary.Of(concurrentTimes, watch.Elapsed.TotalSeconds);

        Console.WriteLine(
            $"  seq median {result.Sequential.Median:F1} ms p95 {result.Sequential.P95:F1} ms | conc{this.options.Concurrency} {result.Concurrent.RequestsPerSecond:F0} req/s | {result.QueriesPerRequest:F1} queries | {result.AllocatedKbPerRequest:F0} KB | {result.CpuMsPerRequest:F1} ms CPU | {result.Bytes} bytes");

        return result;
    }

    private static async Task<(int Status, long Length, string FinalPath, string Text)> RequestAsync(HttpClient client, PageDef page, string token)
    {
        using var request = new HttpRequestMessage(page.Body is null ? HttpMethod.Get : HttpMethod.Post, page.Path);
        request.Headers.Add("X-Probe-Key", page.Name);

        if (page.Body is not null)
        {
            request.Content = new StringContent(page.Body, System.Text.Encoding.UTF8, "application/json");
            request.Headers.Add("RequestVerificationToken", token);
        }

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);
        var body = await response.Content.ReadAsByteArrayAsync();

        return ((int)response.StatusCode, body.LongLength, response.RequestMessage?.RequestUri?.PathAndQuery, System.Text.Encoding.UTF8.GetString(body));
    }

    private async Task SignInAsync(HttpClient client, CookieContainer cookies)
    {
        var login = await GetAsync(client, "/Account/Login");
        var input = AntiForgery().Match(login);
        var token = input.Success ? InputValue().Match(input.Value) : Match.Empty;

        if (!token.Success)
        {
            File.WriteAllText("login-page.html", login);
            throw new InvalidOperationException("No antiforgery token on the login page (see login-page.html).");
        }

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.UserName"] = this.options.User,
            ["Input.Password"] = this.options.Password,
            ["Input.RememberMe"] = "false",
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value)
        });

        using var response = await client.PostAsync("/Account/Login", form);

        if (cookies.GetAllCookies().All(c => !c.Name.Contains("Identity", StringComparison.OrdinalIgnoreCase) && !c.Name.Contains("Auth", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Sign-in failed ({(int)response.StatusCode}): no auth cookie ({string.Join(", ", cookies.GetAllCookies().Select(c => c.Name))}).");
        }
    }

    [GeneratedRegex(@"<input[^>]*__RequestVerificationToken[^>]*>")]
    private static partial Regex AntiForgery();

    [GeneratedRegex(@"value=""([^""]+)""")]
    private static partial Regex InputValue();

    private async Task WaitIdleAsync(HttpClient client)
    {
        // idle: less than 2% of one core in the last 3 s, at least 10 s after the start
        var watch = Stopwatch.StartNew();
        var last = (await GetJsonAsync(client, "/__probe/stats"))!["memory"]!["cpuMs"]!.GetValue<double>();

        while (watch.Elapsed < TimeSpan.FromMinutes(10))
        {
            await Task.Delay(3000);

            var cpu = (await GetJsonAsync(client, "/__probe/stats"))!["memory"]!["cpuMs"]!.GetValue<double>();

            if (cpu - last < 60 && watch.Elapsed > TimeSpan.FromSeconds(10))
            {
                Console.WriteLine($"[{this.options.Label}] idle after {watch.Elapsed.TotalSeconds:F0} s");
                return;
            }

            last = cpu;
        }
    }

    private static HttpClient CreateClient(string url, out CookieContainer cookies)
    {
        cookies = new CookieContainer();

        var handler = new SocketsHttpHandler
        {
            CookieContainer = cookies,
            UseCookies = true,
            AllowAutoRedirect = true,
            MaxConnectionsPerServer = 64,
            PooledConnectionLifetime = TimeSpan.FromMinutes(30)
        };

        var client = new HttpClient(handler) { BaseAddress = new Uri(url), Timeout = TimeSpan.FromMinutes(5) };

        // a browser: the forum answers requests without a user agent with an empty page
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

        return client;
    }

    private static async Task<string> GetAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return await response.Content.ReadAsStringAsync();
    }

    private static async Task<JsonNode> GetJsonAsync(HttpClient client, string path)
    {
        return JsonNode.Parse(await GetAsync(client, path));
    }
}

/// <summary>
/// A page: a GET of the path, or a POST of the JSON body with the antiforgery token of the token page.
/// </summary>
internal sealed record PageDef(string Name, string Path, bool SignedIn, string Body = null, string TokenPage = null);

internal sealed record SqlCommandInfo(string Engine, double Ms, string Sql);

internal sealed class RunOptions
{
    public string Url { get; set; } = "http://localhost:5100";

    public string Label { get; set; } = "run";

    public string User { get; set; } = "admin";

    public string Password { get; set; }

    public int Warmup { get; set; } = 30;

    public int Requests { get; set; } = 200;

    public int Concurrency { get; set; } = 8;

    public int ConcurrentRequests { get; set; } = 400;

    public HashSet<string> Only { get; set; } = [];
}

internal sealed class RunResult
{
    public string Label { get; set; }

    public string Url { get; set; }

    public DateTime Started { get; set; }

    public DateTime Finished { get; set; }

    public long EfCommands { get; set; }

    public long OrmLiteCommands { get; set; }

    public string OrmLiteHook { get; set; }

    public long AdoCommands { get; set; }

    public double WorkingSetMb { get; set; }

    public string BusyCheck { get; set; }

    public List<PageResult> Pages { get; set; } = [];
}

internal sealed class PageResult
{
    public string Name { get; set; }

    public string Path { get; set; }

    public bool SignedIn { get; set; }

    public int Status { get; set; }

    public long Bytes { get; set; }

    public string FinalPath { get; set; }

    public string Sample { get; set; }

    public Summary Sequential { get; set; }

    public Summary Concurrent { get; set; }

    public double QueriesPerRequest { get; set; }

    public double PragmasPerRequest { get; set; }

    public long MinQueries { get; set; }

    public long MaxQueries { get; set; }

    public double DbMsPerRequest { get; set; }

    public double ServerMsPerRequest { get; set; }

    public double FirstMs { get; set; }

    public double FirstServerMs { get; set; }

    public double FirstDbMs { get; set; }

    public long FirstQueries { get; set; }

    public double FirstCpuMs { get; set; }

    public double AllocatedKbPerRequest { get; set; }

    public double CpuMsPerRequest { get; set; }

    public int Gen2 { get; set; }

    public List<SqlCommandInfo> LastRequestSql { get; set; } = [];
}

internal sealed class Summary
{
    public int Count { get; set; }

    public double Median { get; set; }

    public double P95 { get; set; }

    public double Mean { get; set; }

    public double Min { get; set; }

    public double RequestsPerSecond { get; set; }

    public static Summary Of(List<double> times, double seconds)
    {
        var sorted = times.OrderBy(t => t).ToList();

        return new Summary
        {
            Count = sorted.Count,
            Median = Percentile(sorted, 0.5),
            P95 = Percentile(sorted, 0.95),
            Mean = sorted.Average(),
            Min = sorted[0],
            RequestsPerSecond = sorted.Count / seconds
        };
    }

    private static double Percentile(List<double> sorted, double p)
    {
        var index = p * (sorted.Count - 1);
        var lower = (int)Math.Floor(index);
        var upper = (int)Math.Ceiling(index);

        return sorted[lower] + ((sorted[upper] - sorted[lower]) * (index - lower));
    }
}
