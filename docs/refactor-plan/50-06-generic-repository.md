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
