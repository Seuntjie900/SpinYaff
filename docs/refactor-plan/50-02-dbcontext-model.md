# 50-02 – `YafDbContext` and model mapping

## Decisions

- **Fluent configuration only** (`IEntityTypeConfiguration<T>` per model in
  `YAFNET.Data.EF/Configurations`). The models in `YAFNET.Types` keep their ServiceStack
  attributes until 50-14. EF ignores them. Do not add EF attributes to Types (keeps Types free
  of an EF dependency, and custom extensions can reference Types only).
- **Names match the existing schema exactly**, so the same database works with both engines
  during the transition:
  - table: `DatabaseObjectQualifier + ModelName` (or the `[Alias]` value), except `Roles`/`UserRoles`
    (see `YafNamingStrategyBaseOverride`). Schema: `DatabaseOwner`/`DatabaseSchema` when set.
  - column: the property name or the `[Alias]` value. PostgreSQL keeps the quoted PascalCase
    names (no snake_case convention).
  - sequences/identity: OrmLite on PostgreSQL uses `serial`/identity. Check per table in 50-03
    (`SEQ_{model}_{field}` naming exists in the naming strategy) and map with
    `UseIdentityByDefaultColumn()` or `UseSerialColumn()` as found.
- The **qualifier is runtime configuration** (`BoardConfiguration.DatabaseObjectQualifier`), so the model
  depends on it: implement `IModelCacheKeyFactory` with `(qualifier, schema)` in the key. No
  compiled model while the qualifier is dynamic (or compile one per known qualifier, probably not worth it).

## Generator (one-off tool)

Writing 62 configurations by hand is error-prone. Write `yafsrc/Tools/EfModelGenerator`
(console) that loads the OrmLite `ModelDefinition` for each model (`typeof(T).GetModelMetadata()`
from the fork) and emits the configuration source:

| OrmLite | EF fluent |
|---|---|
| `[AutoIncrement]` / `[PrimaryKey]` | `HasKey`, `ValueGeneratedOnAdd` |
| `[CompositePrimaryKey(nameof(A), nameof(B))]` | `HasKey(x => new { x.A, x.B })` |
| `[Required]` | `IsRequired()` |
| `[StringLength(n)]` | `HasMaxLength(n)` |
| `[CustomField(OrmLiteVariables.MaxTextUnicode)]` | `HasColumnType("text")` (provider-specific: put it in a provider convention, not the shared config) |
| `[Default(typeof(bool), "0")]` etc. | `HasDefaultValue(false)` / `HasDefaultValueSql(...)`. Defaults only matter for migrations, since EF sends all values on insert. Keep them for schema parity |
| `[References(typeof(X))]` | `HasOne<X>().WithMany().HasForeignKey(...)`, with `OnDelete` matching the existing FK (check `information_schema.referential_constraints` in 50-03) |
| `[Reference]` (navigation) | navigation property mapping. The properties exist on the models already, so check which |
| `[Index]`, `[Index(Unique = true)]`, `[UniqueConstraint]` | `HasIndex(...).IsUnique()` with **the same index names** (`HasDatabaseName`) |
| `[Ignore]` | `Ignore(x => x.Prop)` (also the flag wrappers like `ActivityFlags`) |
| `[Alias("Name")]` | `ToTable`/`HasColumnName` |
| `[Compute]` | `HasComputedColumnSql` or `Ignore`, depending on the usage |

Run it once and commit the output. After that, the configurations are maintained by hand.

## Views

`VAccess`, `vaccess_group`, `vaccess_null`, `vaccess_user`, `vaccessfull` → keyless entity
types `HasNoKey().ToView(qualifier + "vaccess")`. The views are created by SQL in a migration
(50-04), taken from `PostgreSQLDbInformation.CreateViews`.

## Identity models

`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, and
`UserProfile` (check whether it is a table) are mapped the same way (50-10 builds the stores).

## Steps

1. Create `YAFNET.Data.EF` + `YAFNET.Data.EF.PostgreSQL` projects, add them to `YAF.NET-PostgreSQL.slnx`.
2. Write the generator and generate the configurations. Context with all `DbSet`s.
3. A smoke test: open a context on an OrmLite-installed PostgreSQL database (docker,
   `docker-compose-PostgreSQL-test.yml`) and run `context.Set<T>().Take(1).ToList()` for every
   entity. It must not throw.

## Implementation notes

1. **Projects**: `yafsrc/YAFNET.Data/YAFNET.Data.EF` (`YAF.Data.EF`: EF Core Relational 10.0.15, references Core,
   Types and Configuration) and `yafsrc/YAFNET.Data/YAFNET.Data.EF.PostgreSQL` (`YAF.Data.EF.PostgreSQL`:
   `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.4). They sit next to the OrmLite providers in `YAFNET.Data`.
   - `YAFNET.Data.EF` references **Core**, not only Types: the EF stores (50-06+) implement the same stores as the
     OrmLite ones, which call other repositories and services. Core does not reference it; the EF assemblies are
     `YAF*.dll` and are found by the module scan, like the OrmLite providers.
   - **Versions**: EF Core 11 / Npgsql EF 11 need .NET 11. The forum is on .NET 10, so EF Core 10.0.15 and Npgsql EF
     10.0.4. The forum's OrmLite provider uses Npgsql 11.0.0; NuGet resolves the EF provider onto it and it works
     (smoke test). Check this again when the EF provider is updated.
   - The old `yafsrc/YAFNET.Data.EFCore` folder (only `bin`/`obj`, not in git) is not used; deleting it was not
     possible from this session, it can be deleted by hand.
   - The projects, the parity tests and the generator are in `YAF.NET-PostgreSQL.slnx`. The other four solutions
     get theirs with their providers (50-13).
