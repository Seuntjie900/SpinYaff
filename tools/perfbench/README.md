# perfbench: server-side page benchmark (OrmLite vs EF Core)

Measures the server time of the forum's pages on a seeded forum, on SQLite, SQL Server, MySQL / MariaDB or PostgreSQL. It was written to compare the last OrmLite
version with the EF Core version. Results and analysis: [docs/perf/ormlite-vs-efcore.md](../../docs/perf/ormlite-vs-efcore.md).

## Parts

| Part | What it does |
|---|---|
| `PerfProbe/` | A hosting startup assembly loaded into the forum (`ASPNETCORE_HOSTINGSTARTUPASSEMBLIES=PerfProbe`, made loadable by `DOTNET_STARTUP_HOOKS`). It counts the SQL commands of each request: EF Core through its `DiagnosticListener`, OrmLite through `OrmLiteConfig.Before/AfterExecFilter` and, because OrmLite skips the filters on some paths (e.g. `Exists`), through System.Data.SQLite's `SQLiteConnection.Changed` event. It serves `/__probe/stats`, `/__probe/sql?key=<page>`, `/__probe/gc` and `/__probe/reset`. It only references the ASP.NET Core framework, so the same dll works with both versions. **Never deploy it: the endpoints are open.** |
| `PerfBench/` | Console app. `seed` fills the database of an installed forum (any of the four), `run` measures the pages of a running forum, `report` writes the markdown tables and the SQL of each page, `sql` runs a query on a database. |
| `run-bench.ps1` | Does everything: publishes the forum of each worktree for the database (Release), creates its database (a server database in a Docker container), installs it from the configuration, seeds it, then runs the pages for each configuration, round after round, and writes `results/report.md`. |

## Data set (`PerfBench seed`)

500 members, 4 categories with 20 forums, 4,000 topics, about 64,000 posts (1–30 per topic, BBCode text with quotes,
links and code), and one topic with 2,000 posts (100 pages). A third of the topics are in forum 2, the "big forum".
The last 8% of the topics have posts from the last day. The seed is deterministic (`Random(42)`).

Rows are copied from the rows the install created (admin, first category/forum, welcome topic/message), with the
changed columns set. So the seeder works with the OrmLite install and the EF migrations alike, and it writes the dates
in the format the install used. Counters (topic/forum/user post counts, last posts) are set at the end. The user
access cache (`yaf_ActiveAccess`) and the sessions are cleared, and the Lucene index is rebuilt on the next start
(`forceupdatesearchindex`).

## Pages

| Name | Request |
|---|---|
| Index | `/` as a guest |
| TopicList, TopicList_p10 | the big forum, page 1 and page 10 |
| Topic_p1, Topic_p50, Topic_p100 | the 2,000-post topic: first, middle and last page |
| SearchPage | `/Search` (the form) |
| SearchResults | `POST /api/Search/GetSearchResults` with the page's antiforgery token (Lucene search for "performance", 20 results) |
| *_signedin | the same as the admin, plus `/MyTopics` (active topics), `/members`, a profile and `/MyAccount` |
| ReportPost_signedin | the report form of a post of the big topic |
| Admin_* | `/Admin/SpamWords`, `Groups`, `Ranks`, `Languages`, `HostSettings`, `RestartApp` (GET only: the page, not the restart) |

Per page: the first request since the start (cold: the JIT of the page and the first use of its caches, with its
server, SQL and CPU time), 30 warm-up requests, then 200 sequential requests (median, p95, requests/s, SQL commands
per request, SQL ms and server ms per request as the probe saw them, process CPU ms per request), then 400 requests
from 8 parallel clients (requests/s, p95). The JSON also has the KB allocated per request
(`GC.GetTotalAllocatedBytes(true)`), but on .NET 10 its deltas were sometimes negative or far off: don't rely on it. The guest
gets a new forum session on every request: that is how the forum behaves for a client without a session cookie
(every request inserts a `yaf_Active` row). It is the same for both versions.

