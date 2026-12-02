# 50-13 – SQL Server, MySQL, SQLite

Repeat per provider, after PostgreSQL runs fully on EF. Each provider is its own set of PRs.

1. Provider project `YAFNET.Data.EF.<Provider>`: `UseYaf<Provider>()`, conventions (text column
   types, identity strategy, case sensitivity/collation notes), view SQL (from
   `<Provider>DbInformation.CreateViews`), `IYafSqlDialect`, backup provider, design-time factory.
2. Baseline migration for the provider (50-04 rules), hand-edited for qualifier/schema names.
3. Schema parity test (50-03) against the OrmLite install for that provider (docker-compose `*-test.yml` exist).
4. Run the store parity suite (50-06) with that provider.
5. Upgrade tests for that provider's snapshots.
6. Optional database full-text search (50-11 table).

## Provider notes

- **SQL Server**: `nvarchar(max)` for `MaxTextUnicode`. `DatabaseOwner` schema (`dbo`).
  The upgrade path from 1.x/2.x is SQL Server only, so the legacy handover (50-04) is tested here most.
- **MySQL/MariaDB**: provider choice (Pomelo vs Oracle `MySql.EntityFrameworkCore`). Pick what
  supports the EF Core version in use. Index length limits on `utf8mb4` (`varchar(255)` indexed
  columns). The upgrade tests use MariaDB, so test both if both are supported.
- **SQLite**: two variants exist today: `YAFNET.Data.Sqlite` uses **System.Data.SQLite.Core**
  and `YAFNET.Data.Sqlite.Data` uses **Microsoft.Data.Sqlite** (the same split exists in the
  ServiceStack fork). EF Core's SQLite provider supports Microsoft.Data.Sqlite only, so the two
  variants merge into one EF SQLite provider. Keep the `YAF-Sqlite`/`YAF-SqliteData` web
  projects pointing at the same provider, or drop one, and document it. SQLite `ALTER TABLE`
  limits: EF rebuilds tables in migrations. Fine. Test with the unit-test `TestDatabase`
  (it is SQLite), which then also moves to EF.
