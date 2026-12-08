# 50-14 – Remove OrmLite

Only after every provider runs on EF and one release has shipped with EF as the default.

1. Remove the engine switch (50-05) and the OrmLite store implementations (50-01).
2. Remove the forwarder extensions in `YAFNET.Core/Model` (services inject `I*Store` directly by now, after 20-13).
3. Remove the ServiceStack attributes from `YAFNET.Types/Models` and the `ServiceStack.*` package
   references from Types. `[Serializable]` stays if caching needs it.
4. Remove `IDbAccess`, `DbAccessBase`, `DbAccessProvider`, `BasicRepository`, `CommandTextHelpers`,
   `SqlExpressionExtensions`, `DbAccessExtensions`, `IRepository<T>` (or keep `IRepository<T>` as
   a thin EF generic store if many callers remain: decide by counting `GetRepository<` usages at that time).
5. Remove the old provider projects `YAFNET.Data/YAFNET.Data.*` and `yafsrc/ServiceStack/*` from
   all five `.slnx` files, the nuspecs and the docker files. Update `BUILDING.md`.
6. Decide on `YAFNET.Data.Legacy` (pre-EF upgrade path): remove it at the declared cut-off
   release (50-04), otherwise keep it with its own OrmLite reference.
7. ServiceStack.Text uses (10-08) disappear here. Check with
   `grep -rn "ServiceStack" yafsrc --include=*.cs | grep -v "^yafsrc/ServiceStack"`.

## Inputs from 50-13 (SQLite)

- Every provider now has an EF provider; SQLite was the last one (50-13, "Implementation notes (SQLite)").
- The WAL journal mode of SQLite is set by the OrmLite `SetSqliteDialectEvent` at startup. Move it to the EF provider
  (once per start, one connection) before the OrmLite SQLite projects go.
- `YAF-Sqlite` and `YAF-SqliteData` both run on Microsoft.Data.Sqlite with EF. Without OrmLite, the only difference is
  the provider name in the configuration: keep both names (the EF module registers both) or drop one web project.
- The unit tests' `TestDatabase` is still SQLite on OrmLite (`YAFNET.Tests`, `SqliteProvider`).
