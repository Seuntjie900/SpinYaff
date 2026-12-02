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
