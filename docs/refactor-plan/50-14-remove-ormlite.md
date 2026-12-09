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

## Implementation notes

- **Release gate:** skipped by decision of the user; OrmLite was removed without a release on EF as the default.
- **Steps 1, 4 (engine switch, data access):** the engine switch is gone; EF is the only engine. `GetRepository<` has
  about 2100 uses (2047 when counted at the start), so `IRepository<T>` stays as a thin generic store on EF, and the
  forwarder extensions in `YAFNET.Core/Model` stay too (they forward to the `I*Store` services). `IRepository.DbAccess`
  is gone. The unit tests (`YAFNET.Tests`) run on EF SQLite; the legacy tests use `LegacyTestDatabase`.
- **Step 3 (models):** the ServiceStack attributes, `using`s and `IHasId<TKey>` (on `AspNetUsers<TKey>` and
  `AspNetRoles<TKey>`) are gone from `YAFNET.Types`, and Types has no ServiceStack reference any more.
  - OrmLite's `[Required]` derives from the .NET `RequiredAttribute`, so EF and ASP.NET read it too. EF needs
    `IsRequired()` on `Message.IsModeratorChanged` (a `bool?`) so that the model matches the migrations. ASP.NET's
    automatic validation on `[ApiController]` read it on `DeviceSubscription`, the body of `SubscribeDevice`; see
    "Open decisions".
  - `CriteriaRewriter` (formerly `EntityExpressions`) no longer rewrites `Sql.In`; use `list.Contains(x)`.
- **Step 5 (projects):** `YAFNET.Data.SqlServer/MySql/PostgreSQL/Sqlite/Sqlite.Data` are gone. Their SQL backup
  providers moved to the EF provider projects. `yafsrc/ServiceStack/*` stays in the `.slnx` files, but only for
  `YAFNET.Data.Legacy`. The Dockerfiles, the nuspecs (no `ServiceStack.OrmLite.dll` in Types/Core) and
  `BUILDING.md` are updated. `Tools/EfModelGenerator` (it generated the EF configurations from the OrmLite
  attributes) is removed.
- **Step 6 (Legacy):** `YAFNET.Data.Legacy` is kept with its own OrmLite reference. It holds the upgrade path from
  versions before the EF baseline: `DbAccessBase`/`DbAccessProvider`, the dialect `IDbAccess` per database, the OrmLite
  stores that the legacy migrations need (keyed `DataEngines.OrmLite`), `Migration01..1012`, `MembershipMigration`,
  `LegacyUpgrade` and `LegacyModule`.
  - The OrmLite mapping now lives in `LegacyModelAttributes`, registered as runtime attributes (`Type.AddAttributes`,
    `PropertyInfo.AddAttributes`) when the first `DbAccessBase` is created.
  - Pitfall: the static constructor of `JsConfig` calls `Reset()`, which clears every runtime attribute. `Register()`
    therefore runs that constructor first.
  - Pitfall: the runtime attribute filter of `PlatformExtensions` compared the types the wrong way round: asking for
    `ForeignKeyAttribute` returned the base `ReferencesAttribute`. This is fixed in `yafsrc/ServiceStack`.
- **SQLite:** the WAL journal mode is set by `SqliteYafDbProvider.Initialize` (once per start). `YAF-Sqlite` and
  `YAF-SqliteData` both stay; they differ only in the provider name.
- **EfParity → store tests:** OrmLite no longer runs in the tests.
  - Each store test compares EF with the OrmLite results recorded per provider in `Snapshots/<Provider>/*.json`
    (`YAF_TEST_RECORD=1` recorded them before the removal; they cannot be recorded again).
  - Each entry holds the seed time of its run (`reference`). A date in a result or a row matches when it is the same,
    or when it lies within 400 days of the recorded run and is shifted by the same amount as the seed time.
  - GUIDs and the random identity columns (`PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`) are masked.
  - The PostgreSQL `SearchVector` column is left out of the row comparison.
  - `SchemaTests` compares a new install with an upgraded database (EF only); `MaintenanceStoreTests` checks EF alone.
- **Step 7:** the grep shows only `YAFNET.Data.Legacy`, the tests of the legacy path (`YAFNET.Tests/Data`,
  `LegacyTestDatabase`, `SqlExpressionExtensionsTests`, `UpgradeServiceTests`, `ActivityStorageTests`, the
  UpgradeTests host), and `YAFNET.UI.Chat`.

### Decisions

The project is a spin-off of YAF.NET named SpinYaff. A later step renames the package IDs, namespaces and projects;
nothing is renamed here.

- **NuGet:** wait for the SpinYaff rename, which creates the EF provider packages under the new names. For that step:
  - The deleted nuspecs are `YAFNET.Data.SqlServer`, `YAFNET.Data.MySql`, `YAFNET.Data.PostgreSQL`,
    `YAFNET.Data.Sqlite` and `YAFNET.Data.Sqlite.Data` (all under `yafsrc/YAFNET.Data/<name>/<name>.nuspec`).
  - None of the EF provider projects has a nuspec: `YAFNET.Data.EF`, `YAFNET.Data.EF.SqlServer`,
    `YAFNET.Data.EF.MySql`, `YAFNET.Data.EF.PostgreSQL` and `YAFNET.Data.EF.Sqlite`. The remaining nuspecs are those
    of Configuration, Core, Types and Web.
  - These READMEs still name the old `YAFNET.Data.*` packages: `yafsrc/NuGet/README.md` (the package table and
    `dotnet add package`) and `yafsrc/YAFNET.UI/YAFNET.RazorPages/README.md` (one section per provider).
- **Public API:** `AspNetUsers`, `AspNetUsers<TKey>`, `AspNetRoles` and `AspNetRoles<TKey>` no longer implement
  `ServiceStack.Model.IHasId<>`. Decision: accepted. `docs/api/public-api.txt` is re-recorded, and the only change
  is `AspNetUsers` and `AspNetUsers<TKey>`; the `AspNetRoles` types are not in the snapshot.
- **`SubscribeDevice`:** OrmLite's `[Required]` was on every field of `DeviceSubscription`. Through `[ApiController]`
  it most likely made real push sign-ups fail with a 400, because `subscriptions.ts` sends `device: ''` and no
  `userAgent`; the controller fills both in from the request.
  - Decision: .NET `[Required]` (System.ComponentModel.DataAnnotations) only on `EndPoint`, `P256dh` and `Auth`.
    The EF model is unchanged.
  - `PushSubscriptionTests` (HostIntegration) posts like the script through the MVC pipeline and expects 200. A
    request without `endPoint` gets 400.
  - With `[Required]` back on `Device`, the first test fails with "The Device field is required.", so the old
    attributes did break the sign-up.
- **`YAFNET.UI.Chat`**, the extension sample, builds against the YAFNET 4.1.1 NuGet packages. Its own table
  (`ChatMessage`) uses the OrmLite attributes, and its page queries through OrmLite. Against packages built from
  this branch it needs a port, because extensions can no longer bring their own tables through OrmLite. Until 50-15
  (one DbContext per extension) lands, extensions have no way to bring their own tables.
  Decision: Chat stays as it is, on the 4.1.1 packages. 50-15 comes next and ports Chat as its first real user.
