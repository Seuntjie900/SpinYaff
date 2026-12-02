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
