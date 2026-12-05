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

## Implementation notes (SQL Server, MySQL/MariaDB)

SQLite is not done (see the end). SQL Server and MySQL each have a provider project, a baseline, the parity harness and
the upgrade tests. The docker images `mcr.microsoft.com/mssql/server` and `mariadb` were pulled for this
(containers `yaf-upgrade-mssql` on port 8012 and `yaf-upgrade-mariadb` on port 8013, the ports of the upgrade tests).

1. **Provider projects:**
   - `YAFNET.Data.EF.SqlServer`: `Microsoft.EntityFrameworkCore.SqlServer` 10.0.15, with Microsoft.Data.SqlClient
     8.0.0, the version of OrmLite.
   - `YAFNET.Data.EF.MySql`: Oracle's `MySql.EntityFrameworkCore` 10.0.12 with MySql.Data 26.10.0. Pomelo stops at
     EF Core 9, so it is not an option for EF Core 10.
   - Each has the `IYafDbProvider` (the provider name is the one of the OrmLite provider, so `DataEngineStores` picks
     it from `BoardConfiguration.ConnectionProviderName`), the Autofac module, the design-time factory, the baseline
     and `Migrations/Scripts/Baseline.Views.sql`/`Baseline.Drop.sql`.
   - `ConfigureModel` gives the column types of the OrmLite dialect:
     - SQL Server: `nvarchar(max)` / `nvarchar(4000)` (default length), `datetime`, short and byte columns as `int`.
       Defaults are written as plain values (`DEFAULT 1`, not `CONVERT([bit],(1))`). Unique indexes have no NULL
       filter: an OrmLite unique constraint treats NULL as a value.
     - MySQL: `longtext`, `nvarchar(n)` (OrmLite's NVARCHAR, which MySQL and MariaDB store as utf8mb3; the tables and
       the text columns are utf8mb4), `nvarchar(255)` for the default length, `tinyint(1)`, `int` for short and byte,
       `blob`, `char(36)`, `datetime`, plain defaults. The topics get Migration01's `TEXT` subject and
       `utf8mb4_unicode_ci` in `Baseline.Views.sql`, the same statements as OrmLite.
     - Both read and write the dates as UTC, like OrmLite (`DateStyle = Utc`).
   - Views: the SQL Server views are schema-bound, with the three unique clustered indexes of
     `SqlServerDbInformation.CreateIndexViews`. The MySQL views are the definitions MariaDB keeps of the OrmLite ones.
   - **MariaDB and the Oracle provider:** the migration lock is `GET_LOCK(name, -1)`. MySQL reads -1 as no timeout;
     MariaDB returns NULL, and its INT result fails the provider's cast to long. `MySqlMigrationLockInterceptor`
     rewrites the timeout to a day and widens the result. The provider's history repository is internal, so it can't
     be replaced.
   - No database full-text search for SQL Server or MySQL (`FullTextSearch => null`): Lucene stays the search there,
     as the 50-11 table allows.
2. **Maintenance (50-12):** `SqlServerMaintenanceSql` and `MySqlMaintenanceSql` have the statements of the dialects.
   - SQL Server: version, size, fragmentation, `DBCC SHRINKDATABASE`, `DBCC DBREINDEX` per table of the model, and
     the recovery mode.
   - MySQL: `OPTIMIZE TABLE` for shrink and re-index, on the tables of the qualifier. This uses the new
     `IYafMaintenanceSql.TablesQuery`, and the store reports the errors per table.
   - The store skips repeated column names in a fragmentation row, as OrmLite's dictionary rows do (SQL Server).
3. **Fixes in the EF stores found on SQL Server:**
   - `EfUserStore.LazyDataAsync` and `EfMessageHistoryStore.List`: `?? default` on a date became
     `COALESCE(x, '0001-01-01')` in SQL, which SQL Server's `datetime` rejects. The NULL is now replaced in C#.
   - `EfDatabaseSchemaStore.TestConnection` opens the connection itself, outside the execution strategy. A missing
     database counts as a transient error on SQL Server, and the retries took minutes and wrapped the message.
