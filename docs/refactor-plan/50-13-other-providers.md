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

SQL Server and MySQL each have a provider project, a baseline, the parity harness and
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
   - **The SQL Server upgrades from 1.x/2.x on the EF engine** (1.9.1, 1.9.6.1, 2.2.4.15, 2.3.1.16) first failed:
     the legacy steps called EF stores before the schema reached the baseline (missing tables, SMALLINT/TINYINT
     columns, `LegacyUser` not in the EF model). Fixed later in 50-04 ("1.x/2.x upgrades on the EF engine"): the
     legacy steps run on OrmLite, the small integer columns become INT, and every release has a `.EF` schema list.
     All five pass on both engines.
7. **Not done:**
   - SQLite: done afterwards, see "Implementation notes (SQLite)".
   - The backup providers still use their own connections (`IDbBackupProvider`, 50-14).
8. **Test status (2026-12-05):**
   - Parity, SQL Server (2022, docker): 65 passed, 9 skipped (full-text search), 0 failed.
   - Parity, MySQL (MariaDB 12.2, docker): all passed apart from the 9 skipped search tests. The run was split in
     two because a full run takes over an hour.
   - Parity, PostgreSQL: 73 of 74 pass. `CoreStoreParityTests.Topic_Writes` sometimes counts 2 more `EventLog`
     rows (timing); it passed on two reruns.
   - Upgrade tests:
     - SQL Server: 5/5 on OrmLite; on EF, 3.2.19 passed and the 1.x/2.x releases failed (point 6, fixed in 50-04);
     - MySQL 3.2.19: passes on both engines.
   - Unit tests: 2692 passed and 29 failed, the same as before this part (the known Lucene tests).
   - The 5 web projects build.

## Implementation notes (SQLite)

1. **One EF provider for both variants:** `YAFNET.Data.EF.Sqlite` (`Microsoft.EntityFrameworkCore.Sqlite` 10.0.15).
   - The Autofac module registers `SqliteYafDbProvider` twice, under the provider names of both OrmLite variants
     (`System.Data.SQLite` for `YAF-Sqlite`, `Microsoft.Data.Sqlite` for `YAF-SqliteData`). Both web projects keep
     their OrmLite provider and reference the EF one; `Data:Engine=EF` switches them like the other databases.
   - EF always uses Microsoft.Data.Sqlite. In `YAF-SqliteData` NuGet resolves Microsoft.Data.Sqlite(.Core) 11.0.0 for
     both engines (EF needs 10.0.15 or later, no downgrade warning).
   - The connection string keeps only the keywords Microsoft.Data.Sqlite knows (`Version=3` of the System.Data.SQLite
     strings is dropped) and turns the foreign keys off unless it sets them, as the OrmLite provider of
     Microsoft.Data.Sqlite does (YAF deletes rows in an order that depends on that).
