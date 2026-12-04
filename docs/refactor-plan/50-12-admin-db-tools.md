# 50-12 – Install, backup/restore and the admin database tools

| Feature | Today | EF |
|---|---|---|
| Install (`InstallService`, `Pages/Install`) | `Migrator(typeof(Migration01))` + `CreateTablesIfNotExists` + seed through repositories | `Database.MigrateAsync()` + the same seed through the stores. Connection test via `Database.CanConnectAsync()` |
| Backup (`IDbBackupProvider`, `PostgreSQLDbBackupProvider`) | provider-specific. PostgreSQL runs **`pg_dump`** as an external process (`BoardConfiguration.PgDumpPath`) | engine independent for PostgreSQL (connection string only). For the other providers, replace any OrmLite connection use with `context.Database.GetDbConnection()` |
| Restore (`Admin/Restore`, 20 direct data calls) | | uses the service from 20-11 + the same providers. After a restore, run `Migrate()` so the restored DB is current |
| RunSql (`Admin/RunSql`) | executes SQL text through OrmLite | `ExecuteSqlRaw` / `DbCommand` on `GetDbConnection()`, with result-set rendering. Host admin only (unchanged) |
| ReIndex (`Admin/ReIndex`) | provider SQL (reindex/vacuum/statistics) | `IYafSqlDialect.Maintenance*` (50-09) |
| DB info (version, size) on the admin index | `IDbInformation` | `IYafSqlDialect` |
| `TestData` page | repository calls | services (20-11) → engine independent |

## Implementation notes (PostgreSQL)

1. **What was left.** Several rows of the table were already done:
   - install: the schema store of 50-04 (`IDatabaseSchemaStore`: OrmLite migrations or `YafMigrator.Migrate`). The
     seed goes through the repositories, so through the stores of each engine.
   - `Admin/Restore` restores deleted posts and topics, not a database (a database restore is not a feature). It uses
     the message and topic stores (50-08).
   - `TestData` uses services and stores (20-11, 50-09).

   Left: the database tools, the connection test, and the OrmLite connection of the PostgreSQL backup.
2. **`IDatabaseMaintenanceStore`** (Types), with one version per engine. It replaces the plan's `IYafSqlDialect`: 50-09
   left the dialect to its first users, and these are the only ones. Its methods are the server name, the recovery
   mode support, version, size, fragmentation, shrink, re-index, recovery mode and run SQL.
   - `MaintenanceService` resolves the store of the engine (`DataEngineStores`). It no longer uses
     `OrmLiteConfig.DialectProvider` or `IDbAccess`. The host-admin checks and the results did not change.
   - `OrmLiteDatabaseMaintenanceStore` calls the existing `IDbAccess` extensions, unchanged.
   - `EfDatabaseMaintenanceStore` runs the statements of the provider (`IYafDbProvider.Maintenance`,
     `IYafMaintenanceSql`) on the connection of the context:
     - same texts as OrmLite: "Not Supported by … Server", the version with the server name in front, the
       fragmentation as `column : value` lines;
     - a missing statement throws `NotSupportedException` (shown as a warning, like on OrmLite);
     - the statements get the database name and the tables of the model, so the `OPTIMIZE TABLE` of MySQL fits
       (50-13).
   - `PostgreSqlMaintenanceSql` has the statements of the OrmLite dialect: `version()`, `pg_database_size`, the bloat
     estimate, `VACUUM`, `REINDEX DATABASE`, and no recovery mode.
     - **Small fix:** the database name of `REINDEX DATABASE` is quoted. Unquoted, a name with capitals is not found.
       The OrmLite engine keeps the unquoted name.
3. **Run SQL:** the reading of the result sets (at most 1000 rows each, records affected, error) moved from the
   `IDbAccess` extension to `RunSqlResult.Read(DbCommand)`, so both engines share it. Host admin only, as before.
4. **Connection test:** `IDatabaseSchemaStore.TestConnection` is used by the install wizard and the start of the
   forum (`InitializeDb`). On EF it opens the context's connection and returns the message of the database error,
   like OrmLite.
5. **Backup:** `PostgreSQLDbBackupProvider` reads the server version on its own Npgsql connection, from the
   connection string. Nothing in it uses OrmLite now. `IDbBackupProvider` still takes `IDbAccess` for the connection
   string. Its signature changes with the removal of `IDbAccess` (50-14), and the other providers' scalar queries
   with 50-13.
6. **After a restore, `Migrate()`:** there is no restore in the forum. A database restored outside the forum is
   upgraded by the next start, as before: the upgrade check, then `CompleteUpgrade` (50-04).
7. **Tests:**
   - `Tests/YAFNET.Tests.EfParity/MaintenanceParityTests.cs` runs both stores on one database installed on EF:
     - server name, recovery mode, version, size;
     - the fragmentation lines and their columns;
     - shrink and re-index;
     - recovery mode not supported, and an unknown mode refused;
     - run SQL with nulls, quotes, an update, 1001 rows (truncated) and an error, compared as the text the page shows.
     - The forum resolves the EF store.
     - The EF connection test gives the error of a missing database.
   - `MaintenanceServiceTests` (unit, OrmLite) still pass through the store. `InstallServiceTests.TestDatabaseConnection_Test` swaps the service's `DbAccess`: the OrmLite schema store gets it as a parameter, so the property still works.
