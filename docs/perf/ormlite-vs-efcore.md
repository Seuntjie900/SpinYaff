# Page performance: OrmLite vs EF Core (SQLite)

Did the move to EF Core (workstream 50-14) make the forum's pages slower? Measured on 2026-12-10 with
[tools/perfbench](../../tools/perfbench/README.md).

## Verdict

**No, not per request: the EF version is as fast as the OrmLite version or faster, and uses the same CPU.** With
one client, the median of every page on HEAD is the same as on OrmLite or lower (0.5x–1.0x). The one exception is
the first page of the 2,000-post topic: 1.07x, within the noise, with the same CPU time. The CPU time per request is
at most 10% higher on EF on every page that needs more than 20 ms of CPU. On the light pages (8–15 ms) EF is a few ms
higher on some and lower on others. The forum index is cheaper on EF (55 vs 79 ms). EF runs the same queries as OrmLite on every page except two (+3 on the forum index,
+1 on a profile). It sends about half the statements, because OrmLite adds a `PRAGMA busy_timeout` to every
connection it opens.

**One real regression, SQLite only: throughput under concurrent writes.** With 8 parallel clients, pages that
write on every request (signed-in pages, and guests without a session cookie) handle up to 50% fewer requests per
second on EF. Examples: TopicList_signedin 17 → 8 req/s, ReportPost 17 → 11, Members 14 → 9, Index 28 → 20. The
cause is in the driver, not in EF's queries: Microsoft.Data.Sqlite sleeps 150 ms on every lock conflict, where
System.Data.SQLite (with OrmLite's `busy_timeout`) lets SQLite wait just until the lock is free. Setting
`PRAGMA busy_timeout` on EF's connections removed the regression. It is fixed in `a9d2c2e6d9`, measured: concurrent throughput up on every page, e.g. TopicList_signedin 9 → 21 req/s (finding 1).

The slow pages of the Lighthouse reports (ReportPost, Admin/SpamWords, Groups, Ranks, Languages, HostSettings,
RestartApp) are not slow because of the data layer. Here they take 35–140 ms warm and 80–470 ms on the first
request, the same on both engines. Their SQL time is mostly the writes every page view makes. The 1.3–2.2 s in
Lighthouse come from the Debug build on the old, about 5x slower CPU, while
Chrome ran on the same machine, and mostly on the first (cold) request of each page. Admin/Languages is the one page with a real cost of its own: it parses every
language file on every request.

## What was compared

| Run | Commit | Engine | Driver |
|---|---|---|---|
| base-ormlite | `8520ba0714` (the last commit with the `Data:Engine` switch; `0ca7a855bd` removed it) | OrmLite (`Data:Engine=OrmLite`, the default then) | System.Data.SQLite 1.0.119 |
| base-ef | `8520ba0714` | EF Core (`Data:Engine=EF`) | Microsoft.Data.Sqlite 10.0.16 |
| head-ef | `acb273a606` (`convert`) | EF Core (the only engine) | Microsoft.Data.Sqlite 10.0.16 |

The engine each run really used was checked at run time. The probe counts EF commands through EF's
`DiagnosticListener` and OrmLite/System.Data.SQLite commands through OrmLite's exec filters and
`SQLiteConnection.Changed`. base-ormlite ran **0** EF commands. base-ef and head-ef ran only EF commands (base-ef
also ran 4 System.Data.SQLite commands at start-up).

- Release build (`dotnet publish -c Release`) of the SQLite web project, run with `dotnet <dll>`, Production
  environment, Kestrel on `http://127.0.0.1:5180`, rate limiter off, log level Warning.
- Each forum was installed from the configuration (`BoardConfiguration__Install__*`) on an empty SQLite file, then
  seeded with the same data: 500 members, 20 forums, 4,000 topics, about 64,000 posts, and one topic with 2,000 posts
  (100 pages). Every run starts from a copy of its seeded database and rebuilds the Lucene index.
- Per page: 30 warm-up requests, then 200 sequential requests, then 400 requests from 8 parallel clients. Two
  rounds, interleaved (ormlite, ef, head, ormlite, ef, head); the table shows each page's round with the lowest
  sequential median.
- Machine: VM, 6 vCPU (Intel Core Ultra 9 285K host), 32 GB RAM, Windows Server 2022, .NET 10. Measured 2026-12-10 22:52 to 2026-12-11 01:18 SAST, after the other sessions' test runs had finished. The machine was
idle before the start (0.5–2% CPU for 3 minutes, no browsers, no `dotnet test`, no docker builds). During the
run the total CPU averaged 8–12%, which is the forum and the benchmark themselves. Four idle database containers of
other sessions were up. The busy-timeout experiment (finding 1) ran right after, from 01:18 to 01:46.

## Results

| Run | SQL commands: EF / OrmLite filter / System.Data.SQLite | Working set |
|---|---|---|
| base-ormlite | 0 / 401462 / 1011348 | 439 MB |
| base-ef | 500765 / 0 / 8 | 483 MB |
| head-ef | 500259 / 0 / 0 | 473 MB |

| Page | Run | Median ms | p95 ms | Median vs base | req/s (seq) | req/s (concurrent) | Conc. p95 ms | SQL / request | SQL ms / server ms | CPU ms / request | HTML KB |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Index | base-ormlite | 67.3 | 234.3 |  | 10 | 28 | 1144.6 | 9.0 (9-12) (+10 PRAGMA) | n/a / 98.3 | 79.1 | 120 |
|  | base-ef | 42.8 | 132.4 | 0.64x | 14 | 18 | 1649.1 | 12.0 (12-15) | 43.3 / 68.1 | 54.6 | 119 |
|  | head-ef | 37.5 | 172.9 | 0.56x | 14 | 20 | 1669.5 | 12.0 (12-15) | 49.2 / 72.3 | 55.2 | 120 |
| TopicList | base-ormlite | 29.4 | 92.1 |  | 24 | 21 | 1896.3 | 13 (+14 PRAGMA) | n/a / 40.1 | 14.3 | 42 |
|  | base-ef | 28.2 | 101.3 | 0.96x | 25 | 33 | 925.9 | 13 | 27.5 / 39.1 | 16.9 | 42 |
|  | head-ef | 26.9 | 83.0 | 0.92x | 28 | 29 | 1022.7 | 13 | 23.9 / 34.7 | 14.6 | 42 |
| TopicList_p10 | base-ormlite | 65.3 | 151.5 |  | 13 | 34 | 912.2 | 13 (+14 PRAGMA) | n/a / 73.5 | 16.9 | 43 |
|  | base-ef | 24.9 | 65.9 | 0.38x | 33 | 39 | 884.8 | 13 | 18.2 / 29.7 | 15.9 | 43 |
|  | head-ef | 33.5 | 67.4 | 0.51x | 27 | 33 | 978.9 | 13 | 21.6 / 36.1 | 18.0 | 43 |
| Topic_p1 | base-ormlite | 273.9 | 707.1 |  | 3 | 11 | 1952.1 | 21.0 (21-24) (+22 PRAGMA) | n/a / 342.9 | 164.8 | 136 |
|  | base-ef | 323.5 | 637.0 | 1.18x | 3 | 12 | 1542.5 | 21.0 (21-24) | 253.0 / 365.6 | 155.9 | 136 |
|  | head-ef | 293.2 | 619.9 | 1.07x | 3 | 8 | 2425.8 | 21.0 (21-24) | 222.5 / 337.0 | 162.8 | 136 |
| Topic_p50 | base-ormlite | 222.1 | 387.4 |  | 4 | 16 | 1563.2 | 14.0 (14-17) (+15 PRAGMA) | n/a / 251.1 | 111.5 | 139 |
|  | base-ef | 193.1 | 433.7 | 0.87x | 4 | 13 | 1755.2 | 14.0 (14-17) | 111.7 / 226.2 | 123.4 | 139 |
|  | head-ef | 188.4 | 514.9 | 0.85x | 4 | 12 | 2199.2 | 14.0 (14-17) | 130.0 / 241.9 | 114.4 | 139 |
| Topic_p100 | base-ormlite | 236.8 | 481.3 |  | 4 | 17 | 1429.5 | 14.0 (14-17) (+15 PRAGMA) | n/a / 276.0 | 123.8 | 136 |
|  | base-ef | 184.5 | 379.7 | 0.78x | 5 | 11 | 2094.6 | 14.0 (14-17) | 102.6 / 213.3 | 119.8 | 136 |
|  | head-ef | 184.8 | 429.7 | 0.78x | 5 | 10 | 2535.2 | 14.0 (14-17) | 112.9 / 219.7 | 116.6 | 136 |
| SearchPage | base-ormlite | 20.7 | 66.7 |  | 33 | 39 | 919.4 | 5 (+6 PRAGMA) | n/a / 29.4 | 5.5 | 28 |
|  | base-ef | 19.2 | 44.5 | 0.93x | 46 | 43 | 959.4 | 5 | 16.6 / 21.2 | 6.7 | 28 |
|  | head-ef | 20.5 | 26.4 | 0.99x | 46 | 36 | 1131.2 | 5 | 16.0 / 21.1 | 6.4 | 28 |
| SearchResults | base-ormlite | 113.0 | 248.1 |  | 8 | 36 | 565.4 | 6 (+7 PRAGMA) | n/a / 132.3 | 72.2 | 31 |
|  | base-ef | 94.8 | 224.3 | 0.84x | 8 | 32 | 748.4 | 6 | 46.9 / 120.2 | 70.9 | 31 |
|  | head-ef | 86.4 | 189.7 | 0.76x | 10 | 30 | 936.1 | 6 | 32.6 / 102.1 | 68.0 | 31 |
| Index_signedin | base-ormlite | 84.8 | 288.4 |  | 8 | 10 | 2551.7 | 18 (+19 PRAGMA) | n/a / 119.7 | 36.3 | 155 |
|  | base-ef | 74.1 | 148.5 | 0.87x | 11 | 7 | 3712.7 | 21 | 60.2 / 88.4 | 35.6 | 155 |
|  | head-ef | 71.6 | 112.9 | 0.84x | 12 | 7 | 3197.4 | 21 | 53.1 / 81.1 | 36.2 | 155 |
| TopicList_signedin | base-ormlite | 84.3 | 207.6 |  | 10 | 17 | 1481.1 | 21 (+22 PRAGMA) | n/a / 94.6 | 22.6 | 66 |
|  | base-ef | 62.7 | 394.6 | 0.74x | 9 | 9 | 3236.6 | 21 | 87.3 / 107.0 | 26.0 | 66 |
|  | head-ef | 60.2 | 189.0 | 0.71x | 9 | 8 | 2950.4 | 21.0 (21-22) | 86.5 / 105.2 | 24.5 | 66 |
| Topic_p1_signedin | base-ormlite | 507.2 | 1043.9 |  | 2 | 9 | 2022.9 | 96.1 (96-116) (+97 PRAGMA) | n/a / 572.3 | 186.2 | 358 |
|  | base-ef | 408.8 | 793.5 | 0.81x | 2 | 7 | 2570.3 | 96.1 (96-116) | 319.1 / 460.4 | 186.5 | 358 |
|  | head-ef | 353.1 | 548.7 | 0.70x | 3 | 7 | 2476.1 | 96 | 231.4 / 371.3 | 185.2 | 358 |
| ActiveTopics_signedin | base-ormlite | 49.6 | 104.3 |  | 17 | 16 | 2368.8 | 12 (+13 PRAGMA) | n/a / 57.6 | 8.3 | 47 |
|  | base-ef | 52.7 | 149.7 | 1.06x | 13 | 16 | 1841.9 | 12 | 64.5 / 73.8 | 11.9 | 47 |
|  | head-ef | 49.4 | 110.7 | 0.99x | 17 | 17 | 2292.5 | 12 | 48.7 / 56.8 | 10.8 | 47 |
| Members_signedin | base-ormlite | 106.9 | 243.1 |  | 8 | 14 | 1965.9 | 16 (+17 PRAGMA) | n/a / 126.4 | 12.3 | 61 |
|  | base-ef | 45.3 | 192.5 | 0.42x | 12 | 10 | 4306.1 | 16 | 70.4 / 80.7 | 13.8 | 61 |
|  | head-ef | 52.8 | 121.5 | 0.49x | 16 | 9 | 3468.9 | 16 | 49.8 / 60.3 | 14.5 | 61 |
| UserProfile_signedin | base-ormlite | 83.0 | 195.1 |  | 10 | 16 | 1751.7 | 20 (+21 PRAGMA) | n/a / 104.1 | 42.8 | 56 |
|  | base-ef | 78.5 | 173.1 | 0.95x | 10 | 13 | 1878.4 | 21 | 82.9 / 97.2 | 44.1 | 56 |
|  | head-ef | 79.3 | 381.9 | 0.96x | 8 | 13 | 1981.6 | 21 | 110.3 / 125.2 | 46.9 | 56 |
| MyAccount_signedin | base-ormlite | 75.0 | 179.3 |  | 12 | 18 | 1919.0 | 13 (+14 PRAGMA) | n/a / 81.4 | 10.9 | 49 |
|  | base-ef | 45.0 | 127.7 | 0.60x | 17 | 18 | 2328.6 | 13 | 51.5 / 58.7 | 9.0 | 49 |
|  | head-ef | 44.7 | 78.8 | 0.60x | 20 | 19 | 2470.0 | 13 | 40.3 / 49.3 | 11.7 | 49 |
| SearchResults_signedin | base-ormlite | 129.7 | 258.2 |  | 7 | 15 | 2033.8 | 11 (+12 PRAGMA) | n/a / 149.6 | 72.0 | 31 |
|  | base-ef | 117.7 | 205.6 | 0.91x | 7 | 14 | 1570.9 | 11 | 57.7 / 133.0 | 71.8 | 31 |
|  | head-ef | 113.3 | 165.2 | 0.87x | 8 | 15 | 1607.2 | 11 | 47.0 / 120.3 | 70.9 | 31 |
| ReportPost_signedin | base-ormlite | 38.2 | 103.2 |  | 19 | 17 | 2024.4 | 14 (+15 PRAGMA) | n/a / 51.7 | 8.2 | 43 |
|  | base-ef | 35.2 | 87.5 | 0.92x | 23 | 11 | 3030.9 | 14 | 32.8 / 42.3 | 13.4 | 43 |
|  | head-ef | 34.2 | 70.7 | 0.89x | 25 | 11 | 3486.7 | 14 | 30.1 / 38.9 | 10.2 | 43 |
| Admin_SpamWords | base-ormlite | 73.1 | 188.1 |  | 12 | 16 | 2113.9 | 12 (+13 PRAGMA) | n/a / 82.8 | 14.3 | 58 |
|  | base-ef | 73.7 | 213.8 | 1.01x | 11 | 11 | 3370.4 | 12 | 79.5 / 90.0 | 15.9 | 58 |
|  | head-ef | 52.1 | 157.8 | 0.71x | 15 | 17 | 2117.9 | 12 | 55.2 / 65.1 | 11.5 | 58 |
| Admin_Groups | base-ormlite | 51.4 | 132.1 |  | 16 | 17 | 1985.9 | 18 (+19 PRAGMA) | n/a / 61.2 | 12.2 | 48 |
|  | base-ef | 46.4 | 122.1 | 0.90x | 17 | 15 | 2580.0 | 18 | 47.7 / 56.4 | 13.3 | 48 |
|  | head-ef | 48.1 | 140.0 | 0.93x | 16 | 17 | 2205.7 | 18 | 53.2 / 63.4 | 13.4 | 48 |
| Admin_Ranks | base-ormlite | 83.3 | 165.4 |  | 12 | 17 | 1959.6 | 16 (+17 PRAGMA) | n/a / 82.9 | 12.2 | 56 |
|  | base-ef | 51.0 | 148.9 | 0.61x | 15 | 16 | 2312.4 | 16.0 (16-17) | 56.6 / 66.0 | 11.2 | 56 |
|  | head-ef | 45.4 | 103.0 | 0.54x | 19 | 18 | 2254.6 | 16 | 44.1 / 53.1 | 13.8 | 56 |
| Admin_Languages | base-ormlite | 147.9 | 248.3 |  | 6 | 17 | 1756.4 | 10 (+11 PRAGMA) | n/a / 163.3 | 88.4 | 53 |
|  | base-ef | 133.5 | 226.6 | 0.90x | 7 | 15 | 1852.9 | 10 | 52.3 / 143.8 | 82.0 | 53 |
|  | head-ef | 137.6 | 331.6 | 0.93x | 6 | 11 | 2326.7 | 10 | 78.0 / 170.8 | 83.2 | 53 |
| Admin_HostSettings | base-ormlite | 98.6 | 271.0 |  | 8 | 15 | 2227.1 | 11 (+12 PRAGMA) | n/a / 123.1 | 28.4 | 169 |
|  | base-ef | 58.5 | 156.8 | 0.59x | 13 | 16 | 1934.8 | 10 | 59.3 / 77.2 | 23.4 | 169 |
|  | head-ef | 57.4 | 166.8 | 0.58x | 14 | 14 | 2336.2 | 10 | 54.9 / 72.8 | 23.8 | 169 |
| Admin_RestartApp | base-ormlite | 49.6 | 154.6 |  | 15 | 17 | 2088.3 | 10 (+11 PRAGMA) | n/a / 65.2 | 9.3 | 40 |
|  | base-ef | 51.3 | 128.4 | 1.03x | 16 | 17 | 1957.0 | 10 | 52.3 / 60.4 | 10.0 | 40 |
|  | head-ef | 44.6 | 74.6 | 0.90x | 20 | 17 | 2082.0 | 10 | 41.2 / 49.2 | 9.8 | 40 |

The first request of each page after the start: the cold cost, what a single visit or a Lighthouse audit sees.
The first page that uses a cache fills it, so these requests run more SQL. Only round 1. The CPU time has the
15.6 ms resolution of the Windows process clock.

| Page | Run | First request ms | Server ms | SQL ms | SQL commands | CPU ms | Warm median ms |
|---|---|---:|---:|---:|---:|---:|---:|
| Index | base-ormlite | 274.5 | 271.3 | n/a | 9 | 125.0 | 67.3 |
|  | base-ef | 101.1 | 98.4 | 61.6 | 12 | 46.9 | 42.8 |
|  | head-ef | 76.9 | 74.8 | 36.9 | 12 | 46.9 | 37.5 |
| TopicList | base-ormlite | 48.1 | 47.5 | n/a | 14 | 15.6 | 29.4 |
|  | base-ef | 141.7 | 141.0 | 129.1 | 14 | 15.6 | 28.2 |
|  | head-ef | 66.5 | 65.8 | 45.3 | 14 | 15.6 | 26.9 |
| TopicList_p10 | base-ormlite | 34.4 | 33.3 | n/a | 13 | 0.0 | 65.3 |
|  | base-ef | 38.0 | 37.1 | 15.8 | 13 | 109.4 | 24.9 |
|  | head-ef | 132.3 | 131.8 | 112.8 | 13 | 31.2 | 33.5 |
| Topic_p1 | base-ormlite | 206.9 | 206.0 | n/a | 60 | 187.5 | 273.9 |
|  | base-ef | 323.4 | 322.7 | 121.8 | 60 | 250.0 | 323.5 |
|  | head-ef | 270.5 | 269.5 | 46.7 | 60 | 203.1 | 293.2 |
| Topic_p50 | base-ormlite | 354.9 | 354.4 | n/a | 55 | 250.0 | 222.1 |
|  | base-ef | 264.5 | 263.5 | 138.7 | 55 | 156.2 | 193.1 |
|  | head-ef | 258.8 | 257.8 | 119.5 | 55 | 171.9 | 188.4 |
| Topic_p100 | base-ormlite | 160.5 | 159.0 | n/a | 14 | 109.4 | 236.8 |
|  | base-ef | 201.0 | 200.3 | 95.5 | 14 | 125.0 | 184.5 |
|  | head-ef | 167.4 | 166.0 | 42.9 | 14 | 109.4 | 184.8 |
| SearchPage | base-ormlite | 122.5 | 121.7 | n/a | 5 | 46.9 | 20.7 |
|  | base-ef | 57.1 | 55.9 | 13.8 | 5 | 46.9 | 19.2 |
|  | head-ef | 78.2 | 77.5 | 47.2 | 5 | 15.6 | 20.5 |
| SearchResults | base-ormlite | 161.9 | 160.9 | n/a | 6 | 171.9 | 113.0 |
|  | base-ef | 178.3 | 177.2 | 16.7 | 6 | 125.0 | 94.8 |
|  | head-ef | 172.3 | 171.6 | 13.9 | 6 | 156.2 | 86.4 |
| Index_signedin | base-ormlite | 495.1 | 494.8 | n/a | 22 | 218.8 | 84.8 |
|  | base-ef | 288.1 | 287.6 | 234.0 | 45 | 250.0 | 74.1 |
|  | head-ef | 306.7 | 305.7 | 265.3 | 45 | 203.1 | 71.6 |
| TopicList_signedin | base-ormlite | 52.6 | 52.1 | n/a | 22 | 15.6 | 84.3 |
|  | base-ef | 273.2 | 272.7 | 248.1 | 22 | 46.9 | 62.7 |
|  | head-ef | 157.1 | 156.5 | 131.9 | 22 | 31.2 | 60.2 |
| Topic_p1_signedin | base-ormlite | 364.2 | 362.7 | n/a | 95 | 140.6 | 507.2 |
|  | base-ef | 249.8 | 248.5 | 83.4 | 95 | 156.2 | 408.8 |
|  | head-ef | 345.5 | 344.3 | 163.9 | 95 | 187.5 | 353.1 |
| ActiveTopics_signedin | base-ormlite | 136.4 | 135.8 | n/a | 13 | 78.1 | 49.6 |
|  | base-ef | 605.9 | 605.4 | 553.5 | 13 | 93.8 | 52.7 |
|  | head-ef | 238.5 | 238.0 | 187.4 | 13 | 78.1 | 49.4 |
| Members_signedin | base-ormlite | 1272.4 | 1271.7 | n/a | 16 | 93.8 | 106.9 |
|  | base-ef | 155.8 | 155.4 | 86.8 | 16 | 125.0 | 45.3 |
|  | head-ef | 119.6 | 119.1 | 53.1 | 16 | 78.1 | 52.8 |
| UserProfile_signedin | base-ormlite | 164.8 | 163.9 | n/a | 26 | 125.0 | 83.0 |
|  | base-ef | 261.6 | 261.1 | 146.2 | 27 | 156.2 | 78.5 |
|  | head-ef | 169.4 | 168.6 | 60.0 | 27 | 140.6 | 79.3 |
| MyAccount_signedin | base-ormlite | 418.3 | 417.6 | n/a | 13 | 93.8 | 75.0 |
|  | base-ef | 118.1 | 117.2 | 59.4 | 13 | 46.9 | 45.0 |
|  | head-ef | 429.5 | 428.6 | 377.8 | 13 | 31.2 | 44.7 |
| SearchResults_signedin | base-ormlite | 123.5 | 122.8 | n/a | 11 | 62.5 | 129.7 |
|  | base-ef | 279.8 | 279.1 | 190.7 | 11 | 46.9 | 117.7 |
|  | head-ef | 112.3 | 111.3 | 34.8 | 11 | 78.1 | 113.3 |
| ReportPost_signedin | base-ormlite | 182.6 | 181.9 | n/a | 14 | 46.9 | 38.2 |
|  | base-ef | 82.0 | 81.6 | 33.0 | 14 | 62.5 | 35.2 |
|  | head-ef | 84.0 | 82.9 | 22.8 | 14 | 62.5 | 34.2 |
| Admin_SpamWords | base-ormlite | 287.8 | 287.0 | n/a | 15 | 46.9 | 73.1 |
|  | base-ef | 213.7 | 213.1 | 59.7 | 15 | 109.4 | 73.7 |
|  | head-ef | 257.9 | 256.9 | 179.3 | 15 | 156.2 | 52.1 |
| Admin_Groups | base-ormlite | 84.2 | 83.3 | n/a | 18 | 62.5 | 51.4 |
|  | base-ef | 116.3 | 114.9 | 35.1 | 18 | 46.9 | 46.4 |
|  | head-ef | 114.3 | 113.5 | 45.8 | 18 | 62.5 | 48.1 |
| Admin_Ranks | base-ormlite | 82.7 | 82.1 | n/a | 16 | 46.9 | 83.3 |
|  | base-ef | 1075.6 | 1075.1 | 1014.6 | 16 | 78.1 | 51.0 |
|  | head-ef | 144.9 | 144.0 | 103.5 | 16 | 46.9 | 45.4 |
| Admin_Languages | base-ormlite | 265.5 | 264.4 | n/a | 10 | 187.5 | 147.9 |
|  | base-ef | 309.5 | 309.1 | 97.0 | 10 | 218.8 | 133.5 |
|  | head-ef | 231.5 | 230.5 | 39.9 | 10 | 156.2 | 137.6 |
| Admin_HostSettings | base-ormlite | 394.3 | 393.0 | n/a | 11 | 265.6 | 98.6 |
|  | base-ef | 472.0 | 471.1 | 140.8 | 10 | 265.6 | 58.5 |
|  | head-ef | 341.1 | 339.8 | 93.9 | 10 | 234.4 | 57.4 |
| Admin_RestartApp | base-ormlite | 73.4 | 72.6 | n/a | 10 | 31.2 | 49.6 |
|  | base-ef | 91.1 | 90.7 | 59.5 | 10 | 31.2 | 51.3 |
|  | head-ef | 243.0 | 242.5 | 218.5 | 10 | 15.6 | 44.6 |

Columns: *SQL / request* is the number of SQL commands of one request (the range if it varied), with OrmLite's extra
`PRAGMA busy_timeout=5000` (one per opened connection) shown separately. *SQL ms / server ms* is the time in the SQL commands and in the whole request as the probe saw it on the server (n/a for OrmLite: its hooks count the commands but don't time them). *CPU ms* is the forum process's CPU time
per sequential request. It is the cleanest engine comparison, because the latencies include SQLite commits (see
below). Allocations per request are not shown: `GC.GetTotalAllocatedBytes` gave unusable (even negative) deltas
on this runtime, and the CPU time tells the same story.

### Why the latencies are noisy

Every page view writes. A client without a session cookie (every guest request here) gets a new forum session,
which inserts a `yaf_Active` row. A signed-in request also updates the user's last visit and deletes the user's other
sessions. Both engines do this. On this VM's disk a SQLite commit takes 15–200 ms (sampled `yaf_Active` inserts:
OrmLite median 28 ms, p90 166 ms; EF median 15 ms, p90 86 ms). So a page's latency is mostly the commit, not the
query or the rendering. The sequential medians agree with the CPU times; the p95 values mainly measure the disk.

## Findings

### 1. Concurrent throughput on SQLite: EF waits 150 ms on every lock conflict (the biggest regression; fixed in `a9d2c2e6d9`)

The concurrent column of the table: the pages that write on every request lose up to half their throughput on EF,
and their concurrent p95 rises (e.g. TopicList_signedin 1.5 s → 3.0 s). Read-mostly pages are equal or better
(TopicList 21 → 29 req/s). Sequential latency is not affected.

The experiment: HEAD with and without `PRAGMA busy_timeout=5000` on every connection EF opens (the probe does
this when `PERFPROBE_SQLITE_BUSY_TIMEOUT=5000` is set). Same database, two interleaved rounds, the better round
per page:

| Page | Run | Median ms | p95 ms | Median vs base | req/s (seq) | req/s (concurrent) | Conc. p95 ms | SQL / request | SQL ms / server ms | CPU ms / request | HTML KB |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Index | head-ef | 41.4 | 181.9 |  | 14 | 22 | 1315.5 | 12.0 (12-15) | 45.6 / 71.2 | 65.5 | 120 |
|  | head-ef-busy | 39.0 | 92.4 | 0.94x | 21 | 24 | 1397.0 | 12 | 22.8 / 46.7 | 50.5 | 120 |
| TopicList | head-ef | 28.1 | 63.1 |  | 30 | 33 | 1005.8 | 13 | 19.9 / 31.9 | 17.7 | 42 |
|  | head-ef-busy | 28.5 | 100.8 | 1.01x | 26 | 47 | 702.3 | 13 | 25.4 / 37.1 | 18.4 | 42 |
| Topic_p1 | head-ef | 206.3 | 444.4 |  | 4 | 12 | 1803.8 | 21.0 (21-24) | 136.4 / 246.8 | 153.7 | 136 |
|  | head-ef-busy | 199.4 | 426.3 | 0.97x | 4 | 22 | 750.0 | 21.0 (21-24) | 121.7 / 231.4 | 155.2 | 136 |
| Index_signedin | head-ef | 67.6 | 146.9 |  | 13 | 9 | 2737.8 | 21 | 50.5 / 77.8 | 34.9 | 155 |
|  | head-ef-busy | 68.8 | 185.4 | 1.02x | 12 | 14 | 2122.2 | 21 | 58.7 / 85.4 | 34.4 | 155 |
| TopicList_signedin | head-ef | 46.6 | 183.2 |  | 15 | 9 | 2816.1 | 21 | 50.0 / 66.9 | 21.9 | 66 |
|  | head-ef-busy | 45.4 | 88.5 | 0.97x | 19 | 25 | 1144.6 | 21 | 35.3 / 51.0 | 20.9 | 66 |
| Members_signedin | head-ef | 50.4 | 124.9 |  | 16 | 11 | 3017.1 | 16 | 48.7 / 61.1 | 17.2 | 61 |
|  | head-ef-busy | 55.0 | 117.7 | 1.09x | 15 | 16 | 2018.5 | 16 | 53.1 / 65.7 | 17.0 | 61 |
| MyAccount_signedin | head-ef | 44.3 | 109.3 |  | 19 | 18 | 2127.3 | 13 | 44.0 / 51.1 | 9.4 | 49 |
|  | head-ef-busy | 54.4 | 185.2 | 1.23x | 13 | 14 | 2482.0 | 13 | 62.9 / 74.6 | 16.3 | 49 |
| ReportPost_signedin | head-ef | 40.4 | 79.4 |  | 21 | 12 | 3139.8 | 14 | 37.2 / 46.0 | 13.0 | 43 |
|  | head-ef-busy | 37.7 | 95.3 | 0.93x | 21 | 21 | 1391.6 | 14 | 35.7 / 46.0 | 13.0 | 43 |

With the pragma, the concurrent throughput is higher on 7 of 8 pages and at least the OrmLite level on all of them
except MyAccount (14 vs 18; the sequential median of that page varied between the rounds, too). The
sequential medians don't change.

Cause: the two ADO.NET drivers handle `SQLITE_BUSY` differently.

- OrmLite/System.Data.SQLite runs `PRAGMA busy_timeout=5000` on every connection it opens. SQLite's own busy handler
  then retries the lock with short, growing sleeps (1, 2, 5, 10 … ms), so a writer that waits for another writer
  gets the lock almost as soon as it is free.
- Microsoft.Data.Sqlite sets no busy timeout. It runs its own retry loop instead: in `SqliteCommand` (prepare),
  `SqliteDataReader` (step) and `SqliteConnectionInternal`, while the result is `SQLITE_BUSY`/`SQLITE_LOCKED`, it
  calls `Thread.Sleep(150)` and tries again, until `CommandTimeout`. One conflict costs at least 150 ms and blocks a
  thread-pool thread for that time. With 8 clients that each write on every request, conflicts are constant.
- `SqliteYafDbProvider` (SpinYaff.Data/SpinYaff.Data.EF.Sqlite/SqliteYafDbProvider.cs) sets WAL once per start and
  no other pragmas.

Fix: set `PRAGMA busy_timeout` on every connection EF opens, e.g. with a `DbConnectionInterceptor`
(`ConnectionOpened`/`ConnectionOpenedAsync`) added in `SqliteYafDbProvider`, or by opening the connection in the
context factory. SQLite's busy handler then waits instead of the driver's 150 ms loop. Also worth trying:
`PRAGMA synchronous=NORMAL`, which is safe with WAL and makes each commit much cheaper (no fsync per commit; only
the last commits can be lost on a power cut, and the database stays consistent). Neither engine sets it today.
This only concerns SQLite; SQL Server and PostgreSQL have no such loop.

**Fixed in `a9d2c2e6d9`.** `SqliteBusyTimeoutInterceptor` (SpinYaff.Data.EF.Sqlite), a `DbConnectionInterceptor` added in
`SqliteYafDbProvider.Configure`, runs `PRAGMA busy_timeout=5000` on every connection EF opens, sync and async.
Measured on 2026-12-11 from 07:14 to 07:45 on an idle machine (5.6% CPU before the start, no test processes).
`a9d2c2e6d9` (fix-ef) was compared with `acb273a606` (head-ef; the commits in between don't change the pages),
neither with the probe's busy-timeout experiment. Two interleaved rounds, the better round per page:

| Page | req/s concurrent, before → after | Conc. p95 ms, before → after | Seq. median ms, before → after | CPU ms / request, before → after |
|---|---|---|---|---|
| Index | 25 → 38 | 1305 → 850 | 36.2 → 41.0 | 40 → 55 |
| TopicList | 32 → 42 | 1006 → 883 | 31.4 → 28.8 | 18 → 21 |
| Topic_p1 | 10 → 18 | 2091 → 1186 | 220.7 → 250.6 | 161 → 160 |
| Index_signedin | 10 → 16 | 1967 → 1686 | 73.3 → 71.2 | 39 → 37 |
| TopicList_signedin | 9 → 21 | 2573 → 1477 | 44.8 → 45.5 | 18 → 19 |
| Members_signedin | 8 → 18 | 2781 → 1668 | 54.8 → 51.1 | 18 → 13 |
| MyAccount_signedin | 15 → 16 | 2229 → 2001 | 44.8 → 46.2 | 9 → 14 |
| ReportPost_signedin | 11 → 24 | 2825 → 1474 | 43.6 → 37.3 | 11 → 13 |

- The concurrent throughput is higher on all 8 pages. The write-heavy signed-in pages roughly double, and are now
  at or above the OrmLite level (TopicList_signedin 21 vs 17, Members 18 vs 14, ReportPost 24 vs 17, Index_signedin
  16 vs 10, Index 38 vs 28).
- The sequential medians stay within the run-to-run spread. Index (41.0 vs 36.2/39.5 ms in the two rounds) and
  Topic_p1 (250.6 vs 220.7/238.7 ms) were a little higher in both rounds, with the same CPU time. The same page
  ranged from 206 to 293 ms between the earlier runs of the unchanged HEAD. One pragma per opened connection costs
  microseconds.
- The pragma runs: with `PERFPROBE_CHECK_BUSY=1`, the probe read `PRAGMA busy_timeout` on the first command after
  every connection EF opened. fix-ef: 3,670 of 3,670 opened connections had 5000. head-ef: 3,721 of 3,721 had 0.
  The interceptor runs once per `ConnectionOpened`/`ConnectionOpenedAsync`, so once per opened connection. The
  pragma goes to the connection directly, not through EF, so it adds no query to the counts.

### 2. Forum index: `EfActiveStore.Stats` runs 4 queries where OrmLite ran 1 (+3 queries, Index and Index_signedin)

`EfActiveStore.Stats` (SpinYaff.Data/SpinYaff.Data.EF/Stores/EfActiveStore.cs:267) counts active users, members,
guests and hidden users with four separate `Count()` calls on the same join. OrmLite ran one statement with four
sub-selects. Fix: one query, e.g. `GroupBy(_ => 1).Select(g => new { Users = g.Count(...), Members = g.Count(...),
... })`, or a single raw SQL statement. Side note: the first count filters on `q.u.BoardID` and the others on
`q.x.BoardID`. That is probably harmless, but worth checking while it is rewritten.

### 3. User profile: `EfThanksStore.ThanksToUser` runs 2 queries (+1 query)

`EfThanksStore.ThanksToUser` (EfThanksStore.cs:51) runs `Select(MessageID).Distinct().Count()` and `Count()` as two
statements. Fix: one projection with both aggregates (`GroupBy(_ => 1).Select(g => new { Posts =
g.Select(t => t.MessageID).Distinct().Count(), Thanks = g.Count() })`), or leave it: the cost is one indexed count.

### 4. Topic page (signed in): N+1 queries per post, ~96 per page — on both engines, not a regression

Signed in, the first page of the big topic runs 96 commands on both engines (21 as a guest). Per post:

- `Friends.IsBuddy` (SpinYaff.Core/Services/Friends.cs:143), called from `_DisplayPost.cshtml:303`, loads the buddy
  rows of the poster/viewer pair: about 2 queries per post. Fix: load the viewer's buddy ids once per request
  and check each poster in memory.
- The reactions partial calls `ThanksRepositoryExtensions.MessageGetThanksList` → `EfThanksStore.MessageGetThanksList`
  (EfThanksStore.cs:83) once per post. Each call selects the whole `User` entity, including the `AvatarImage`
  BLOB. Fix: one query for all message ids of the page (`where messageIds.Contains(a.MessageID)`), grouped in
  memory, projecting only the user columns the partial shows (id, name, display name, style).

These two were already there with OrmLite. They are the largest query-count item in the forum and the best
fix for the signed-in topic page.

### 5. Round trips: EF sends about half as many commands

OrmLite sends one `PRAGMA busy_timeout` per opened connection, so it sends roughly twice the statements (e.g. guest
Index: OrmLite 9 queries + 10 pragmas, EF 12 queries). Apart from finding 2 and 3 above, EF and OrmLite run
the same queries on every page; no EF query showed an N+1 that OrmLite did not have. The EF setup
(`PooledDbContextFactory`, `NoTracking` by default, a context per store call) adds no measurable CPU per request.
The CPU column confirms it. On the pages with more than 20 ms of CPU, EF is at most 10% higher than OrmLite. The
forum index is cheaper on EF (55 vs 79 ms). On the light pages the differences are a few ms each
way (e.g. ActiveTopics 8 vs 11 ms, MyAccount 11 vs 12 ms).

## The slow pages of the Lighthouse reports

The Lighthouse reports (Debug build, the old slower CPU, Chrome on the same machine, every page opened once or twice)
showed 1.3–2.2 s of server time for ReportPost and some admin pages. They are measured here too, warm (the median of
200 requests) and cold (the first request of the page after the forum started).

| Page | Warm median ms (ormlite / base-ef / head-ef) | Warm SQL ms / server ms (head-ef) | CPU ms (head-ef) | First request ms (ormlite / base-ef / head-ef) | Where the time goes |
|---|---|---|---:|---|---|
| ReportPost | 38 / 35 / 34 | 30 / 39 | 10 | 183 / 82 / 84 | the page-view writes |
| Admin/SpamWords | 73 / 74 / 52 | 55 / 65 | 12 | 288 / 214 / 258 | the page-view writes |
| Admin/Groups | 51 / 46 / 48 | 53 / 63 | 13 | 84 / 116 / 114 | the page-view writes; also `SyncRolesAsync` on every GET (below) |
| Admin/Ranks | 83 / 51 / 45 | 44 / 53 | 14 | 83 / 1076 / 145 | the page-view writes (the 1,076 ms was one slow commit) |
| Admin/Languages | 148 / 134 / 138 | 78 / 171 | 83 | 266 / 310 / 232 | **parsing all language files** (below) |
| Admin/HostSettings | 99 / 59 / 57 | 55 / 73 | 24 | 394 / 472 / 341 | the view (169 KB of HTML, reflection over the settings); cold JIT |
| Admin/RestartApp | 50 / 51 / 45 | 41 / 49 | 10 | 73 / 91 / 243 | the page-view writes |

- **The page-view writes.** Every signed-in request updates the user's `LastVisit`/IP, inserts a `yaf_Active` row
  (a new session per request here) and deletes the user's other sessions: three SQLite commits, 15–80 ms on this
  VM's disk. That is most of these pages' SQL time. The queries themselves take well under 1 ms each.
- **Admin/Languages** calls `StaticDataHelper.LanguageFiles()` (SpinYaff.Core/Helpers/StaticDataHelper.cs:201) on
  every request. It loads and parses every language JSON file in the languages folder (20+ files) to compute their
  translation percentages: about 80 ms of CPU per request, independent of the engine. Fix: cache the list (it only
  changes on deploy), e.g. in `IDataCache` keyed by the folder's newest file time.
  `StaticDataHelper.Cultures()` (line 288) also reads every language file; it is used by Admin/Settings,
  Admin/EditBoard and the profile settings, so it is worth caching too.
- **Admin/Groups** runs `IGroupAdminService.SyncRolesAsync` on every GET (Pages/Admin/Groups.cshtml.cs:116), which
  syncs the identity roles with the groups. Cheap on this data set, but it is work (and possibly writes) on a page
  view. Consider a button or doing it only after a role change.
- **Cold start.** The first request of a page costs 2–8x its warm time: the JIT of its page model and view, and the
  caches it fills (60 SQL commands instead of 21 on the first topic page). In a Debug build the JIT doesn't
  optimise, so this gap is larger. The Lighthouse tests open most admin pages once, so they see mostly this cold
  cost, on the old CPU.

## Other observations (both engines)

- **Rendering dominates the CPU time.** The index costs 55–80 ms of CPU per request,
  and a 20-post topic page 110–190 ms, with only a few milliseconds of SQL queries. A profile
  (dotnet-trace) of the topic page and the index would show where. Likely candidates: BBCode/HTML formatting of the
  posts and the user-box/signature rendering.
- **A write on every page view.** A client without a session cookie (bots, first visits) creates a new session and
  an `yaf_Active` row on every request; signed-in requests update `LastVisit` and delete the user's other sessions.
  On SQLite that commit is most of a page's latency (see above).
- **Stale `MaxUsers` cache.** With visitors from two IP addresses, every request updated the `maxusers`/
  `maxuserswhen` registry values: the "most users online" check compares against the cached board setting, which
  the update does not refresh. This is the same on both engines. It is a small bug, but it adds two registry writes per
  request once the record has been broken.

## Not done

- **SQL Server and PostgreSQL.** Only SQLite was measured. Finding 1 is SQLite-specific. Findings 2–4 apply to every
  provider. Running the same harness against the Docker databases would need a provider option in
  `run-bench.ps1` and the seeder (the seeder writes through Microsoft.Data.Sqlite).
- The regressions are not fixed here; this report is for deciding what to fix.

## Rerunning

See [tools/perfbench/README.md](../../tools/perfbench/README.md). In short:

```powershell
git worktree add --detach $env:TEMP\wt-base 8520ba0714
git worktree add --detach $env:TEMP\wt-head HEAD
.\tools\perfbench\run-bench.ps1 -Work $env:TEMP\perf `
    -Runs "base-ormlite=$env:TEMP\wt-base|OrmLite", "base-ef=$env:TEMP\wt-base|EF", "head-ef=$env:TEMP\wt-head|EF" `
    -Rounds 2
```
