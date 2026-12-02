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