2. **Generator**: `yafsrc/Tools/EfModelGenerator` (committed, one-off) reads `Type.GetModelMetadata()` of the 63
   tables of `Migration01` and the 5 `vaccess*` views and wrote `YAFNET.Data.EF/Configurations/*Configuration.cs`
   plus the list in `YafModel.Configure`. From now on the configurations are maintained by hand. What it writes:
   - `ToTable(names.Table("Topic"), names.Schema)` / `HasNoKey().ToView(...)`, the key with `HasName(names.PrimaryKey(...))`;
   - columns: `HasColumnName` for `[Alias]`, `ValueGeneratedOnAdd` for `[AutoIncrement]`, `ValueGeneratedNever` for
     the other integer keys (EF would treat them as identity), `IsRequired`, `HasMaxLength`, `HasDefaultValue`;
   - `IsMaxText()` (for `[CustomField(MaxTextUnicode)]`) and `IsDefaultLengthText()` (a string without
     `[StringLength]`): annotations whose column type the provider sets (PostgreSQL: `text` for both, as the OrmLite
     PostgreSQL string converter does);
   - foreign keys with OrmLite's names (`FK_{table}_{ref table}_{column}`) and `OnDelete` from `[ForeignKey]`
     (`NoAction` where OrmLite gives none). Where the model has the `[Reference]` navigation of the key
     (`Topic.Forum`, `Message.Topic`, …) the FK uses it (`HasOne(x => x.Forum)`), so EF does not add a second key;
   - indexes with OrmLite's names (`idx_{model}_{column}` / `uidx_`, lower case, without the qualifier);
   - unique constraints as **unique indexes** with the constraint name (`UC_{table}_{columns}`): EF has unique
     constraints only as alternate keys, which make the columns immutable for tracked entities. 50-03 lists the
     difference (constraint vs. index of the same name and columns);
   - `Ignore` for `[Ignore]` (the flag wrappers) and the other read-write properties that are no column.
3. **Names** (`YafDbNames`, `PostgreSqlYafDbNames`): OrmLite's naming (qualifier + model name, except `Roles`/
   `UserRoles`; the dialect's primary key name, PostgreSQL `{table}_pkey`). The qualifier and schema are runtime
   configuration: `YafDbContextOptionsExtension` carries the names and the provider, and `YafModelCacheKeyFactory`
   keys the model on (context type, qualifier, schema, provider). No compiled model.
4. **Context**: `YafDbContext(DbContextOptions<YafDbContext>)`, configured with
   `options.UseYaf(provider, connectionString, names, commandTimeout)`: one constructor with only the options, so a
   pooled context factory works (50-05). There are no `DbSet` properties: the stores use `Set<T>()`.
   `IYafDbProvider` (`PostgreSqlYafDbProvider`) configures `UseNpgsql` (migrations history table
   `names.Table("__EFMigrationsHistory")` in the schema, migrations assembly = the provider assembly) and applies the
   provider conventions at the end of `OnModelCreating`.
5. **Dates (the decision 50-07 asked for here)**: the columns stay `timestamp without time zone`. A value converter
   on every `DateTime`/`DateTime?` writes the value without a kind (a local value is converted to UTC first) and reads
   it as UTC: what OrmLite does with `DateStyle = Utc`. This works with and without Npgsql's legacy timestamp switch.
   - The OrmLite PostgreSQL dialect sets `Npgsql.EnableLegacyTimestampBehavior` for the whole process, and Npgsql reads
     the switch once, at its first use. While both engines run in one process the EF provider therefore runs in legacy
     mode too. The parity tests set the switch first (they use Npgsql before the forum starts). After 50-14 nobody sets
     it, and the converter keeps the same behaviour.
6. **Keys**: the `[AutoIncrement]` keys are `serial` columns on PostgreSQL (OrmLite's `SERIAL`), mapped with
   `NpgsqlValueGenerationStrategy.SerialColumn`.
7. **Views**: the PostgreSQL views `vaccess_null` and `vaccess_user` lack columns their models have
   (`vaccess_null`: `AccessMaskID`, `GroupID`; `vaccess_user`: `GroupID`, `AdminGroup`): the PostgreSQL view SQL
   appends `0 AS "GroupID"` of the user view to the select of the null view after that view was created, and the
   other columns were never in it. The views of the other providers differ as well. Nothing reads these two models
   (only `vaccess` and `vaccessfull` are queried), so the EF mapping ignores the missing columns. Not fixed: it is
   OrmLite's view creation, and 50-04 moves the view SQL into the migrations as it is.
8. **Smoke test**: `Tests/YAFNET.Tests.EfParity` (new, NUnit). `ForumApplication` starts the forum in process (like the
   host-integration tests, `TestServer`) on a new PostgreSQL database and installs it through `InstallService`.
   `EfModelSmokeTests` reads `Take(1)` of all 68 entities with a `YafDbContext`, and reads the installed board and
   admin (the admin's `Joined` comes back as UTC). The server is `YAF_TEST_POSTGRES` (default
   `Host=localhost;Port=55432;Username=postgres;Password=yafpass`, a `postgres:17-alpine` container); without a server the
   tests are ignored. The project references `YAF-PostgreSQL.csproj`, so it builds with the `node` check of that project
   (a `node` on the PATH).
