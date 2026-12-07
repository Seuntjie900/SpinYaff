# 50-04 – Schema migrations with EF Core

## Requirements

- New installs create the schema with EF migrations.
- Existing databases (YAF 1.x/2.x/3.x/4.x, see `UpgradeService.UpgradeAsync`) still upgrade.
- The object qualifier (`yaf_`) and schema are configurable at runtime.
- Each provider has its own migrations (EF migrations are provider-specific).

## Design

1. **Baseline migration** `0001_Baseline` per provider = the schema after `Migration1008`
   (the current `Registry` db version). It is generated from `YafDbContext` and then hand-edited:
   - every table/index/FK name goes through a helper: `migrationBuilder.CreateTable(name: Q("Topic"), schema: S, …)`,
     where `Q()`/`S` come from a static `YafMigrationNames` initialized from `BoardConfiguration` before
     `Migrate()` runs. Migration classes are code, so this works. Add a unit test that fails if a
     migration contains a literal `"yaf_` string.
   - views (`vaccess*`), and anything else `IDbInformation.CreateViews`/`CreateIndexViews` creates,
     via `migrationBuilder.Sql(...)` from embedded per-provider SQL files.
   - seed data that the installer writes (default board, roles, access masks, BBCodes, …)
     **stays in `InstallService`** (C# code with services). Migrations only hold schema.
2. **History table** per qualifier: `options.MigrationsHistoryTable(Q("__EFMigrationsHistory"), S)`,
   so two forums with different qualifiers can share one database.
3. **Upgrade handover** in `UpgradeService.UpgradeAsync`:
   ```
   if database has no EF history table:
       if Registry db version < CurrentLegacyVersion: run the legacy OrmLite upgrade (YAFNET.Data.Legacy) as today
       insert '0001_Baseline' into the EF history table (do not run it)
   context.Database.Migrate()         // applies everything after the baseline
   ```
   The `Registry` "version" value keeps being written for compatibility.
4. **Legacy upgrade code** (`Migration80…1008`, `MembershipMigration`, 1.x/2.x paths) moves to
   `YAFNET.Data.Legacy` and keeps OrmLite **only for that purpose**. Decide a cut-off release:
   after it, upgrading a pre-EF database means installing the last OrmLite release first. At that
   point `YAFNET.Data.Legacy` and OrmLite can be removed (50-14). Document this in `CHANGES.md`/`BUILDING.md`.
5. New schema changes from other workstreams (30-04 `GroupPageAccess`, 30-08 `ExternalLink`,
   40-02 `Activity` columns, 40-03 `UserNotificationPreference`, 40-08 outbox) go in **both**
   places while both engines are live: an OrmLite `MigrationNNNN` and an EF migration. Or,
   better, schedule those parts after 50-04 for PostgreSQL. Make this choice per part when it
   starts, and note it in the part file.
6. Running migrations: at startup through the existing upgrade flow (the admin sees the upgrade
   page), never with `EnsureCreated`. Provide `dotnet ef` design-time factory
   (`IDesignTimeDbContextFactory`) per provider project for generating new migrations.

## Tests

- 50-03 parity passes for "baseline via EF" vs "OrmLite install".
- Upgrade tests (`YAFNET.Tests.UpgradeTests`): every existing snapshot (1.x, 2.x, 3.2.19 PostgreSQL)
  upgrades and then has the EF baseline stamped. The forum works (UI smoke).
- Qualifier test: install twice in one database with `yaf_` and `site_`, both work.

## Implementation notes (PostgreSQL)

1. **Baseline:** `YAFNET.Data.EF.PostgreSQL/Migrations/<timestamp>_Baseline.cs`, generated with `dotnet ef migrations add`
   from the current model. That is the schema after `Migration1012`, the last OrmLite migration today, not 1008.
   - **Names at runtime, by placeholder** (instead of a `Q("Topic")` call in every name). The design-time factory
     (`PostgreSqlDesignTimeFactory`) builds the model with the qualifier `{YafQ}`. The generated code then has
     `"{YafQ}Topic"`, `"{YafQ}Topic_pkey"`, `FK_{YafQ}...`, and the lower-case `{yafq}` where the PostgreSQL names
     lower-case the qualifier (composite keys, unique constraints).
   - The base class `YafMigration` (`YAFNET.Data.EF/Migrations`) rebuilds the operations each time and puts in the
     forum's names (`YafMigrationNames.Current`, set by `YafMigrator.Migrate` from the context's `YafDbNames`):
     - every string of every operation, column and constraint: `{YafQ}` → qualifier, `{yafq}` → lower-case qualifier;
     - the schema, when the forum has one, also in front of the quoted names in SQL.

     The generated code needs no hand edits, apart from the base class and the two view calls. A new migration is
     generated the same way.
   - **Views:** `Migrations/Scripts/Baseline.Views.sql` (embedded) holds the five `vaccess*` views as the OrmLite
     installer creates them (`pg_get_viewdef` of a new install). `Baseline.Drop.sql` drops them before the tables in
     `Down`.
   - The model snapshot has the placeholder names, so they never match a forum's model. `UseYaf` ignores
     `PendingModelChangesWarning`; `MigrationTests` checks the placeholder model has no pending changes instead.
   - **Column order:** EF puts the key columns first, OrmLite keeps the order of the class properties. The model sets
     the column order of every property to its place in the class (`YafDbContext.OnModelCreating`), so the migrations
     create the tables with the columns of a new OrmLite install, in the same order (`select *` and the row
     comparisons see the order).
