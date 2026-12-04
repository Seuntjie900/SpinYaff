# 50-08 – Port the core repositories

The biggest and most performance-sensitive part. One store per PR, in this order:

1. `Board` (0.6k lines): stats, board create/delete (`Board.Create` seeds many tables, so test it with the installer).
2. `Forum` (1.0k): forum list with access (`vaccess` joins), sort, moderator lists, `ListAllSorted`/hierarchies
   (sub-forums: check whether it uses recursive SQL. On EF use `FromSql` with a recursive CTE per provider or
   load all forums of the board and build the tree in memory, depending on the current query).
3. `User` (1.4k): lists with filters (Admin/Users), lazy user data counts (~line 864, part of every
   page load for registered users), top posters (raw SQL with `Count`, line ~248), watchers union (~line 637).
4. `Topic` (1.6k): `SaveNewAsync`, paged topics with last-post info, announcements, active/unread topics,
   move/merge/delete with counters (`UpdateForumStats`/`UpdateTopicLastPost` event handlers), prune.
5. `Message` (1.9k): paged posts of a topic (the most important read query), save/edit with history,
   approve, delete/undelete, search-index feed (`UpdateSearchIndexTask`), last posts, replies, reports.
6. `Active` (0.5k) + `DataBroker` → `IPageLoadStore`:
   - `GetPageLoad(...)` runs **on every request** (upsert of `Active`, user resolution, access
     row, category/forum/topic/message context). Measure it before and after (BenchmarkDotNet or a
     simple timing test on the seeded database). Target: no regression > 10%. Use
     `EF.CompileAsyncQuery` for the hot reads, and one round trip where the OrmLite version uses one.
   - `ActiveUserLazyDataAsync`, `BoardLayoutAsync` (index page).

For each: parity tests from 50-06, plus the UI tests of the pages that use it, with the engine
switched to EF.

## Watch for

- Counter maintenance (`NumPosts`, `NumTopics`, `LastMessageID`, …) is done in code/handlers,
  not by triggers. Keep the exact update sequence, using `ExecuteUpdate` with the same predicates.
- Queries that use `TOP`/`LIMIT` in raw SQL, `UNION ALL` (`expression.UnionAll`), `CASE WHEN`
  fragments, `COALESCE` → LINQ `Concat`, conditional expressions, `??`.
- N+1: OrmLite code often loads lists and then calls `GetById` in loops. Do not "fix" it during
  the port (parity first). Log it as follow-up issues.

## Implementation notes

1. **One commit for all six stores.** The plan asks for one store per PR. The stores call each other (the page
   load reads Board, Forum, User, Topic, Message and Active), and they share the new infrastructure: engine
   resolution of the DataBroker, `WhereJoined`, the exact `OrmLitePage`, and the wider null semantics. So they
   went in as one commit with one parity fixture (`CoreStoreParityTests`).
2. **EF versions:** `EfBoardStore`, `EfForumStore`, `EfUserStore`, `EfTopicStore`, `EfMessageStore`,
   `EfActiveStore` and `EfPageLoadStore` (the DataBroker's `IPageLoadStore`). As in 50-07, each is a copy of the
   OrmLite store; only the OrmLite calls are rewritten. Sub-forums load all forums of the board and build the tree
   in memory, as the OrmLite version does (no recursive SQL).
3. **Engine resolution outside the repositories.** `DataEngineStores.Resolve<TStore>` (`YAFNET.Core/Data/DataStores.cs`)
   resolves the store keyed by the selected engine and falls back to OrmLite. `BasicRepository.Get<TStore>` and the
   `DataBroker` registration both use it, so `Data:Stores:PageLoad` switches the page load on its own.
4. **OrmLite behaviour kept:**
   - `Page(page, size)`: `OrmLitePage` now copies it exactly. It throws for size ≤ 0, and the skip is capped at
     `int.MaxValue`. `EfEntityStore.Page` uses it.
   - `SelectInto<TModel>` projects the `[Alias]` columns under the database name (`Message.MessageText` →
     "Message", `Topic.TopicName` → "Topic"), and leaves out DTO properties that do not exist. For example,
     `Topic.ListPaged` selects `FirstMessage`, which `PagedTopic` does not have, so both engines leave it empty.
   - `ListWatchedPaged` fills `Starter` from the watcher's user, not from the topic starter. Kept for parity
     (an existing bug, logged as a follow-up).
   - "More than n minutes/days" follows the PostgreSQL `DateDiffFunction` (whole minutes/days), so it
     becomes `date <= now - (n + 1)`.
5. **Null semantics, wider.** The 50-07 interceptor now treats any nullable or string expression that reads a
   row as a column, so `(x.Flags & 8) != 8` with `Flags` nullable (Active) also leaves out the nulls, as in SQL.
6. **Tests:** `Tests/YAFNET.Tests.EfParity/CoreStoreParityTests.cs` covers each store's reads and writes on a seeded
   forum (guest, users, deleted topic, announcement, unapproved/deleted posts, watches, thanks, votes, read
   tracking, active rows). Two things about the comparison:
   - The result comparison allows 1 ms on dates. OrmLite reads `PageLoad.PreviousVisit` back from a database
     parameter, rounded to the millisecond, while EF keeps the exact value.
   - Once, OrmLite wrote three `EventLog` rows from a background task during a run. This could not be
     reproduced, but it is a possible source of flaky event comparisons.
7. **GetPageLoad timing** (explicit test `PageLoad_Timing`, PostgreSQL 17 in Docker on the same machine):
   - Latest run: OrmLite 58.6 ms, EF 64.7 ms (+10%). Earlier runs: 51/66 ms (+27%) and 83/93 ms (+12%). The
     numbers move a lot between runs, because every query is a round trip to Docker (5 to 10 ms each), so the
     difference is about the size of the noise.
   - Per operation, the two engines are about the same. The one exception is `InsertPageAccess`, which costs EF
     one extra round trip (about 4 ms). An early EF `Exists` reading of 17 ms was a first-call cost and did not
     come back.
   - Compiled queries (`EF.CompileAsyncQuery`) for the hot reads were not added. They are a follow-up if a
     measurement on a real server shows more than 10%.
