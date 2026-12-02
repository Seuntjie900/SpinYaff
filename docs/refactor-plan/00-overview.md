# YAF.NET → Website Platform Refactoring Plan

## Goal

Turn the forum into the foundation of a website. Accounts, roles, permissions and
notifications stay owned by the forum, and a developer can add **custom pages** (for example a
"user-submitted content" page with a moderation workflow) that:

- call the same business logic the forum pages use (services, not page code-behind),
- use the forum's page-type and security system (guest / registered / moderator / admin / role-based),
- send their own notification types through the forum's notification pipeline
  (in-app activity, e-mail, web push, SignalR),
- link to forum content (for example create a topic in a set category and show its discussion).

The content feature itself is **out of scope**. It is the reference scenario the extension
points must support (see [60-reference-scenario.md](60-reference-scenario.md)).

## Workstreams

| # | Workstream | Files | Depends on |
|---|-----------|-------|------------|
| 1 | System.Text.Json migration | `10-json-*.md` | — |
| 2 | Business logic → injectable services | `20-services-*.md` | — (1 recommended first) |
| 3 | Custom page types and security | `30-pages-*.md` | 2 (partly) |
| 4 | Custom notifications | `40-notifications-*.md` | 2 (partly) |
| 5 | Entity Framework Core data layer (PostgreSQL first) | `50-efcore-*.md` | 2 |

## Recommended order

1. **JSON (10-x)**: small, mechanical and independent. Doing it first removes Newtonsoft from
   the dependency graph before the large changes start.
2. **Services (20-x)**: after this, pages no longer touch `GetRepository<T>()` / `IDbAccess`
   directly. This shrinks the EF Core change to `YAFNET.Core/Model/*RepositoryExtensions.cs` and
   the services, so it is the most important step before EF Core.
3. **Pages/security (30-x)** and **notifications (40-x)**: these can run in parallel once the
   matching services exist (30-x needs 20-02/20-03, 40-x needs 20-04).
4. **EF Core (50-x)**: the largest and riskiest step. It runs in parallel with OrmLite behind a
   provider switch until PostgreSQL passes all tests. Then the other databases follow, and
   OrmLite is removed last.

## Codebase facts the plan relies on (as of commit 74edac319)

- Pages live in `yafsrc/YetAnotherForum.NET/Pages` (118 `*.cshtml.cs`, ~29.7k lines).
  `YAFNET.UI/YAFNET.RazorPages/Areas/Forums/Pages` is a **copy** made by `copy-files.js`
  (`npm run copy`). Only edit the originals and re-run the copy.
- Page base classes: `YAFNET.Core/BasePages/ForumPage.cs` (+ `ForumPageRegistered`, `AdminPage`,
  `ModerateForumPage`, `ProfilePage`, `AccountPage`, `InstallPage`). All security checks are
  hard-coded in `ForumPage.OnPageHandlerExecutionAsync`, partly by switching on the `ForumPages`
  enum.
- Page identity: `enum ForumPages` (`YAFNET.Types/Constants/ForumPages.cs`, ~120 values,
  used in ~300 files). `ForumPagesExtensions.GetPageName()` maps `Admin_Users` → `/Admin/Users`.
  `ILinkBuilder.GetLink(ForumPages, object)` builds every URL.
- Admin page access is stored by page **name string** (`AdminPageUserAccess.PageName`), so custom
  admin pages can fit in without a schema change.
- DI: Autofac plus a service locator (`this.Get<T>()`, `this.GetRepository<T>()`,
  `[Inject]` property injection through `IInjectServices`). Services are registered by
  `[ExportService]` scanning in `DynamicServicesModule`, which also scans `ExtensionAssemblies`.
  This is already an extension point for custom assemblies.
- Request context: `BoardContext.Current` (page user, board settings, forum access flags,
  `CurrentForumPage`, `Notify(...)`).
- Data: ServiceStack OrmLite (forked, in-tree under `yafsrc/ServiceStack`), 62 models in
  `YAFNET.Types/Models`, repository logic as extension methods on `IRepository<T>` in
  `YAFNET.Core/Model` (Message 1.9k, Topic 1.6k, User 1.4k, Forum 1.0k lines). The schema is
  created/migrated by `YAFNET.Core/Migrations` (OrmLite `CreateTableIfNotExists`, `AddColumn`,
  etc.). Access views (`vaccess*`) are created per provider through `IDbInformation.CreateViews`.
  97 of 118 page code-behinds call repositories directly.
- Identity: custom OrmLite `UserStore`/`RoleStore` in `YAFNET.Core/Identity` over the
  `AspNet*` models.