2. **History table** per qualifier: `{qualifier}__EFMigrationsHistory` (configured in 50-05), and the migrations
   assembly is the provider assembly.
3. **Engine-neutral seam:** `IDatabaseSchemaStore` (Types) has two methods:
   - `Create()`, called by `InstallService.InitializeDatabase`;
   - `CompleteUpgrade()`, called by `UpgradeService.UpgradeAsync` after the OrmLite upgrade steps (`Migrate(prevVersion)`)
     and before the 1.x steps that use the current models.

   It resolves by engine like the other stores (`Data:Engine`, or `Data:Stores:IDatabaseSchemaStore`).
   - `OrmLiteDatabaseSchemaStore`: the old code, unchanged (OrmLite migrations from `Migration01`, then drop and create
     the views). `CompleteUpgrade` does nothing.
   - `EfDatabaseSchemaStore`:
     - `Create` runs the migrations. If the tables of an OrmLite install are there and there is no EF history (an
       install that is continued), it marks the baseline as applied first.
     - `CompleteUpgrade` marks the baseline as applied for a database without EF history, then runs the migrations
       after it (step 3 of the design).
     - "No EF history" means no applied migration (`GetAppliedMigrations`), not the history repository's `Exists()`:
       Npgsql's is always true, it creates the table and catches the error.

   The `Registry` "version" value is still written.
4. **Not done here, on purpose:**
   - **Moving the legacy upgrade to `YAFNET.Data.Legacy`** and the **cut-off release**. Both are a release decision:
     after which version must a pre-EF database first be upgraded with the last OrmLite release? The legacy
     migrations stay in `YAFNET.Core/Migrations` until that is decided. They belong with 50-14, which removes OrmLite.
     `CHANGES.md`/`BUILDING.md` get the cut-off then.
   - **Item 5 (schema changes of other workstreams):** while both engines are live, a schema change needs an OrmLite
     `MigrationNNNN` and an EF migration. Also, `UpgradeService.CreateTablesIfNotExists` creates missing tables with
     OrmLite before the upgrade steps, so a table that only an EF migration creates must be skipped there, or the EF
     migration must use `IF NOT EXISTS`.
   - **SQL Server, MySQL, SQLite:** their EF providers come in 50-13. Each gets its own baseline with the same
     placeholder approach and its views SQL.
