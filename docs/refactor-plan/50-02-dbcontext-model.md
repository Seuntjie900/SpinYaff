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