- Full-text search: **Lucene.Net** (`YAFNET.Core/Services/Search.cs`, index on disk). It does not
  depend on the database. The OrmLite fork also has a database full-text feature
  (`[FullTextIndex]`, PostgreSQL `tsvector`/GIN in `PostgreSQLDialectProvider`), which YAF does
  not use at the moment.
- Notifications today:
  - e-mail: `ISendNotification` / `SendNotification.cs` (fixed list of methods, templates in
    `TemplateEmail`),
  - web push: `ISendPushNotification` (`DeviceSubscription`),
  - in-app: the `Activity` table with the fixed bit set `ActivityFlags` (no free bit layout),
    shown on `Notification.cshtml`,
  - live: SignalR `NotificationHub` / `NotificationClient`,
  - events: `IRaiseEvent` / `IHandleEvent<T>` (for example `ActivityNotificationEvent`).
- JSON: Newtonsoft in `YAFNET.Types` (language resources, `PushNotification`,
  `SessionExtensions`, `CamelCaseOutputAttribute` with `NewtonsoftJsonOutputFormatter`),
  `YAFNET.Core` (localization, `DbLogger`, `StaticDataHelper`, `MimeTypes`, XSS validation,
  push), pages (`EditLanguage`, `EventLog`, `SpamLog`), and
  `Microsoft.AspNetCore.Mvc.NewtonsoftJson` referenced by almost every project. ServiceStack.Text
  JSON is used in some places as well (`AntiXssMiddleware`, ...).

## Conventions for every part

- Each part is one PR-sized unit: it builds, the existing tests pass, and the forum works the same.
- Change the originals in `YetAnotherForum.NET/Pages`, then run `npm run copy` in
  `YAFNET.UI/YAFNET.RazorPages` so both trees match.
- Run the tests in `yafsrc/Tests/YAFNET.Tests` (unit) after every part. Run the UI and upgrade
  tests (`YAFNET.Tests.UITests`, `YAFNET.Tests.UpgradeTests`, docker-compose `*-test.yml`) after
  every data-layer part.
- New public interfaces go in `YAFNET.Types` (abstractions) and implementations in `YAFNET.Core`.
  This is the split that already exists, and it lets custom page assemblies reference only Types.
- Keep behaviour identical. Refactoring PRs do not change behaviour. If a bug is found, fix it in
  its own commit.

## Index

- [10-json-system-text-json.md](10-json-system-text-json.md): parts 10-01 … 10-08
- [20-services-overview.md](20-services-overview.md): parts `20-01` … `20-13`
- [30-pages-overview.md](30-pages-overview.md): parts `30-01` … `30-09`
- [40-notifications-overview.md](40-notifications-overview.md): parts `40-01` … `40-08`
- [50-efcore-overview.md](50-efcore-overview.md): parts `50-01` … `50-15`
- [60-reference-scenario.md](60-reference-scenario.md): acceptance checklist for the extension points

## Suggested timeline (critical path in bold)

```
10-01..10-07 JSON ─────────────┐
**20-01 foundation** → **20-02 access** → **20-03 posting** → **20-05 queries** → **20-06 accounts** → 20-04/07/08/09/10/11/12 → 20-13
                               │            │                      │
                               │            ├→ 30-01 → 30-02 → 30-03 → 30-04 → 30-05 → 30-06 → 30-07 → 30-08 → 30-09
                               │            └→ 40-01 → 40-02 → 40-03 → 40-04 → 40-05 → 40-06 → 40-07 (→ 40-08)
                               └→ (after 20-03/05/06) **50-01 seam** → 50-02 → 50-03 → 50-05 → 50-06 → 50-07 → 50-08 → 50-09 → 50-10
                                                     → 50-04 migrations → 50-11 search → 50-12 → (release EF/PostgreSQL) → 50-13 → 50-14; 50-15 after 30-07
```

The 50-01 seam is mechanical and can start before 20-x is complete. The EF ports (50-07+)
should wait until the matching 20-x area is done, so each query is ported once.

## Schema changes from workstreams 30/40

30-04 `GroupPageAccess`, 30-08 `ExternalLink`, 40-02 `Activity` columns, 40-03
`UserNotificationPreference`, (40-08 outbox). While OrmLite is the engine, they are OrmLite
migrations (`YAFNET.Core/Migrations/Migration1009+`), and 50-02/50-04 include them in the EF
baseline. If 50-04 is already done when one of them starts, add it to **both**.

## Open decisions (owner to confirm)

1. Cut-off release for upgrading pre-EF databases directly (50-04 §4).
2. MySQL EF provider (Pomelo vs Oracle) and the fate of the second SQLite variant (50-13).
3. Default search provider on PostgreSQL after 50-11 (Lucene stays the default in the plan).
4. Whether moderators get in-app notifications for approval/report queues by default (40-07).
5. Whether `ForumPages` stays permanently (plan: yes, plus `PageKey`), or is phased out after 30-x.