5. **Existing limit found:** two forums with different qualifiers cannot share one PostgreSQL schema. The OrmLite
   index names have no qualifier (`idx_achievement_boardid`), and an index name is unique per schema. The baseline
   keeps the OrmLite names (schema parity), so the EF migrations have the same limit. Separate schemas or databases
   work. Adding the qualifier to the index names would rename every index: a follow-up decision. The qualifier test
   therefore checks another qualifier in its own database.
6. **Bug found and fixed: the event log wrote itself without end on the EF engine.** `DbLogger` writes every
   message logged inside an `EventLog` scope. On the EF engine its own insert makes EF log `Executed DbCommand` in
   the same scope, so each entry wrote another one, until the process ran out of memory (the first "YAF.NET Upgraded"
   entry of an upgrade was enough). OrmLite logs nothing, so it never happened before. `DbLogger.Log` now skips the
   messages logged while it writes an entry (an `AsyncLocal` flag). No change on OrmLite.
7. **Tests** (`Tests/YAFNET.Tests.EfParity`):
   - `SchemaParityTests`:
     - the EF database is created by the migrations, so the views are compared too;
     - new: a 3.2.19 snapshot upgraded on the EF engine has the schema of the OrmLite upgrade, and every migration is
       marked applied;
     - new: the tables of the migrations have the columns of a new install in the same order (the snapshot leaves the
       order out; the history tables of both engines are not compared).
   - `MigrationTests`:
     - the model has no change missing from the migrations;
     - the migrations have no literal `yaf_`, and every migration is a `YafMigration`;
     - another qualifier (`Ab1_`, mixed case) gets the same schema;
     - the baseline can be reverted.
   - `EngineInstallParityTests` now installs the EF side through the migrations (the rows are still compared).
   - Generating a migration: `dotnet ef migrations add <Name> -p YAFNET.Data/YAFNET.Data.EF.PostgreSQL -s
     YAFNET.Data/YAFNET.Data.EF.PostgreSQL -o Migrations`. The provider project references
     `Microsoft.EntityFrameworkCore.Design` with `PrivateAssets=all`, so it does not reach the forum.

## Implementation notes (1.x/2.x upgrades on the EF engine, no cut-off release)

Decision: no cut-off release. A 1.x/2.x/3.x forum still upgrades in one go on either engine. The legacy steps run on
OrmLite until the database has the schema of the EF baseline, then the EF migrations take over.

1. **The handover** (`UpgradeService.UpgradeAsync`):
   - `UpgradeLegacyAsync` holds every legacy step: `CreateTablesIfNotExists`, `Migration80`…`94`, `MembershipMigration`,
     the role fixes, the OrmLite migrations `1000`…`1012`, and the 1.x steps `Migration30` and the topic subjects
     (`< 42`).
   - It runs inside `DataEngineScope.Use(DataEngines.OrmLite)`. Every store a repository hands out in it is an
     OrmLite store, whatever `Data:Engine` says. That includes the identity stores, which go through the
     repositories.
   - Then `IDatabaseSchemaStore.CompleteUpgrade`: on EF it stamps the baseline and runs the later migrations, on
     OrmLite it does nothing. Then the steps that need the current schema: the BBCode and spam word import, the
     version, the log.
   - Before this, the legacy steps used EF stores on a schema older than the baseline: missing tables, SMALLINT columns,
     and `LegacyUser`, which is not in the EF model. That is why the 1.x/2.x upgrades failed on EF.
   - The 1.x steps (`Migration30`, the topic subjects) now run before `CompleteUpgrade` instead of after it. On
     OrmLite that changes nothing, because `CompleteUpgrade` is empty there.
2. **`DataEngineScope`** (`YAFNET.Core/Data/DataEngines.cs`):
   - an `AsyncLocal` engine override, read by `DataEngineStores.EngineOf`/`Resolve`;
   - `BasicRepository` keys its store cache by (store type, scope engine), so a repository keeps its configured
     store outside the scope;
   - unit test: `DataEngineSelectorTests.A_Scope_Uses_The_Stores_Of_Its_Engine`.
