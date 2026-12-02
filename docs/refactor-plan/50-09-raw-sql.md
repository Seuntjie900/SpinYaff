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
