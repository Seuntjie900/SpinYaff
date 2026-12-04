# 50-06 – Generic repository operations on EF

Implement `IEntityStore<T>` (50-01) with EF for every operation in
`YAFNET.Core/Extensions/IRepositoryExtensions.cs`:

| Operation | EF implementation |
|---|---|
| `GetById(id, includeReference)` | `Find`/`FirstOrDefault(e => e.ID == id)`. `includeReference` → `Include` of the navigations that OrmLite's `[Reference]` loads (`LoadSelect`) |
| `Get/GetAsync(criteria)`, `GetSingle`, `GetAll`, `Count`, `Exists`, `GetByIds`, `GetByBoardId` | LINQ. **Check that every criteria expression used in the code base translates**: OrmLite supports some methods EF does not (e.g. `Sql.In`, `Sql.Count`, string helpers). Grep `Sql\.` in `YAFNET.Core` and list them |
| `GetPaged(criteria, pageIndex, pageSize)` | `OrderBy(key).Skip().Take()`. OrmLite pages without an explicit order on some providers. Define the order (by PK) to make paging deterministic |
| `Insert` (returns id) | `Add` + `SaveChanges`, return the key. `selectIdentity` semantics |
| `BulkInsert` | `AddRange` + `SaveChanges`. Fine for the current sizes (test data, imports). Use `COPY` binary import (Npgsql) only if the import benchmarks need it |
| `Update(entity)` | `Update` + `SaveChanges` (all columns, the same as OrmLite) |
| `UpdateOnly(() => new T { A = x, B = y }, where)` | `ExecuteUpdateAsync`. Write a translator from the member-init expression to setters. With EF Core 10 the setters lambda can be built with ordinary code (`s => { s.SetProperty(...); }`), so loop over the `MemberAssignment`s. Unit-test it |
| `UpdateAdd(() => new T { Count = 1 }, where)` | `ExecuteUpdate(s => s.SetProperty(e => e.Count, e => e.Count + 1))`, the same translator in "add" mode |
| `Delete(where)` / `DeleteById(s)` / `DeleteAll` | `ExecuteDeleteAsync`. Check FK cascade expectations: OrmLite deletes do not cascade in code, and neither does `ExecuteDelete` |
| `Upsert` | read + insert/update in a transaction, or provider SQL (`INSERT … ON CONFLICT` for PostgreSQL) if hot. Check the callers |
| `TableExists` | `IRelationalDatabaseCreator`/information_schema query. Only used by install/upgrade |

Events: raise `FireNew/FireUpdated/FireDeleted` exactly where the OrmLite version does.

## Parity test harness (used by 50-07/50-08)

`Tests/YAFNET.Tests.EfParity/StoreParityTest<TStore>`: seeds a PostgreSQL database
(`TestData`-like seed), then for each scenario runs the operation through the OrmLite store and
through the EF store **in separate transactions that roll back**, and compares the results
(deep equality on returned models, plus a table snapshot after writes).

## Implementation notes

1. **Stores.** `YAFNET.Data.EF/Stores/EfEntityStore.cs` has `EfEntityStore<T>` and `EfKeyedEntityStore<T>`. They are
   registered as open generics, keyed `EF`, for `IEntityStore<>` and `IKeyedEntityStore<>` (`EfDataModule`). Each
   operation uses its own pooled context (50-05). Writes turn off `AutoDetectChanges`. The events are the ones the
   OrmLite store raises, in the same places: `UpdateOnly`, `UpdateAdd` and the `Delete(where)` overloads raise none.
2. **OrmLite semantics kept on purpose.** The parity tests showed these:
   - `Insert` returns the new ID but does not set it on the entity. An ID set by the caller is ignored, because
     OrmLite leaves out an auto-increment column. `AddEntity` sets the generated keys to 0 and puts them back
     after `SaveChanges`. `BulkInsert` and the insert of `Upsert` use it too.
   - `Update` of a row that does not exist returns 0 and does not throw.
   - `UpdateAdd`: numeric members get `+=`, the other members are set. Key properties are skipped in both
     `UpdateOnly` and `UpdateAdd`.
   - `UpdateOnly(..., where: null)` updates every row.
   - `Upsert` runs an `UPDATE` of all non-key columns. If no row changes, it inserts. Both run in one transaction
     of the execution strategy. It does not use `INSERT … ON CONFLICT`, because OrmLite has the same two
     statements and no caller is hot.
   - `GetPaged`: `Page(pageIndex + 1, pageSize)`, ordered by the ID descending.
   - `GetById(id, includeReference: true)` includes every navigation. That is what OrmLite's `LoadSelect` loads.
3. **Columns with a database default** (`[Default]`). OrmLite leaves such a column out of an insert only when the
   value is null. EF leaves it out when the value is the default of its type, so the database default would win:
   `Flags = 0` on a new category became 1. `YafDbContext` sets `ValueGenerated.Never` on the non-key properties of a
   non-nullable value type that the model marks `OnAdd`. The nullable ones keep `OnAdd`, with the sentinel null.
   50-07 found that rule with the install on EF: a null `Message.IsModeratorChanged` must be left out. The DDL is
   unchanged; the schema parity tests (50-03) pass.
4. **Criteria translation** (`EntityExpressions.ForEf`):
   - `Sql.In(member, list)` becomes `list.Contains(member)`. Nested lists are flattened, because `Sql.In`
     with a `List<T>` binds to its `params object[]` overload.
   - `string.Contains/StartsWith/EndsWith(char)` become the `string` overloads.
   - Any other `Sql.*` call throws `NotSupportedException`, naming the call.
   - The `commandFilter` overloads throw `NotSupportedException` too. No caller uses them.
5. **Uses of `Sql.`** outside the stores:
   - In criteria: `Sql.In` in `NotificationPreferenceService`, `NotificationService` (2), `RecipientResolvers` (3),
     `TagAdminService` and `PrivateMessageService`. The generic stores translate all of them.
   - In OrmLite expressions, which only the EF ports of 50-07/08 or 50-09 handle:
     - `Sql.In` in the OrmLite stores `EventLog`, `GroupPageAccess`, `PrivateMessage` and `UserAchievement`;
     - `Sql.In` in `Album.Pages` and `Avatars`;
     - `Sql.Count`, `Sql.CountDistinct`, `Sql.Custom` and `Sql.Max` in `AspNetUsersHelper` and
       `PrivateMessageService`.
6. **`TableExists`** uses `IYafDbProvider.TableExistsQuery`, an `information_schema` query (PostgreSQL:
   `current_schema()` when no schema is configured).
7. **Parity harness.** It differs from the plan's `StoreParityTest<TStore>`, because rolled-back transactions do
   not work here: the stores open their own connections.
   - `TestInfrastructure/ParityForum` installs the forum, plus an optional seed, into a template database.
   - Before each engine's run it recreates a working copy with `CREATE DATABASE … TEMPLATE`.
   - It runs the same operation with the engine selector set to OrmLite, then to EF, and clears both caches
     before each run.
   - It compares the result, the rows of the named tables and the recorded repository events
     (`ShouldBeTheSame`, with columns to ignore).
   - `GenericStoreParityTests` covers reads, inserts, updates, upserts and deletes on Tag, BannedIP,
     UserAlbum/Image, User, Category and Registry.