3. **The column types of 1.x/2.x** (`Migrations/LegacySchemaAlignment.WidenSmallIntegerColumns`, the last legacy
   step):
   - The upgraded SQL Server databases keep SMALLINT/TINYINT columns where a new install has INT:
     - SMALLINT: `SortOrder` of `AccessMask`, `Category`, `Forum`, `Group` and `Rank`, and `Topic.Priority`;
     - TINYINT: `GroupMedal.SortOrder` and `UserMedal.SortOrder`.
   - OrmLite reads either; EF's SqlClient reader throws (`Int16` is not `Int32`).
   - Every such column that a model maps becomes INT, keeping its nullability, its default constraint and its indexes
     (they are dropped and created again with the same definition). Legacy columns that no model maps are left alone.
   - SQL Server only, and it runs on every upgrade: a database upgraded earlier on OrmLite is fixed when it next
     upgrades. A new install has none of these columns, so there it does nothing.
   - **Behaviour change on OrmLite:** the upgraded old databases now have INT columns. Their schema lists
     (`1.9.6.1`/`2.2.4.15`/`2.3.1.16-SqlServer.schema.txt`) lose the two medal `SortOrder` lines. The SMALLINT
     columns were never in the lists, because OrmLite's schema diff treats them as INT.
4. **Item 5, schema changes after the baseline:**
   - `Migration1012` is the schema of the baseline. `CreateTablesIfNotExists` lists the tables of the baseline only.
   - A later schema change is an EF migration, plus, while OrmLite is an engine, an OrmLite migration after `1012` in
     `UpgradeService.Migrate`. That OrmLite migration runs on the OrmLite engine only
     (`DataEngineStores.EngineOf<IDatabaseSchemaStore>(…) == DataEngines.OrmLite`): on EF the change comes from the EF
     migration, and the legacy steps must end at the baseline.
   - The new tables of such a change are created by its two migrations, never by `CreateTablesIfNotExists`. So an EF
     migration never finds its table already created by OrmLite, and needs no `IF NOT EXISTS`.
   - The rule is in a comment at the end of `Migrate`. No part has needed such a change yet. 40-08 (outbox) will be
     the first.
5. **Where the legacy code lives:**
   - It stays in `YAFNET.Core/Migrations` (no `YAFNET.Data.Legacy` project). The legacy steps use the Core services:
     the repositories, the identity helpers, `BoardContext` and the upgrade service.
   - A separate project would need those through new seams, or would make Core and the project reference each other.
     The scope gives the same result: the legacy code runs only on OrmLite.
   - OrmLite stays in the tree for it until a later release decides to drop the 1.x/2.x upgrade path (50-14).
6. **Upgrade tests on the EF engine** (`Data__Engine=EF`):
   - All five SQL Server releases pass (1.9.1, 1.9.6.1, 2.2.4.15, 2.3.1.16, 3.2.19).
   - Each has a `.EF` schema list (`<release>-SqlServer.schema.EF.txt`). It is the OrmLite list plus the 28 lines of
     the EF new install, which has unique indexes where OrmLite has unique constraints (the same as for 3.2.19,
     50-13).
7. **Test status (2026-12-07):**
   - Upgrade tests on EF (`Data__Engine=EF`): all 5 SQL Server releases pass. 1.9.1 once failed in its new-install
     half, on an aborted request after about 2 minutes, and passed on the rerun.
   - Upgrade tests on OrmLite: 9/9 (the five SQL Server releases, 3.2.19 on SQLite, MySQL and PostgreSQL, and the
     ASP.NET membership upgrade).
   - EfParity on PostgreSQL: the schema, migration and install fixtures pass, 11/11.
   - Unit tests: 2693 passed and 29 failed, the known Lucene tests, the same as before.
   - The 5 web projects build.
