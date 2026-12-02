# 50-03 – Schema parity test (OrmLite vs EF, PostgreSQL)

## Test

`Tests/YAFNET.Tests.EfParity` (new, needs docker PostgreSQL like the upgrade tests):

1. Database A: fresh install through the current installer (OrmLite `Migrator` + `UpgradeService`).
2. Database B: `YafDbContext.Database.Migrate()` (after 50-04), or `GenerateCreateScript()` +
   view SQL before migrations exist.
3. Compare `information_schema` + `pg_catalog`:
   tables, columns (type, length, nullability, default), primary keys, foreign keys (columns,
   referenced table, on delete), unique constraints, indexes (name, columns, uniqueness,
   method), views (normalized definition), sequences/identity.
4. The output is a readable diff. The test fails on any difference that is not in an explicit
   allow-list (`expected-differences.json`, each entry with a reason).

The OrmLite fork has `OrmLiteSchemaDiff.cs`. Check whether it can read both databases and save some work.

Also add `context.Model` vs database validation: for every entity, select every mapped column
(`SELECT * LIMIT 0` + compare to the EF property list) on an **upgraded** database from the
upgrade-test snapshots (3.2.19 PostgreSQL snapshot exists), because upgraded databases can
differ from fresh installs.

## Done when

No unexplained differences between a fresh OrmLite install, an upgraded 3.2.19 database, and
an EF-created database.