2. **Column types and values of the OrmLite dialect** (`ConfigureModel`):
   - `NVARCHAR(n)`, `NVARCHAR(8000)` for the default length, `NVARCHAR(1000000)` for max text;
   - `VARCHAR(8000)` for dates, which are stored as text `yyyy-MM-dd HH:mm:ss.FFFFFFFZ` (UTC; a date of kind
     Unspecified is taken as UTC, like OrmLite's `DateStyle = Utc`);
   - text without a time zone (OrmLite SQL literals, `CURRENT_TIMESTAMP`) is read as UTC;
   - the Guid (`AspNetUsers.ApplicationId`) is the 16-byte BLOB of System.Data.SQLite in a `CHAR(36)` column.
   - The date arithmetic of the EF stores runs in C# and is passed as parameters, so the text dates compare as text.
3. **Baseline** with `Baseline.Views.sql` and `Baseline.Drop.sql`, the views of the OrmLite install with `{YafQ}`.
   The migrations tests (another qualifier, revert, no pending model changes, no literal qualifier) pass.
4. **Case of `Contains`/`StartsWith`/`EndsWith`:** EF's SQLite provider translates them to `instr`/`substr`, which
   tell upper and lower case apart; OrmLite used `LIKE`, which in SQLite does not (ASCII letters). The provider adds a
   method translator (`SqliteLikeTranslator`, an options extension) that writes them as `LIKE` with the wildcards
   escaped (`^`, as OrmLite). Without it the user search of the admin found nothing for "PARITY" in
   "friend@parity.test". The other providers are unchanged.
5. **Maintenance:** `SqliteMaintenanceSql` has the statements of the OrmLite dialect: `sqlite_version()`, the size from
   `pragma_page_count`/`pragma_page_size`, `VACUUM` and `REINDEX`. Fragmentation and recovery mode are "Not Supported
   by SQLite Server" on both engines. Differences users can see in the admin pages:
   - the version is the one of the SQLite library of each engine (EF: e_sqlite3 3.53.x, System.Data.SQLite 1.0.119:
     3.46.x);
   - the text of an error in "Run SQL" is worded by the library (`SQLite Error 1: 'no such table: x'.` instead of
     `SQL logic error no such table: x`).
6. **Concurrency:** no change for users.
   - Microsoft.Data.Sqlite retries a locked database (SQLITE_BUSY) until the command timeout (the board's
     `SqlCommandTimeout`) and pools connections by default; OrmLite on System.Data.SQLite needed the busy timeout,
     pooling and `SqliteDbAccess`'s retries.
   - The WAL journal mode is stored in the database file. `SetSqliteDialectEvent` (OrmLite) sets it at startup, which
     still runs on the EF engine while the OrmLite provider is referenced. 50-14 moves it to the EF provider.
7. **Full-text search:** no database search on SQLite (`FullTextSearch => null`, like SQL Server and MySQL); the search
   stays Lucene, which does not depend on the engine.
8. **An OrmLite bug the EF engine doesn't have:** OrmLite's System.Data.SQLite converter reads a date stored without a
   time zone as local time and converts it to UTC. On a server that does not run in UTC, dates OrmLite wrote as SQL
   literals (e.g. `ActiveAccess.LastActive`, `PageLoad.PreviousVisit`) come back shifted by the UTC offset. The
   docker images run in UTC. EF (and OrmLite on Microsoft.Data.Sqlite) read them as UTC.
9. **Parity harness:** `YAF_TEST_PROVIDER=Sqlite` (`SqliteDatabaseServer`). The databases are files in
   `YAF_TEST_SQLITE` (default `%TEMP%/yaf-ef-sqlite`); copies use SQLite's online backup, so a file still open in a
   pooled connection can be replaced (retried while SQLite rebuilds the WAL index, SQLITE_BUSY_RECOVERY).
   - Accepted schema differences (`expected-differences.Sqlite.json`): unique constraints vs `UC_` indexes, the
     `null pk` columns of OrmLite, `yaf_Migration`, and the legacy columns of an upgraded 3.2.19 database.
   - The rows compare a date without a time zone and with `Z` as the same value (`DatabaseServer.NormalizeCell`). The
     results allow point 8 (`DatabaseServer.OrmLiteDateShift`).
   - The maintenance tests have SQLite branches (version prefix, the error text, a missing folder for the connection
     test: SQLite creates a missing file).
10. **Upgrade tests:** `UpgradeTests` references the EF provider. 3.2.19 passes on both engines; the EF list is
    `3.2.19-Sqlite.schema.EF.txt` (unique indexes, as on SQL Server). The 1.x/2.x upgrades are SQL Server only.
11. **Test status (2026-12-08):**
    - Parity, SQLite: 67 passed, 9 skipped, 0 failed (the 9 skipped are the PostgreSQL full-text search tests).
    - Upgrade tests, SQLite 3.2.19: passes on EF and on OrmLite.
    - Unit tests: 2701 passed and 29 failed (the known Lucene tests).
    - The 5 web projects and `YAFNET.Tests.HostIntegration` (which now references the EF SQLite provider) build.