4. **Regression fixed:** `YAF-SqlServer.csproj` had lost its `YAFNET.Data.SqlServer` reference in 2921de05c (10-02).
   The SQL Server forum had no OrmLite provider, and the UpgradeTests did not build (Microsoft.Data.SqlClient
   missing). It is back, with `YAFNET.Data.EF.SqlServer`. `YAF-MySql.csproj` references `YAFNET.Data.EF.MySql`.
5. **Parity harness:** `Tests/YAFNET.Tests.EfParity` runs on the provider of `YAF_TEST_PROVIDER` (`PostgreSQL`,
   the default, or `SqlServer` or `MySql`). The provider code is in `TestInfrastructure/DatabaseServer.cs`
   (database copy, schema facts, snapshot restore per provider). The expected differences are per provider
   (`expected-differences.<Provider>.json`), and `YAF_TEST_KEEP_DATABASES=1` keeps the databases of a run. The
   full-text search tests are PostgreSQL only.
   - SQL Server, accepted differences:
     - OrmLite has unique constraints where EF has unique indexes (as on PostgreSQL);
     - OrmLite's single-column primary keys have system names (`PK__yaf_X__hash`), EF's are `PK_yaf_X`;
     - the OrmLite `yaf_Migration` table.
   - MySQL: only the `yaf_Migration` table (in MySQL a unique constraint is an index).
   - Both: the legacy columns of an upgraded 3.2.19 database, as on PostgreSQL.
6. **Upgrade tests on the EF engine** (`Data__Engine=EF`):
   - SQL Server 3.2.19 passes. Its schema list is `3.2.19-SqlServer.schema.EF.txt`, because the EF new install has
     unique indexes. `UpgradeTests.CompareSchemaAsync` uses a `.EF` list when one exists.
   - **Not working: the SQL Server upgrades from 1.x/2.x on the EF engine** (1.9.1, 1.9.6.1, 2.2.4.15, 2.3.1.16).
     The legacy OrmLite migrations (Migration82 and others) call repositories, which on the EF engine are EF
     stores. These run before the schema is at the baseline: tables are missing, and the columns are tinyint or
     smallint where the model has int. Also, 1.9.1's membership migration uses `LegacyUser`, which is not in the
     EF model.
     - Upgraded old databases also keep drift that OrmLite tolerates but EF's strict reader does not:
       `yaf_GroupMedal.SortOrder` / `yaf_UserMedal.SortOrder` stay tinyint (`*-SqlServer.schema.txt`).
     - This is the open 50-04 point: the legacy upgrade has to run on OrmLite (`YAFNET.Data.Legacy`), and the old
       databases have to be brought to the baseline types, or there must be a cut-off release.
     - On the OrmLite engine all five upgrades pass.
7. **Not done:**
   - **SQLite.** EF supports only Microsoft.Data.Sqlite, so the two SQLite variants merge. It needs its own
     baseline, connection settings and harness provider.
   - The backup providers still use their own connections (`IDbBackupProvider`, 50-14).
8. **Test status (2026-12-05):**
   - Parity, SQL Server (2022, docker): 65 passed, 9 skipped (full-text search), 0 failed.
   - Parity, MySQL (MariaDB 12.2, docker): all passed apart from the 9 skipped search tests. The run was split in
     two because a full run takes over an hour.
   - Parity, PostgreSQL: 73 of 74 pass. `CoreStoreParityTests.Topic_Writes` sometimes counts 2 more `EventLog`
     rows (timing); it passed on two reruns.
   - Upgrade tests:
     - SQL Server: 5/5 on OrmLite; on EF, 3.2.19 passes and the 1.x/2.x releases fail (point 6);
     - MySQL 3.2.19: passes on both engines.
   - Unit tests: 2692 passed and 29 failed, the same as before this part (the known Lucene tests).
   - The 5 web projects build.
