# 50-15 – Data access for custom extensions

Custom pages and extensions (for example the content-submission feature) need their own tables
that relate to forum data (users, topics, attachments).

## Decision: one DbContext per extension, shared connection

- An extension defines `ContentDbContext : YafExtensionDbContext`. The base class:
  - uses the same provider/connection string as `YafDbContext` (`IYafDbProvider`),
  - applies the qualifier and schema conventions, with table names prefixed by the extension name
    (`yaf_Content_Submission`) through a convention,
  - maps read-only references to core entities (`User`, `Topic`, `Forum`, `Attachment`) with
    `ExcludeFromMigrations()`, so the extension can join and use FK navigations without owning those tables,
  - has its own migrations history table (`yaf___EFMigrationsHistory_Content`) and its own migrations assembly.
- `IForumExtensionBuilder.AddEntityModel` (30-07) is replaced by `AddDbContext<TContext>()`.
  The forum runs the extension migrations after its own, in the upgrade flow (30-07 step 3).
- **Transactions across contexts**: `IUnitOfWork` (50-05) exposes the current `DbConnection`/
  `DbTransaction`. The extension context enlists with `Database.UseTransaction(...)`. Example:
  "approve submission + create topic + link (30-08) + notification outbox (40-08)" in one transaction.

## Why not one shared model

Core migrations cannot contain extension tables (different release cycles, optional
installation), and EF migrations are per context. Separate contexts with excluded core
entities are the standard way to handle this.

## Steps

1. `YafExtensionDbContext` base + conventions + tests (sample extension from 30-09 gets a small table).
2. Migration runner integration.
3. Shared transaction helper + test.