## Running it

Requirements: .NET 10 SDK, Node.js (the forum's build runs `node build.js`), PowerShell 5.1+. Nothing else may use
port 5180. Measure on an idle machine: stop test runs (`dotnet test`, Playwright/Lighthouse) first.

```powershell
# the baseline: the last commit with the OrmLite engine (the engine switch Data:Engine = OrmLite | EF)
git worktree add --detach $env:TEMP\wt-base 8520ba0714
git worktree add --detach $env:TEMP\wt-head HEAD
# the worktrees need the forum's node_modules: npm ci in yafsrc\YetAnotherForum.NET / yafsrc\SpinYaff,
# or copy them from a checkout with the same package-lock.json

.\tools\perfbench\run-bench.ps1 -Work $env:TEMP\perf `
    -Runs "base-ormlite=$env:TEMP\wt-base|OrmLite", "base-ef=$env:TEMP\wt-base|EF", "head-ef=$env:TEMP\wt-head|EF" `
    -Rounds 2

# the same on SQL Server, in a container (e.g. the one of yafsrc\docker-compose-SqlServer.yml; MySql and PostgreSql alike)
.\tools\perfbench\run-bench.ps1 -Work $env:TEMP\perf-sqlserver -Provider SqlServer `
    -DbContainer <container> -DbPort <port> -DbPassword <sa password> `
    -Runs "base-ormlite=$env:TEMP\wt-base|OrmLite", "base-ef=$env:TEMP\wt-base|EF", "head-ef=$env:TEMP\wt-head|EF" `
    -Rounds 2
```

- `-Runs label=worktree|engine`: the first run is the baseline of the report. The engine sets `Data__Engine`. Only the
  baseline commit has the switch; on later commits EF is the only engine and the value is ignored.
- `-Provider Sqlite|SqlServer|MySql|PostgreSql` (default Sqlite): the database. A server database needs
  `-DbContainer` (the Docker container of the server), `-DbPort` (its port on this machine) and `-DbPassword` (of `sa`,
  `root` or `postgres`). Each run gets the databases `perf_<label>` and `perf_<label>_seeded` (SQL Server: a backup
  file); a run starts from a copy of the seeded database (SQL Server: restore, PostgreSQL: `CREATE DATABASE ... TEMPLATE`,
  MariaDB: a dump file in the container, loaded, then `ANALYZE TABLE`). The client tools of the container are used (`sqlcmd`, `mariadb`,
  `psql`). Use one `-Work` folder per database. MySQL is measured on MariaDB (the forum's MySQL provider). On the
  server databases the probe counts OrmLite's commands only through its exec filters, which some paths skip (e.g.
  `Exists`): the OrmLite counts are a lower bound there.
- `-Reuse` keeps the published forums and the seeded databases of an earlier call; every run starts from a copy of the
  seeded database and rebuilds the search index.
- `-Only Index,Topic_p1` measures only these pages; `-Requests`, `-Warmup`, `-Concurrency`, `-ConcurrentRequests`
  change the counts; `-Users`, `-Topics`, `-MegaPosts` change the data set (without `-Reuse`).
- The busy-timeout experiment of the report: set `$env:PERFPROBE_SQLITE_BUSY_TIMEOUT = '5000'` before calling the
  script. The probe then runs `PRAGMA busy_timeout=5000` on every SQLite connection EF opens (not counted as a query).
  Use a separate `-Work` folder (or label) for it.
- `-Serve` starts the first run's forum on the seeded database and leaves it running, to look at it (stop it with the
  printed `taskkill` command). `-Port` changes the port.
- Output: `<Work>\results\report.md`, `<label>.r<round>.json` (all numbers plus the SQL of the last request of each
  page) and `results\sql\<label>.<page>.sql.txt`. The forum's log is `<Work>\forum-<label>.log`.

With several rounds, the report takes the round with the lowest median for each page.
