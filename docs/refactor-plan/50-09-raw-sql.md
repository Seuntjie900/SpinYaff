# 50-09 – Raw SQL inventory and dialect service

`DbAccess.Execute` appears 161 times and `DbAccess.ExecuteAsync` 55 times in `YAFNET.Core`.
Many calls are just OrmLite API calls on `db.Connection` (handled by 50-06/07/08), but some
carry SQL text.

## Steps

1. Inventory: `grep -rn "ExecuteSql\|SqlList\|SqlScalar\|SqlColumn\|Dictionary<\|\.Sql(\|\$\"SELECT\|\$\"UPDATE\|\$\"DELETE" yafsrc/YAFNET.Core --include=*.cs`.
   Put the result in a table in this file: location, purpose, LINQ-able (y/n), provider-specific (y/n).
   Exclude `Migrations/*` (it stays on OrmLite in `YAFNET.Data.Legacy`, 50-04).
2. LINQ-able → rewrite in the owning store.
3. Not LINQ-able → `IYafSqlDialect` (per provider, in `YAFNET.Data.EF.<Provider>`) with **named
   methods** (e.g. `string ForumHierarchyCte(...)`, `string ReindexStatements()`), executed with
   `FromSql`/`ExecuteSql` and parameters. Do not build a general SQL builder.
4. `IDbInformation` (connection info, `CreateViews`, `CreateIndexViews`, DB size/version for the
   admin page) → split it: view creation goes to migrations (50-04). Info queries go to `IYafSqlDialect`.

## Implementation notes

1. **Inventory** (step 1, `YAFNET.Core` without `Migrations/*`). The 161 + 55 `DbAccess.Execute*` calls are almost
   all in the OrmLite stores. Each store that has SQL text or `Sql.*` fragments got an EF version in 50-07/50-08,
   with the SQL written as LINQ. What was left:

   | Location | Purpose | LINQ-able | Provider-specific | Done |
   |---|---|---|---|---|
   | `Data/OrmLite/*Store.cs` (Active, Board, EventLog, Forum, MessageReported, Message, PageLoad, PrivateMessage, Topic, User) | `UnsafeAnd`/`Sql.Custom`/`ExecuteSql` in queries and updates | y | n (dialect-quoted names) | EF versions in 50-07/50-08 |
   | `Helpers/AspNetUsersHelper.cs` `GetBoardUserAsync`, `GetUsersPaged`, `ListMembersPaged` | user of the board with rank/access; Admin > Users; members list (`exists` on UserGroup, count sub-query, `ConvertFlag`) | y | n | `IUserStore.GetBoardUserAsync/GetUsersPaged/ListMembersPaged` |
   | `Services/AchievementService.cs` `CheckBoardAsync` | ids of the approved users | y | n | `IUserStore.GetApprovedUserIdsAsync` |
   | `Services/Avatars.cs` | avatar columns without the image (CASE column) | y | n | `IUserStore.GetAvatars` |
   | `Services/Album.Pages.cs` | image count per album | y | n | `IUserAlbumImageStore.CountByAlbums` |
   | `Services/Admin/ProfileDefinitionAdminService.cs` | users per profile definition (`CountDistinct`) | y | n | `IProfileCustomStore.UsageCountsAsync` |
   | `Services/Social/PrivateMessageService.cs` | last message id per conversation (two `GROUP BY`) | y | n | `IPrivateMessageStore.GetLastConversationIdsAsync` |
   | `Services/Admin/TestDataService.cs` | mark all private messages of a user read (`ExecuteSql`) | y | n | `IPrivateMessageStore.MarkAllReadAsync` |
   | `Services/Admin/MaintenanceService.cs`, `IDbAccessExtensions` (Types) | DB size, version, re-index, shrink, recovery mode, fragmentation, run SQL | n | y | 50-12 |
   | `Services/InstallService.cs`, `UpgradeService.cs`, `IDbInformation.CreateViews/CreateIndexViews` | schema, views, upgrade steps | n | y | 50-04 |

   `Sql.In(...)` in the criteria of the services (notifications, tags) needs nothing: the generic EF store
   translates it (50-06).
2. **Moved, not rewritten** (step 2): each query became a store method. The OrmLite store has the old code unchanged,
   and the EF store has it as LINQ. The services only call the repository. The service code in `YAFNET.Core` no
   longer calls `DbAccess` outside install, upgrade and maintenance.
3. **No `IYafSqlDialect` yet** (steps 3 and 4). Nothing outside the DB tools and the schema needs SQL text. An empty
   dialect interface would only be a guess at its methods, so it comes with its first users:
   - 50-12: the DB tools (size, version, re-index, ...) as named methods per provider;
   - 50-04: view creation (`IDbInformation.CreateViews/CreateIndexViews`) goes into the migrations.
4. **LIKE.** OrmLite writes `Contains`/`StartsWith`/`EndsWith` as a plain `column like '%value%'`, with the value
   unchanged and no `upper()` (checked on PostgreSQL). EF's translation has the same case-sensitive result, so the
   string filters need no rewrite. `Service_Queries` checks it with mixed-case names.
5. **Bug fixed:** the "mark the private messages read" option of the test data page wrote unquoted column names
   (`Flags`, `ToUserId`), so it failed on PostgreSQL. The OrmLite store now quotes them like its other updates, and
   the EF version uses `ExecuteUpdate`. The fix changes behaviour only on the admin's test data page.
6. **Tests:** `CoreStoreParityTests.Service_Queries` covers every new store method on both engines: the filters,
   paging and sorts of the user lists, empty results, and the writes before the counts. The harness now records only
   the repository events of the run's own async flow (`RecordingHandler.InRun`). A background task of the forum
   (for example one that logs a connection the database copy closed) no longer shows up as an extra `EventLog.New`.
