# 50-05 – EF infrastructure

## Context lifetime and DI

- Register `IDbContextFactory<YafDbContext>` (pooled) in `AddYafCore` (MS DI, populated into Autofac).
  Background tasks (`BaseBackgroundTask`, `IntermittentBackgroundTask`) and singletons create
  short-lived contexts from the factory. Request-scoped stores get a scoped `YafDbContext`
  (`InstancePerScope`/per request).
- `BoardContext.Current` resolves from the root Autofac container (`GlobalContainer.AutoFacContainer`).
  Make sure stores that use a scoped DbContext are never resolved from the root scope. Add a
  debug assertion in the store base class.
- Provider selection: `BoardConfiguration.ConnectionProviderName` (already exists) → `UseYafPostgreSql(connStr)`
  etc. through an `IYafDbProvider` registered by the provider assembly (the same pattern as the
  current `PostgreSQLModule` Autofac module).
- `SqlCommandTimeout` → `CommandTimeout`. `EnableRetryOnFailure` for PostgreSQL (Npgsql execution strategy),
  **but** explicit transactions must then use `CreateExecutionStrategy().ExecuteAsync`. Add a
  helper `IUnitOfWork.ExecuteInTransactionAsync(Func<Task>)`.

## Change tracking

- Default `QueryTrackingBehavior.NoTracking` (the code reads and then updates by id, which
  matches OrmLite's stateless style). Write paths use explicit `Attach/Update` or `ExecuteUpdate`.

## Repository events and cache invalidation

OrmLite writes call `FireNew/FireUpdated/FireDeleted` (`YAFNET.Types/Interfaces/IRepositoryExtensions.cs`),
which raise `RepositoryEvent<T>`s that the cache handlers (`YAFNET.Core/Events/Cache/*`) use.
In EF:

- the generic store (50-06) raises the same events after `SaveChanges`/`ExecuteUpdate`/`ExecuteDelete`,
- a `SaveChangesInterceptor` collects changed entity types and raises the events after a
  successful save (for code paths that use the context directly), deduplicated per type and entity id.

## Logging

`LogTo` → the existing `ILogger` (`DbLogger` writes to the event log, so do not log every SQL
statement there). Enable sensitive data logging only in Development.

## BoardID scoping

`IRepository<T>.BoardID` is used by `GetByBoardId` and many queries. Do **not** add a global
query filter yet. Keep the explicit `BoardID` predicates as they are, to avoid hidden
behaviour changes. Revisit after 50-08.

## Engine switch

`Data:Engine` configuration: `OrmLite` (default) | `EF`, plus per-store overrides
`Data:Engine:Stores:ITopicStore = EF`. The Autofac registration picks the implementation.
Removed in 50-14.

## Implementation notes

1. **Context lifetime: one short-lived context per store operation.** Each operation takes a context from a pooled
   factory, not a request-scoped one.
   - `YAF.Data.EF.Infrastructure.IYafDbContextFactory` (`YafDbContextFactory`, a single instance) wraps a
     `PooledDbContextFactory<YafDbContext>` (pool of 256). The stores create a context for each operation and dispose
     it at the end.
   - This is the same unit of work as OrmLite: `IDbAccess` opens a connection per call.
   - Why: `BoardContext.Current` and the repositories resolve from the root container (`BasicRepository` is per
     dependency and is resolved from wherever it is used, also from singletons and background tasks), so a scoped
     context would end up in the root scope. With per-operation contexts nothing can leak, and the debug assertion
     the plan asked for is not needed.
   - The factory is built lazily from:
     - `BoardConfiguration.ConnectionProviderName`, which selects the provider among the registered
       `IYafDbProvider`s;
     - `ConnectionStrings:DefaultConnection`;
     - `DatabaseObjectQualifier`;
     - `SqlCommandTimeout`, which becomes the `CommandTimeout`.
   - `IsAvailable` is false when no EF provider matches the database. Creating a context then throws.
2. **Provider registration.**
   - `EfDataModule` (in `YAF.Data.EF`) registers the factory and every `YAF.Data.EF.Stores.Ef*Store`, keyed with
     `DataEngines.EF`, as their store interfaces.
   - `PostgreSqlEfModule` (in `YAF.Data.EF.PostgreSQL`) registers the provider. Both modules are found by the
     `YAF*.dll` module scan.
   - `YAF-PostgreSQL.csproj` references `YAFNET.Data.EF.PostgreSQL`, so the assemblies are in its bin. The other web
     projects are not changed (50-13).
3. **Transactions and retries.** The PostgreSQL provider uses `EnableRetryOnFailure()`.
   `IYafDbContextFactory.ExecuteInTransactionAsync(context => ...)` runs a transaction through the execution
   strategy: the whole action is repeated on a transient error. This takes the place of the planned
   `IUnitOfWork.ExecuteInTransactionAsync`.
4. **Tracking.** The default is `QueryTrackingBehavior.NoTracking`.
5. **Logging.** `UseLoggerFactory(host ILoggerFactory)`. Sensitive data logging is on only in Development.
   - `DbLogger`, which writes the event log, writes only entries with the forum's own `EventLog` scope. EF's
     command logs never reach the event log; they go to the other logging providers with their configured
     levels.
6. **Engine switch.** The configuration shape differs from the plan: a JSON value cannot be both a string and an
   object, so `Data:Engine:Stores` is not possible. The keys are:
   ```json
   "Data": { "Engine": "EF", "Stores": { "ITopicStore": "OrmLite" } }
   ```
   - `Data:Engine` is the default of every store: `OrmLite` (the default) or `EF`.
   - `Data:Stores:<interface name without generic arguments>` sets the engine of one store, e.g. `ITopicStore` or
     `IKeyedEntityStore`.
   - `YAF.Core.Data.DataEngineSelector` (`IDataEngineSelector`, a single instance) reads them.
     `BasicRepository.Get<TStore>()` resolves the store keyed with the selected engine, and falls back to the
     unkeyed OrmLite store when the engine has no such store. So each store can be switched as soon as it is
     ported.
   - `DataBroker`'s `IPageLoadStore` is not resolved through a repository; it gets the switch when it is ported
     (50-08).
7. **Repository events: no `SaveChangesInterceptor`.** The context is not handed out beyond the EF stores. The stores
   raise `FireNew/FireUpdated/FireDeleted` where the OrmLite version does (50-06), so an interceptor would raise
   every event twice. Add it if extension contexts (50-15) write forum tables.
8. **BoardID.** There is no global query filter. The predicates stay explicit, as the plan says.
9. **Tests.**
   - `YAFNET.Tests/Data/DataEngineSelectorTests`: the default, the engine for all stores, a per-store override, and
     the repository picking the keyed store or falling back to OrmLite.
   - `YAFNET.Tests.EfParity/EfInfrastructureTests`: in the forum, the factory of the board configuration reads the
     board; a transaction through the execution strategy rolls back on an exception and commits otherwise.
