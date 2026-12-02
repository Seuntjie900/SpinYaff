# 50 – Entity Framework Core data layer (PostgreSQL first)

## Current state (commit 74edac319)

- ServiceStack **OrmLite** (an in-tree fork in `yafsrc/ServiceStack`, with YAF-specific
  additions such as `OrmLiteSchemaDiff`, `[FullTextIndex]`, fixes for `DropIndex`, …).
- Provider projects `YAFNET.Data/YAFNET.Data.{SqlServer,PostgreSQL,MySql,Sqlite,Sqlite.Data}`:
  `*DbAccess`, `*DbInformation` (connection info, **views** `vaccess*` as raw SQL, index views),
  `*DbBackupProvider`, dialect provider override, naming strategy
  (`YafNamingStrategyBaseOverride`: table = `DatabaseObjectQualifier` + model name, except
  `Roles`/`UserRoles`. Columns = property names, quoted).
- 62 models in `YAFNET.Types/Models` with **ServiceStack attributes**: `[Required]` 263,
  `[StringLength]` 129, `[References]` 80 (FKs), `[Default]` 58, `[AutoIncrement]` 45,
  `[Alias]` 52, `[Index]` 40, `[Ignore]` 37, `[CustomField(MaxTextUnicode)]` 21,
  `[CompositePrimaryKey]` 19, `[UniqueConstraint]` 13, `[Reference]` 7 (navigation loads),
  `[Compute]` 1. Plus `Identity/AspNet*` and the `vaccess*` view models.
- Generic repository: `IRepository<T>` (`DbAccess`, `BoardID`, events) + generic operations as
  extensions in `YAFNET.Core/Extensions/IRepositoryExtensions.cs` (Insert, Update, `UpdateOnly(() => new T{…}, where)`,
  `UpdateAdd`, Delete by expression, Upsert, BulkInsert, Get/GetPaged/Count/Exists, …). Writes fire
  `FireNew/FireUpdated/FireDeleted` repository events (cache invalidation).
- Domain queries: `YAFNET.Core/Model/*RepositoryExtensions.cs` (~53 files. Message 1.9k,
  Topic 1.6k, User 1.4k, Forum 1.0k, Board 0.6k lines), using `SqlExpression<T>`, `db.Connection.Select/SelectMulti`,
  raw SQL fragments built with `expression.Column<T>(…)`, `OrmLiteConfig.DialectProvider.GetQuotedValue`.
  `DataBroker` (`GetPageLoad`, called on **every request**, `BoardLayoutAsync`, `ActiveUserLazyDataAsync`).
- Schema lifecycle: install = `Migrator(typeof(Migration01))` + `CreateTablesIfNotExists`.
  Upgrade = `UpgradeService.UpgradeAsync` running `Migration80…1008`, `MembershipMigration`, the
  1.x/2.x upgrade code, with heavy OrmLite schema APIs (`ColumnExists` 123, `AddColumn` 80,
  `AlterColumn` 67, `CreateTableIfNotExists` 60, …).
- Identity stores: `YAFNET.Core/Identity/{UserStore,RoleStore}.cs` over OrmLite.
- Search: **Lucene.Net** (`Services/Search.cs`) with an index on disk, fed by
  `UpdateSearchIndexTask` (reads messages through the repositories). Database-independent.
- Tests: `YAFNET.Tests` (SQLite `TestDatabase`), `YAFNET.Tests.UpgradeTests` (real upgrade
  snapshots per DB in docker), `YAFNET.Tests.UITests`, docker-compose `*-test.yml` per provider.
- `yafsrc/YAFNET.Data.EFCore` exists with only `bin/obj` (a leftover experiment). Delete it or reuse the name.

## Strategy: strangler fig, one provider first

1. **Do workstream 20 first** (at least the posting/query/account areas). After it, data access
   only happens in services + `Model/*`, not in 97 pages.
2. Put a **data-access seam** in place without changing behaviour (50-01): every
   `Model/*RepositoryExtensions` method forwards to an interface (`ITopicData`, …) with an
   OrmLite implementation (the moved code).
3. Build the EF model, verify it against the OrmLite schema on PostgreSQL (50-02, 50-03).
4. Implement EF versions of the data interfaces **one area at a time**, switched per interface
   by configuration (`Data:Engine:Topic = EF`), with **parity tests** that run the same scenario
   against both engines on the same seeded database (50-06..50-09).
5. When everything runs on EF for PostgreSQL: the migrations story (50-04), identity (50-10),
   search (50-11), admin tools (50-12).
6. Other providers (50-13), then remove OrmLite (50-14).

## Projects

| Project | Content |
|---|---|
| `YAFNET.Data.EF` (new; ref: Types, `Microsoft.EntityFrameworkCore.Relational`) | `YafDbContext`, entity configurations, naming conventions, interceptors, EF data implementations, generic repository |
| `YAFNET.Data.EF.PostgreSQL` (new; `Npgsql.EntityFrameworkCore.PostgreSQL`) | `UseYafPostgreSql()`, migrations assembly, view SQL, full-text search, backup provider, `DbInformation` |
| later `YAFNET.Data.EF.SqlServer`, `.MySql` (Pomelo or Oracle provider, check .NET 10 support at that time), `.Sqlite` | the same per provider |
| `YAFNET.Data.Legacy` (renamed from the OrmLite bits in Core) | OrmLite migrations for upgrading **old** databases (50-04) |

## Parts

| Part | File |
|---|---|
| 50-01 | [50-01-data-seam.md](50-01-data-seam.md): interfaces in front of `Model/*` (OrmLite implementation, no behaviour change) |
| 50-02 | [50-02-dbcontext-model.md](50-02-dbcontext-model.md): `YafDbContext`, fluent mapping of the 62 models + views, naming/qualifier |
| 50-03 | [50-03-schema-parity.md](50-03-schema-parity.md): schema comparison test OrmLite vs EF on PostgreSQL |
| 50-04 | [50-04-migrations.md](50-04-migrations.md): EF migrations, baseline, upgrade handover, object qualifier |
| 50-05 | [50-05-infrastructure.md](50-05-infrastructure.md): context lifetime, DI, connection config, transactions, events/caching interceptor, logging |
| 50-06 | [50-06-generic-repository.md](50-06-generic-repository.md): generic operations (`UpdateOnly`, `UpdateAdd`, Upsert, paging…) on EF + engine switch |
| 50-07 | [50-07-port-small-repositories.md](50-07-port-small-repositories.md): port the small/simple repositories |
| 50-08 | [50-08-port-core-repositories.md](50-08-port-core-repositories.md): Forum, Topic, Message, User, Board, Active/PageLoad (`DataBroker`) |
| 50-09 | [50-09-raw-sql.md](50-09-raw-sql.md): `DbAccess.Execute` / raw SQL inventory and dialect service |
| 50-10 | [50-10-identity.md](50-10-identity.md): Identity stores on EF |
| 50-11 | [50-11-full-text-search.md](50-11-full-text-search.md): keep Lucene, add PostgreSQL full-text provider |
| 50-12 | [50-12-admin-db-tools.md](50-12-admin-db-tools.md): install, backup/restore, RunSql, ReIndex, DB info |
| 50-13 | [50-13-other-providers.md](50-13-other-providers.md): SQL Server, MySQL, SQLite |
| 50-14 | [50-14-remove-ormlite.md](50-14-remove-ormlite.md): remove OrmLite and ServiceStack |
| 50-15 | [50-15-extension-data.md](50-15-extension-data.md): data access for custom extensions |
