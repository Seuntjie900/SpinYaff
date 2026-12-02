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
