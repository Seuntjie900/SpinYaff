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

## Implementation notes

1. **Test**: `Tests/YAFNET.Tests.EfParity/SchemaParityTests.cs`. It creates three databases on the test server
   (see 50-02, `YAF_TEST_POSTGRES`):
   - **New install**: the installer of the forum (OrmLite).
   - **EF**: `GenerateCreateScript()` of the EF model, executed on an empty database. The views are copied from the
     new install (`pg_get_viewdef`) until 50-04 moves the view SQL into the migrations. So the views are not
     compared yet.
   - **Upgraded**: `Tests/YAFNET.Tests.UpgradeTests/Snapshots/3.2.19-PostgreSQL.sql.gz`, restored through Npgsql
     (`TestInfrastructure/PostgreSqlDump.cs`: statements, `COPY ... FROM stdin` through `BeginTextImport`, psql
     meta-commands skipped; no psql or second container needed). The first request of the forum upgrades it.
2. **Snapshot**: `TestInfrastructure/SchemaSnapshot.cs` reads `pg_catalog` into one readable line ("fact") per object.
   - Tables, and columns with type (`format_type`), nullability, default and identity. The column order is not
     compared.
   - Constraints (`pg_get_constraintdef`): primary keys, foreign keys with their delete rule, and check constraints.
   - Indexes that are no constraint, as `pg_get_indexdef` without the schema.
   - Views, with the definition normalized. Sequences, with their owning column.
   - A unique constraint and a unique btree index without a predicate both become the same `unique` fact, plus a
     `unique-kind` fact.

   `OrmLiteSchemaDiff` was not reused. It compares a database with the OrmLite models, not two databases, and it
   reads the columns through Npgsql's KeyInfo (see 6).
3. **Allow-list**: `expected-differences.json`. Each entry has the side the fact is only in (`OrmLite`/`EF`, or
   `Upgraded`/`NewInstall`), a regular expression and a reason. One test fails on any difference not in the list;
   another fails on an entry that no longer matches anything.

   The expected differences:
   - **Unique constraint vs unique index.** OrmLite creates unique constraints; EF creates unique indexes with the same
     name and the same columns. An EF alternate key would create a constraint, but it would make the columns
     read-only for EF.
   - **The OrmLite `Migration` table.**
   - **Upgraded databases**, from the snapshot's `schema.txt`:
     - `Active.UserAgent` is 500 characters (300 in a new install);
     - `AspNetUsers.Profile_Facebook`, `Profile_XMPP` and `Message.ReferenceMessageId` are left over;
     - the `vaccess_user` view of an upgraded database has a `GroupID` column, the view of a new install does not.
4. **Model fixes this test found** (EF model and generator):
   - **Foreign key indexes.** EF created an index for every foreign key; OrmLite creates only the indexes of the
     model. `YafDbContext.ConfigureConventions` removes the `ForeignKeyIndexConvention` (for all providers).
   - **Index overloads.** The indexes use the named `HasIndex(expression, name)` overload. Before, `CheckEmail.Hash`
     had only one index: EF merged `idx_checkemail_hash` with the unique one on the same column.
   - **PostgreSQL names.** The OrmLite dialect writes some constraint names without quotes, so PostgreSQL folds them
     to lower case. `YafDbNames` gets `CompositePrimaryKey` and `NamedConstraint`; `PostgreSqlYafDbNames`
     lower-cases the composite primary keys (`yaf_active_pkey`), the unique constraints (`uc_yaf_user_boardid_name`)
     and the named ones (`uc_externallink_entity`). The unique constraint names use the property names, as OrmLite
     does (`uc_yaf_profiledefinition_id`, not `..._profiledefinitionid`).
   - **Unique constraint on the primary key.** PostgreSQL makes the primary key and a unique constraint on the same
     columns one constraint, the primary key, with the unique constraint's name (`ProfileDefinition`). The PostgreSQL
     provider does the same in the model.
   - **`short` and `byte`.** The OrmLite PostgreSQL dialect creates `short` and `byte` columns as `integer`. The
     PostgreSQL provider maps them with the provider type `int`.
   - **Empty string default.** OrmLite writes no default for `[Default("")]`, so `User.DisplayName` has no default
     value in EF either.
5. **Every mapped column on the upgraded database.** For every entity, the test checks that each mapped column is in
   `select * ... limit 0`, then reads `Take(1)`. It passes.
6. **Upgrade bug found and fixed (workstream 40): `Migration1011`.** The upgrade of a 3.2.19 PostgreSQL database
   stopped with a timeout. `Migration1011` added the `Activity` columns (`ALTER TABLE`, which holds an exclusive lock
   until the migration's transaction ends) and then read `GetSchemaDiff<Activity>()`. On PostgreSQL that reads the
   columns with `CommandBehavior.KeyInfo`, and Npgsql runs the KeyInfo query on a second connection, which waits for
   the lock of the first. The migration now reads the diff (only the missing indexes are applied) before it adds the
   columns.
   - The other providers read the schema on the same connection, and the order does not change what is applied.
   - The SQL Server/MySQL upgrade tests were not run here (no SQL Server or `postgres:18`/MariaDB image on this
     machine).
