# 20-13 step 4 – The public API of the forum (draft for approval)

Status: **draft**. Nothing is hidden yet. This document proposes which public types of the forum are its API for
custom pages and extensions, how that API is versioned, and the order in which the rest is hidden. Phase 2 (applying
it) starts after the owner approves or changes it.

## Summary

- **The public API cannot be `YAFNET.Types` alone.** A custom page derives from `CustomForumPage` and an extension
  implements `IForumExtension`; both are in `YAFNET.Core` (30-01, 30-07), the policies are in `YAFNET.Core` (30-04),
  and the tag helpers in `YAFNET.Web`. The sample extension references Core and Web. The proposal: `YAFNET.Types`
  holds the abstractions (services, pages, navigation, notifications, models), and a **small, named part of Core and
  Web** is public API too: the page base class, the extension API, the security attributes and requirements, the host
  integration (`AddYafCore`, `UseYafCore`, ...), and a few tag and HTML helpers.
- **Three groups.** Of the 1,457 public types in the eight assemblies:

  | Group | Types | What it means |
  | --- | ---: | --- |
  | Supported (public API) | 387 | Documented, semantically versioned, covered by an API snapshot test. |
  | Public but unsupported | 506 | Must stay `public` (other forum assemblies, the views, MVC/SignalR reflection, the `YAFNET.RazorPages` package), but may change in any release. Marked `[EditorBrowsable(Never)]` where they sit in a supported namespace; whole namespaces are listed below. |
  | Internal | 564 | Not needed outside their assembly (or only by the forum's own assemblies and tests): `internal`, with `InternalsVisibleTo` for the forum's assemblies and test projects. |

- **Two code changes must come first**, or hiding breaks the forum silently: the `[ExportService]` scan uses
  `GetExportedTypes()` (an internal service would not be registered), and `IServiceLocatorExtensions.GetRepository<T>`
  pulls the whole data layer (`IRepository<T>`, `IDbAccess`, `IDbInformation`) into the supported API.
- **Versioning**: one version for all packages (as today), semantic versioning of the supported group only, this
  refactoring released as **5.0.0**, and an **API snapshot test** rather than `Microsoft.CodeAnalysis.PublicApiAnalyzers`
  (the analyzer cannot tell supported from unsupported public types; it would make every change in the 506 unsupported
  types a build error).

## How the inventory was made

The numbers come from the compiled assemblies at `fa80edfcd`, not from reading the sources:

1. **Every public type** (top-level and nested, without compiler-generated types such as the C# 14 extension
   markers) of `YAF.Types`, `YAF.Core`, `YAF.Configuration`, `YAF.Web`, `YAF.Data.EF` and the three EF provider
   assemblies, read with `System.Reflection.Metadata`.
2. **Who uses it**: the type references of every other assembly: the web project `YAF.dll` (its pages **and** its
   compiled views), `YAF.Web`, the OrmLite and EF data providers, `YAFNET.UI.Chat`, the sample extension and the test
   projects.
3. **What an extension uses**: the sample extension (below), `docs/extensions.md`, the services catalogue, the
   reference scenario (60), and `YAFNET.UI.Chat` (a published add-on that predates 30-x, so it shows what extensions
   did before).
4. **The closure**: starting from the supported seeds, every type in a public or protected signature (base types,
   interfaces, parameters, return types, properties, fields, generic arguments) is supported too, otherwise the
   supported API exposes a type that may change without notice. 77 types are supported only because of this rule;
   they are the borderline cases below.
5. **Grouping**: a default per namespace, then exceptions per type. A type the default would make internal stays public
   (unsupported) when the web project uses it (views and pages compile against it; a website that overrides a view of
   the `YAFNET.RazorPages` package compiles it in its own assembly, where `InternalsVisibleTo` does not help), or when a
   framework needs it public (MVC controllers, tag helpers, view components).

The per-type list (type, group, users, reason) and the scripts are kept outside the repository, in the shared notes
folder of the 20-13 sessions (`20-13-public-api/classified.tsv`). Phase 2 turns the rules into the snapshot test, which
then is the list in the repository.

## What an extension uses today

**The sample extension** (`samples/YAFNET.Sample.Extension`) references, from the metadata of its assembly:

| Assembly | Types and members |
| --- | --- |
| `YAF.Types` | `ForumPageDescriptorAttribute`, `PageKey` (implicit conversion), `PageKind`, `PageAudience`; `INotificationService` (`SendAsync`, `MarkReadAsync`), `NotificationRequest`, `NotificationResult.Recipients`, `NotificationType`, `NotificationChannels`, `RecipientSpec.Admins`, `EntityRef`; `INavigationContributor`, `NavItem`, `NavMenu`; `IServiceLocator`, `IHaveServiceLocator`, `IServiceLocatorExtensions.Get`, `IHaveLocalization`, `IHaveLocalizationExtensions.GetText`; `ICurrentForumUser`, `IForumActor.IsGuest`, `ILinkBuilder.Redirect`; `ButtonStyle`, `MessageTypes` |
| `YAF.Core` | `IForumExtension`, `IForumExtensionBuilder` (`AddPages`, `AddNavigation`, `AddLanguageResources`, `AddSettings`, `AddNotificationTypes`), `IForumExtensionContext.BoardId`, `IExtensionSettingsService` (`Get`, `Save`); `CustomForumPage` (constructor), `ForumPage.PageBoardContext`; `BoardContext.Notify`, `UserPageBase.IsGuest`, `UserPageBase.PageUserID` |
| `YAF.Web` | `ForumPageLinkTagHelper` (`yaf-page`), `ButtonHelper`, `LocalizedTextHtmlHelper.LocalizedText` |

**The documented extension points** add to this: the services of the catalogue (with `IForumActor`, `IForumActorFactory`,
`ServiceResult`), `ILinkBuilder`, the page security (`[ForumSecurity]`, `IPageSecurityRule`, `PageSecurityContext`), the
requirements and policies (`ForumRoleRequirement`, `OwnerRequirement`, `IHaveOwner`, `IForumRequirement`,
`AddForumAuthorization`), the language sources (`EmbeddedLanguageResourceSource`, `FileLanguageResourceSource`), the
external links (`IExternalLinkService`, `IExternalLinkRenderer`, `ExternalLinkRef`, `PostingOptions.ExternalLink`),
the notification extension points (`INotificationTypeProvider`, `IRecipientResolver`, `INotificationRenderer`,
`INotificationChannel`), the events (`IHandleEvent<T>`, `TopicDeletedEvent`, `UserDeletedEvent`, ...), and the host
integration (`AddYafCore`, `AddForumExtension<T>`, `UseYafCore`, `MapYafHubs`).

**`YAFNET.UI.Chat`** shows what extensions used before 30-x: `BoardContext.Current`, `IServiceLocator`,
`GetRepository<ChatMessage>()`, `IDbAccess` with OrmLite (`CreateTableIfNotExists`), `BoardSettings`, `IAvatars`,
`IDateTimeService`, `ITheme`, `ILinkBuilder`, `HtmlTagHelper`, `ValidationHelper`. Its own table goes through the
forum's repository, because there is no other way to store extension data until 50-15.

**The EF entity model** (50-02): the entities are the classes of `YAF.Types.Models`; the EF configurations, stores,
context factory and migrations are implementation. Extension data (50-15) is not built yet, so nothing of
`YAF.Data.EF` is supported now (see the borderline cases).

## The groups

**Supported (public API).** What a custom page or an extension compiles against, as documented in
`docs/extensions.md` and the services catalogue, plus everything their signatures reach. Changes follow the versioning
policy below.

**Public but unsupported.** Needed across the forum's own assemblies or by frameworks, not by extensions. They stay
`public` and are marked so that a developer sees it:

- a whole namespace that is unsupported (for example `YAF.Types.InputModels`, `YAF.Core.Controllers`,
  `YAF.Core.Model`) is listed as such in `docs/extensions.md` and in the snapshot test;
- an unsupported type in a supported namespace gets `[EditorBrowsable(EditorBrowsableState.Never)]`, which hides it
  from IntelliSense for package consumers and is read by the snapshot test;
- no `.Internal` namespaces for existing types: renaming the namespace of ~500 types changes some thousand files,
  including the views of both page trees and the views a website overrides from `YAFNET.RazorPages`, for no gain over
  the attribute. New unsupported code may use an `.Internal` namespace.

**Internal.** `internal`, with `InternalsVisibleTo` for the forum's own assemblies that need them (they ship together,
in lock-step) and the test projects (`YAF.Tests`, `YAF.Tests.EfParity`, `YAF.Tests.HostIntegration`,
`YAF.Tests.UpgradeTests`). `InternalsVisibleTo` is **not** given to the web project `YAF`, because its views are also
compiled at run time (`Razor.RuntimeCompilation` in the five web projects) and by websites that override them; what
the views need stays public (unsupported).

## Classification per assembly

Counts are public types (top-level and nested). "Supported" includes the types the closure rule adds; they are marked
in the borderline section.

| Assembly | Types | Supported | Unsupported | Internal |
| --- | ---: | ---: | ---: | ---: |
| `YAF.Types` | 683 | 334 | 282 | 67 |
| `YAF.Core` | 564 | 41 | 164 | 359 |
| `YAF.Configuration` | 7 | 5 | 2 | 0 |
| `YAF.Web` | 55 | 7 | 47 | 1 |
| `YAF.Data.EF` | 129 | 0 | 11 | 118 |
| `YAF.Data.EF.PostgreSQL` | 8 | 0 | 0 | 8 |
| `YAF.Data.EF.SqlServer` | 5 | 0 | 0 | 5 |
| `YAF.Data.EF.MySql` | 6 | 0 | 0 | 6 |
| **Total** | **1,457** | **387** | **506** | **564** |

### YAF.Types

| Namespace | Types | Supported | Unsupported | Internal | Reason |
| --- | ---: | ---: | ---: | ---: | --- |
| `YAF.Types` | 1 | 0 | 1 | 0 | The service-locator access class; plumbing. |
| `.Attributes` | 7 | 3 | 4 | 0 | `[ExportService]`, `ServiceLifetimeScope`, `[Inject]` are documented for extensions; the module/sort-order/JSON attributes are plumbing. |
| `.Constants` | 41 | 20 | 20 | 1 | Constants used in supported signatures (`ForumPages`, `ForumRight`, `MessageTypes`, ...) are supported; the others describe forum internals. |
| `.EventProxies` | 31 | 7 | 23 | 1 | Events an extension reacts to (user registered/approved/deleted, topic deleted, post published, message approved, roles changed); page-life-cycle and cache events stay unsupported. |
| `.Exceptions` | 6 | 0 | 6 | 0 | Thrown inside the forum, not part of a contract. |
| `.Extensions` | 16 | 2 | 13 | 1 | `ServiceResultExtensions`, `ForumActorExtensions` are supported; the general helpers (string, enumerable, session, ...) are not frozen. |
| `.Extensions.Data` | 3 | 0 | 3 | 0 | `IDbAccess` helpers: data plumbing. |
| `.Flags` | 29 | 29 | 0 | 0 | The flag wrappers of the supported models. |
| `.InputModels` | 51 | 2 | 49 | 0 | View models of the forum's pages; two leak into service signatures. |
| `.Interfaces` | 50 | 17 | 30 | 3 | Service locator, localization, ownership, cache: supported; modules, tasks, BBCode rules, pagers: unsupported. |
| `.Interfaces.Auth` | 1 | 0 | 0 | 1 | Not used anywhere. |
| `.Interfaces.CheckForSpam` | 1 | 0 | 1 | 0 | Spam check plumbing. |
| `.Interfaces.Data` | 8 | 5 | 3 | 0 | `IEntity`, `IHaveID` (the models implement them) are supported; repository and `IDbAccess` are borderline (see below). |
| `.Interfaces.Data.Stores` | 60 | 0 | 0 | 60 | The data seam of 50-01: only Core and the EF assemblies use it. |
| `.Interfaces.Events` | 9 | 6 | 3 | 0 | Handling and raising events. |
| `.Interfaces.Identity` | 3 | 0 | 3 | 0 | ASP.NET Identity helpers of the forum; `IMemberQueryService`/`IAccountService` cover extensions. |
| `.Interfaces.Services` | 73 | 49 | 24 | 0 | The services of the catalogue plus actor, link builder, external links, language sources, date/time, avatars, theme; the rest (legacy e-mail, digest, search indexer, spam, session, ...) stays unsupported. |
| `.Interfaces.Tasks` | 1 | 0 | 1 | 0 | Background task plumbing. |
| `.Modals` | 13 | 3 | 10 | 0 | View models of the forum's dialogs; three leak into service signatures. |
| `.Models` | 70 | 58 | 12 | 0 | The entities the services return (and the EF model of 50); the obsolete (Nntp, PMessage, ...) and the access views are unsupported. |
| `.Models.Identity` | 11 | 2 | 9 | 0 | `AspNet*` entities; only `AspNetUsers` is reached (`IUserAdminService.OpenUserAsync`). |
| `.Navigation` | 5 | 5 | 0 | 0 | Menu entries (30-05). |
| `.Notifications` | 29 | 27 | 2 | 0 | The notification pipeline (40-x); the render and preference services are the forum's own plumbing. |
| `.Objects` | 84 | 26 | 58 | 0 | Results of the supported services (`ServiceResult`, `ForumRights`, ...); the other DTOs (install, GitHub, mail, JSON grids, ...) are not frozen. |
| `.Objects.Commands.Accounts` | 9 | 9 | 0 | 0 | Commands and outcomes of `IAccountService`. |
| `.Objects.Commands.Admin` | 26 | 25 | 1 | 0 | Commands and lists of the admin services (except the test data report). |
| `.Objects.Commands.Posting` | 8 | 8 | 0 | 0 | Commands, options and outcomes of `IPostingService`. |
| `.Objects.Commands.Profiles` | 6 | 6 | 0 | 0 | Commands and outcomes of `IUserProfileService`. |
| `.Objects.Language` | 4 | 4 | 0 | 0 | Language resources (`ILanguageResourceSource`, `ILocalization`). |
| `.Objects.Model` | 19 | 13 | 6 | 0 | Query results of the supported services; the others are view models. |
| `.Pages` | 8 | 8 | 0 | 0 | Page keys, kinds, audiences and descriptors (30-01). |
| **Total** | **683** | **334** | **282** | **67** | |

### YAF.Core

| Namespace | Types | Supported | Unsupported | Internal | Reason |
| --- | ---: | ---: | ---: | ---: | --- |
| `YAF.Core` | 2 | 0 | 0 | 2 | Container bootstrap. |
| `.BBCode` | 5 | 0 | 1 | 4 | BBCode engine; `BBCodeControl` is the base of custom BBCode modules (a legacy extension point, kept public). |
| `.BBCode.ReplaceRules` | 9 | 0 | 0 | 9 | BBCode engine. |
| `.BaseModules` | 6 | 0 | 0 | 6 | Forum modules and module manager. |
| `.BasePages` | 9 | 3 | 6 | 0 | `CustomForumPage` (and its base `ForumPage`) is the page base class of extensions; the forum's own bases are used by the web project. |
| `.Context` | 8 | 3 | 5 | 0 | `BoardContext` (`PageBoardContext`) and its base `UserPageBase` are supported; the page-load steps are not. |
| `.Controllers` | 28 | 0 | 28 | 0 | MVC requires public controllers; not for extensions. |
| `.Controllers.Modals` | 13 | 0 | 13 | 0 | MVC requires public controllers; not for extensions. |
| `.Data` | 12 | 0 | 1 | 11 | Data engine switch and repository base (50-01/05). |
| `.Data.OrmLite` | 60 | 0 | 0 | 60 | OrmLite stores (50-01). |
| `.Events` | 17 | 0 | 1 | 16 | Event handlers of the forum. |
| `.Events.Cache` | 2 | 0 | 0 | 2 | Event handlers of the forum. |
| `.Extensibility` | 9 | 6 | 0 | 3 | The extension API (30-07); the implementations become internal, the registry stays public for the tests' `AddForumExtension(instance, registry)`. |
| `.Extensions` | 30 | 5 | 11 | 14 | Host integration (`AddYafCore`, `UseYafCore`, `MapYafHubs`, ...) and `FailureResult`/`NotifyIfFailed` are supported; helpers the views use stay public. |
| `.Filters` | 2 | 0 | 2 | 0 | Old authorization attributes on controllers. |
| `.ForumModules` | 5 | 0 | 0 | 5 | Background task modules. |
| `.Handlers` | 2 | 0 | 0 | 2 | Request handlers. |
| `.Helpers` | 44 | 0 | 20 | 24 | Helpers; the ones the views use stay public. |
| `.Hubs` | 6 | 0 | 6 | 0 | SignalR hubs; mapped by `MapYafHubs`. |
| `.Identity` | 4 | 0 | 0 | 4 | User and role stores of the forum. |
| `.Logger` | 2 | 0 | 0 | 2 | Event log logger. |
| `.Membership` | 1 | 0 | 0 | 1 | Legacy password hasher. |
| `.Middleware` | 12 | 0 | 0 | 12 | Middleware; registered through the `Use...` extensions. |
| `.Migrations` | 30 | 0 | 0 | 30 | OrmLite migrations. |
| `.Model` | 54 | 0 | 54 | 0 | Repository extensions: the views still call them (24 views). |
| `.Modules` | 6 | 0 | 0 | 6 | Autofac modules of the forum. |
| `.Navigation` | 2 | 0 | 0 | 2 | Implementations of the navigation API. |
| `.Notifications` | 14 | 0 | 1 | 13 | Implementations of the notification pipeline. |
| `.Pages` | 3 | 0 | 1 | 2 | Page registry implementation; the built-in provider is used by the web project. |
| `.Security` | 5 | 3 | 1 | 1 | `[ForumSecurity]`, `IPageSecurityRule`, `PageSecurityContext` are supported; the pipeline is not. |
| `.Security.Authorization` | 18 | 15 | 0 | 3 | Requirements, policies, claims of 30-04; the handler, claims transformation and authorization implementation become internal. |
| `.Security.PageRules` | 14 | 0 | 0 | 14 | The forum's page rules (30-03). |
| `.Services` | 51 | 2 | 7 | 42 | Service implementations (`[ExportService]`); a few are used by the views. |
| `.Services.Access` | 1 | 0 | 0 | 1 | Service implementations. |
| `.Services.Accounts` | 1 | 0 | 0 | 1 | Service implementations. |
| `.Services.Actors` | 3 | 0 | 0 | 3 | Service implementations. |
| `.Services.Admin` | 24 | 2 | 0 | 22 | Service implementations; `ISettingsAdminService` and its command are supported. |
| `.Services.Cache` | 3 | 0 | 0 | 3 | Service implementations. |
| `.Services.CheckForSpam` | 3 | 0 | 0 | 3 | Service implementations. |
| `.Services.Import` | 1 | 0 | 0 | 1 | Service implementations. |
| `.Services.Localization` | 5 | 2 | 1 | 2 | The two language sources of 30-06 are supported; the localizer is not. |
| `.Services.Moderation` | 2 | 0 | 0 | 2 | Service implementations. |
| `.Services.Posting` | 2 | 0 | 0 | 2 | Service implementations. |
| `.Services.Profiles` | 4 | 0 | 0 | 4 | Service implementations. |
| `.Services.Queries` | 2 | 0 | 0 | 2 | Service implementations. |
| `.Services.Social` | 3 | 0 | 0 | 3 | Service implementations. |
| `.Services.Syndication` | 1 | 0 | 0 | 1 | Service implementations. |
| `.Tasks` | 12 | 0 | 1 | 11 | Background tasks. |
| `.Utilities` | 4 | 0 | 2 | 2 | Utilities; the ones the views use stay public. |
| `.Utilities.MinifyUtils` | 1 | 0 | 0 | 1 | Utilities. |
| `.Utilities.StringUtils` | 7 | 0 | 2 | 5 | Utilities; the diff used by the views stays public. |
| **Total** | **564** | **41** | **164** | **359** | |

### YAF.Configuration

| Namespace | Types | Supported | Unsupported | Internal | Reason |
| --- | ---: | ---: | ---: | ---: | --- |
| `YAF.Configuration` | 4 | 2 | 2 | 0 | `BoardSettings` is read through `PageBoardContext.BoardSettings`; `Config` and the collection are plumbing. |
| `.Pattern` | 3 | 3 | 0 | 0 | Reached through the public constructor of `BoardSettings` and `BoardContext.Vars` (borderline). |
| **Total** | **7** | **5** | **2** | **0** | |

### YAF.Web

| Namespace | Types | Supported | Unsupported | Internal | Reason |
| --- | ---: | ---: | ---: | ---: | --- |
| `.BBCodes` | 10 | 0 | 10 | 0 | BBCode modules, created by the type name stored in the `BBCode` table; examples for custom modules. |
| `.Extensions` | 1 | 0 | 1 | 0 | Used by the views. |
| `.HtmlHelpers` | 26 | 4 | 22 | 0 | `LocalizedText`, `Icon`, `UserLink`, `DisplayDateTime` are supported; the others render forum markup. |
| `.TagHelpers` | 17 | 3 | 14 | 0 | `yaf-page` links, buttons, alerts are supported; the others render forum markup. |
| `.ViewFeatures` | 1 | 0 | 0 | 1 | Not used outside. |
| **Total** | **55** | **7** | **47** | **1** | |

### YAF.Data.EF

| Namespace | Types | Supported | Unsupported | Internal | Reason |
| --- | ---: | ---: | ---: | ---: | --- |
| `YAF.Data.EF` | 10 | 0 | 7 | 3 | Context, names and provider interfaces: used by the provider assemblies (and later by 50-15). |
| `.Configurations` | 68 | 0 | 0 | 68 | Entity configurations. |
| `.Infrastructure` | 4 | 0 | 0 | 4 | Context factory and module. |
| `.Migrations` | 4 | 0 | 4 | 0 | Used by the provider assemblies' migrations. |
| `.Stores` | 43 | 0 | 0 | 43 | EF stores. |
| **Total** | **129** | **0** | **11** | **118** | |

### YAF.Data.EF.PostgreSQL

| Namespace | Types | Supported | Unsupported | Internal | Reason |
| --- | ---: | ---: | ---: | ---: | --- |
| `YAF.Data.EF.PostgreSQL` | 6 | 0 | 0 | 6 | Provider registration (found by the module scan). |
| `.Migrations` | 2 | 0 | 0 | 2 | EF migrations (found by EF). |
| **Total** | **8** | **0** | **0** | **8** | |

### YAF.Data.EF.SqlServer

| Namespace | Types | Supported | Unsupported | Internal | Reason |
| --- | ---: | ---: | ---: | ---: | --- |
| `YAF.Data.EF.SqlServer` | 4 | 0 | 0 | 4 | Provider registration. |
| `.Migrations` | 1 | 0 | 0 | 1 | EF migrations. |
| **Total** | **5** | **0** | **0** | **5** | |

### YAF.Data.EF.MySql

| Namespace | Types | Supported | Unsupported | Internal | Reason |
| --- | ---: | ---: | ---: | ---: | --- |
| `YAF.Data.EF.MySql` | 5 | 0 | 0 | 5 | Provider registration. |
| `.Migrations` | 1 | 0 | 0 | 1 | EF migrations. |
| **Total** | **6** | **0** | **0** | **6** | |

## Borderline cases

Each needs a decision; the recommendation is in bold.

1. **`IServiceLocatorExtensions.GetRepository<T>()` leaks the data layer.** `IServiceLocatorExtensions.Get<T>()` is
   supported (every page uses `this.Get<T>()`), and the same class has `GetRepository<T>()`, which returns
   `IRepository<T>`, which exposes `IDbAccess` and `IDbInformation`. **Move `GetRepository<T>` (and the other
   data members, if any) into a separate class in the same namespace (`ServiceLocatorRepositoryExtensions`), marked
   unsupported.** Source compatible (same namespace, same call syntax), binary breaking, so it goes into 5.0.0. Then
   `IRepository<T>`, `IDbAccess`, `IDbInformation` are unsupported, not supported.
2. **`IRepository<T>` and `IDbAccess` themselves** cannot be internal: 24 views of the web project still call
   repositories (35 calls; the layering test of 20-13 parses only the `.cs` files), the OrmLite providers implement
   `IDbAccess`, and `YAFNET.UI.Chat` stores its messages through them. **Public, unsupported, until the views use
   services and 50-15 gives extensions their own data.** Then they can become internal (with `InternalsVisibleTo` for
   Core, the data providers and the tests).
3. **`YAF.Core.Model` (54 repository extension classes)**: the same reason (the views). **Unsupported**, internal later.
4. **`BoardContext` and `UserPageBase`.** `ForumPage.PageBoardContext` is how a page reads the user and the board
   (`PageUserID`, `IsGuest`, `IsAdmin`, `BoardSettings`, `Notify`), so the type is supported. But its members expose
   the page-load plumbing: `Vars` (`TypeDictionary`), `Globals` (`ContextVariableRepository`), `InlineElements`,
   `SessionMessageService`, `CurrentForumController` (`ForumBaseController`), `PageData` (`PageQueryData`,
   `UserLazyData`, `UserRequestData`, `PageLoad`), `PageLinks` (`PageLink`), `Settings` (`ControlSettings`). They
   bring 14 types into the supported group. **Mark these members `[EditorBrowsable(Never)]` and let the closure rule
   skip them**, which leaves the 14 types unsupported. Longer term an `IForumPageContext` interface in Types (user,
   board, settings, notify) could replace `BoardContext` in the supported API.
5. **`BoardSettings`** (`YAF.Configuration`, ~200 properties) is reached through `BoardContext.BoardSettings` and
   `PageSecurityContext.Settings`. **Supported, read only**: a new setting is a minor change, removing or renaming one
   is breaking. Its public constructor brings `RegistryDictionary` and `RegistryDictionaryOverride`; **mark the
   constructor unsupported**, so they stay unsupported. The five enums it brings (`BotSpamService`, `SpamService`,
   `SpamPostHandling`, `EnterMode`, `CollapsiblePanelState`) stay supported.
6. **View models in service signatures.** `IUserProfileService.UpdateProfileAsync` takes `EditProfileInputModel`,
   `IPollService.GetPollEditAsync` returns `PollEditInputModel`, and `IProfileDefinitionAdminService.SaveAsync` /
   `IMedalAdminService.SaveGroupAward` / `SaveUserAwardAsync` take `*Modal` classes. **Supported for now** (they are in
   the signatures). Replacing them with command types is a breaking change for 6.0 or for 5.0 if it is done before the
   release; it is not part of this step.
7. **`IUserAdminService.OpenUserAsync`** returns `AspNetUsers` (and `VAccess`), so these two models are supported while
   the rest of `YAF.Types.Models.Identity` is not. **Accept**; an extension may need the e-mail of a user.
8. **`YAF.Types.Models` as a whole** (58 of 70 supported, 33 reached by the services). The entities are the return types
   of the services and the EF model. **Supported as data shapes, with the rule that writes go through the services**;
   the OrmLite attributes on them are not part of the contract. A new column is a minor change, a removed or renamed
   one is breaking. The obsolete models (`Nntp*`, `PMessage`, `UserPMessage`, `FileExtension`, `PollGroupCluster`),
   `MessageReportedAudit` and the access views other than `VAccess` are unsupported.
9. **`ForumPages`** (the enum of the built-in pages) is supported: `ILinkBuilder.GetLink(ForumPages.Topics, ...)` is how
   a page links to the forum, and the catalogue uses it. This settles open decision 5 of the overview for the 5.x
   line: the enum stays, values are only appended (the admin page access stores names, not numbers).
10. **`ForumPage`** (the base of `CustomForumPage`) is supported through the base class. Its protected members are
    API. The forum's other base pages (`ForumPageRegistered`, `AdminPage`, `ModerateForumPage`, `ProfilePage`,
    `AccountPage`, `InstallPage`) are unsupported: custom pages use descriptors (30-01, 30-03).
11. **`AddForumExtension(instance, registry)`** brings `ForumExtensionRegistry`; the host-integration tests use it.
    **Keep the registry public, unsupported, and mark the overload `[EditorBrowsable(Never)]`.**
12. **`YAF.Data.EF`**: `YafDbContext`, `YafDbNames`, `IYafDbProvider` and `YafMigration` are used by the provider
    assemblies. **Unsupported now**; 50-15 decides what an extension's own `DbContext` needs, and that becomes supported
    then.
13. **BBCode modules** (`BBCodeControl` in Core, the modules in `YAF.Web.BBCodes`): a custom BBCode names a module class
    in the `BBCode` table, and the forum creates it by type name. A legacy extension point. **Public, unsupported**;
    promote it if custom BBCode modules should be supported.
14. **Forum modules, background tasks, `IBaseForumModule`, `IBackgroundTask`, `[Module]`**: older extension points the
    sample and the docs don't use. **Unsupported**; an extension uses `ConfigureServices`/`ConfigureContainer` and
    hosted services.
15. **The general helpers** (`StringExtensions`, `EnumerableExtensions`, `HtmlTagHelper`, `ValidationHelper`, ...) are
    used by `YAFNET.UI.Chat` and the views. **Unsupported**: freezing utility classes would block every clean-up.
    `YAFNET.UI.Chat` is built from this repository and ships with each release, so it can use unsupported types.
16. **`ITheme`, `IAvatars`, `IDateTimeService`, `IUserDisplayName`**: not in the catalogue, but a page that shows users
    needs them (`YAFNET.UI.Chat` does). **Supported.** `IMailService`, `ISearch`, `IFormatMessage` (rendering BB code)
    are **unsupported** until an extension needs them; adding them later is a minor change.

If the recommendations 1, 4, 5 and 11 are taken, about 20 types move from supported to unsupported (roughly 367
supported, 526 unsupported, 564 internal).

## Changes before anything is hidden

These keep the behaviour and make hiding safe:

1. **`[ExportService]` scan.** `AssemblyExtensions.FindClassesWithAttribute` uses `GetExportedTypes()`. 71 of the
   types proposed as internal are `[ExportService]` classes; made internal, they would silently not be registered.
   Change the scan to `GetTypes()` (non-abstract classes), after checking that no non-public `[ExportService]` class
   exists today (it would start being registered). A test compares the registered services before and after.
2. **Autofac scans** (`RegisterAssemblyTypes` for modules, event handlers, page rules, navigation contributors,
   notification type providers, stores, migrations) include non-public types; a test registers an internal sample of
   each to prove it.
3. **The leak fixes** of the borderline cases 1, 4, 5 and 11 (moving `GetRepository<T>`, the
   `[EditorBrowsable(Never)]` members).
4. **Frameworks that need public types**: MVC controllers (`YAF.Core.Controllers*`), tag helpers, view components and
   page models stay public. SignalR hubs stay public (they are mapped from Core, but a website may map them itself).
   EF configurations and migrations, Autofac modules and middleware may be internal.

## Versioning policy

**Packages and versions.** `YAFNET.Types`, `YAFNET.Configuration`, `YAFNET.Core`, `YAFNET.Web`, the
`YAFNET.Data.*` providers, `YAFNET.RazorPages` and `YAFNET.UI.Chat` keep **one version** (today 4.1.1 from
`Directory.Build.props`). They are not compatible across versions (Core implements Types' interfaces, and with
`InternalsVisibleTo` they share internals), so the dependencies between them become exact (`[5.0.0]` in the nuspec
files instead of the minimum `5.0.0`).

**Semantic versioning (SemVer 2.0) of the supported group:**

- **Major**: a breaking change to the supported API.
- **Minor**: new supported API, new extension points, new settings, schema migrations that only add.
- **Patch**: fixes without API changes.
- The unsupported group may change in a minor release (named in the release notes when it is notable); the internal
  group in any release.
- **This refactoring is 5.0.0.** It already breaks 4.x code (the non-actor `IFriends` methods, the page flags of
  `ForumPage`, the service signatures of 20-x), and hiding types belongs in the same major.

**What is breaking** (in the supported group):

- removing or renaming a type, member, parameter or enum value; changing a signature, return type, base type or
  generic constraint; making a type sealed or abstract; changing a property from read/write to read only;
- adding a member to an interface that **extensions implement** without a default implementation: `IForumExtension`,
  `INavigationContributor`, `IPageSecurityRule`, `IForumRequirement`, `ILanguageResourceSource`,
  `INotificationTypeProvider`, `INotificationChannel`, `IRecipientResolver`, `INotificationRenderer`,
  `IExternalLinkRenderer`, `IHandleEvent<T>`/`IHandleEventAsync<T>`. Adding members to interfaces that only the forum
  implements (the services, `ILinkBuilder`, `IForumActor`, ...) is **not** breaking; those interfaces are documented as
  "not for implementation";
- behaviour that callers rely on: the access checks of a service, which `ServiceFailure` it returns, the events it
  raises, the meaning of a page key, route or descriptor field, the defaults of a notification type;
- removing or renaming a column of a supported model or a board setting.

**What is not breaking**: new types, members, overloads, optional parameters at the end of a method that only the
forum implements, new enum values (except in `[Flags]` enums an extension stores), new settings, new columns, any
change to the unsupported and internal groups.

**Deprecation.** A supported member is marked `[Obsolete("Use X; removed in 6.0")]` for at least one minor release
before it is removed in the next major. The repository forbids `[Obsolete]` today through Sonar S1133 ("deprecated
code should be removed"), which is an error because warnings are errors. **S1133 has to be set to `none` (or
`suggestion`) in `.editorconfig`** so that the forum can deprecate API at all.

**Checking it: an API snapshot test, not the analyzer.** Recommendation:

- A unit test in `YAFNET.Tests` (`Architecture/PublicApiTests`) reads the supported types of `YAF.Types`, `YAF.Core`,
  `YAF.Configuration` and `YAF.Web` by reflection (public, not `[EditorBrowsable(Never)]`, not in an unsupported
  namespace), writes their public and protected signatures as sorted text, and compares it with
  `docs/api/public-api.txt`. A difference fails the test; `YAF_RECORD_SNAPSHOTS=1` writes the file again (the
  convention of `MenuSnapshotTests`). Every change to the API is a diff of that file in the pull request.
- A second test checks the closure: no supported signature uses an unsupported or internal type.
- Why not `Microsoft.CodeAnalysis.PublicApiAnalyzers` (`PublicAPI.Shipped.txt`/`Unshipped.txt`): it tracks **every**
  public symbol and cannot exclude the unsupported group, so its files would list all ~900 public types of these
  assemblies, and with `TreatWarningsAsErrors` every change in an unsupported type would be a build error (RS0016,
  RS0017) until the file is edited. Its support for C# 14 extension blocks, which the forum uses, would also need
  checking. It could be added later to `YAFNET.Types` alone, once Types is mostly supported.

## Order of hiding

Each step is one commit; after each: the five web projects build (`dotnet msbuild <proj> -t:Compile -restore`), the
sample extension builds, the unit tests and the sample's host tests pass.

1. **Prerequisites** (behaviour-neutral): the `[ExportService]` scan and its test, the Autofac scan test, `S1133`.
2. **Snapshot and closure tests**, recording the supported group as it is (no visibility change). From here on every
   change is visible in `docs/api/public-api.txt`.
3. **Leak fixes**: move `GetRepository<T>`, the `[EditorBrowsable(Never)]` members of `BoardContext`/`UserPageBase`,
   the `BoardSettings` constructor, `AddForumExtension(instance, registry)`. The snapshot shrinks.
4. **Mark the unsupported types** in supported namespaces with `[EditorBrowsable(Never)]` (Types first, then Core and
   Web), and list the unsupported namespaces in `docs/extensions.md`. Still no visibility change.
5. **`InternalsVisibleTo`**: one shared item list (forum assemblies and test projects) in `Directory.Build.props`
   or per project.
6. **Hide, smallest risk first** (counts are internal types):
   1. EF provider assemblies (19) and `YAF.Data.EF` configurations, stores, infrastructure (118);
   2. `YAF.Types`: the store interfaces (60) and the unused types (7);
   3. `YAF.Core.Data`, `YAF.Core.Data.OrmLite` (71), `YAF.Core.Migrations` (30);
   4. `YAF.Core.Security.PageRules` and the security and extensibility implementations (21);
   5. BBCode engine and rules, base modules, forum modules, Autofac modules (30);
   6. middleware, identity stores, logger, membership, handlers, cache (24);
   7. event handlers, navigation, pages and notification implementations (35);
   8. tasks (11);
   9. the service implementations (89, mostly `[ExportService]` classes);
   10. helpers, extensions, utilities and the container bootstrap that only Core uses (48), and `YAF.Web.ViewFeatures` (1).
7. **Documentation**: `docs/extensions.md` gets "What you can use" (the supported namespaces and types, a link to
   `docs/api/public-api.txt`) and the versioning policy; the services catalogue notes which interfaces are "not for
   implementation".

`YAFNET.RazorPages` and `YAFNET.UI.Chat` build against the packages (4.1.1 on NuGet), so they can't be built here;
they use only types the web project uses too (the RazorPages pages and views are a copy of the web project's), and
the web project is built after each step. The themes are SASS (`YAFNET.ThemeKit`) and have no C# dependency.

## Later, not part of this step

- Move the 24 views off the repositories (into services or page models); then `YAF.Core.Model`, `IRepository<T>`
  and `IDbAccess` can become internal.
- 50-15 (extension data): decide the supported part of `YAF.Data.EF`; `YAFNET.UI.Chat` moves to it.
- Replace the view models in service signatures with commands (borderline 6).
- An `IForumPageContext` in Types for the supported part of `BoardContext` (borderline 4).

## Decisions requested

1. The three groups and the classification above (with the 16 borderline recommendations).
2. Supported API across Types **and** a named part of Core and Web (not Types alone).
3. `[EditorBrowsable(Never)]` plus documented namespaces for the unsupported group; no `.Internal` renames.
4. One version for all packages, exact dependencies between them, release as 5.0.0.
5. S1133 off, so that `[Obsolete]` can be used for deprecation.
6. The API snapshot test instead of `PublicApiAnalyzers`.
7. The order of hiding.

## Implementation notes (phase 2)

Approved as written (owner, 2026-12-07). One commit per step; after each: the five web projects compile, the sample
extension builds (`dotnet build`: `-t:Compile` leaves out its embedded language files, and the host tests then fail
on the missing texts), `YAFNET.Tests` (29 known Lucene failures) and the sample's host tests (`ExtensionTests`, 8).

1. **Prerequisites.** `AssemblyExtensions.FindClassesWithAttribute` reads `GetTypes()` (non-abstract classes) instead
   of `GetExportedTypes()`; no non-public `[ExportService]` class existed, so the registered services are the same.
   `Architecture/InternalTypeScanTests`: the export scan, the Autofac type scan (`RegisterAssemblyTypes().AssignableTo`)
   and the module scan (`BaseModule.RegisterBaseModules`) find internal classes. Sonar S1133 is off in
   `.editorconfig`.
2. **`GetRepository<T>`** moved from `IServiceLocatorExtensions` into `ServiceLocatorRepositoryExtensions` (same
   namespace `YAF.Types.Interfaces`, `[EditorBrowsable(Never)]`): source compatible, no caller changed. Verified
   together with step 1 (the edit was made while step 1's run was in progress).
3. **Snapshot test.** `Architecture/PublicApiTests` writes the supported types (rules in `PublicApi`: the supported
   namespaces, the supported types of other namespaces, minus `[EditorBrowsable(Never)]` types and members) with their
   public and protected members to `docs/api/public-api.txt`, sorted, and compares; `YAF_RECORD_SNAPSHOTS=1` records it.
   C# 14 extension blocks appear as their static methods (receiver first), the marker types are skipped. A second
   test checks that the sample extension imports only namespaces with supported types. The first snapshot has 546
   types: the unsupported types of the supported namespaces are not marked yet (step 5).
4. **Leak fixes and the closure test.** `PublicApiTests.The_Public_API_Uses_Only_Supported_Types` fails when a supported
   signature (base type, interface, member, parameter, generic argument) names a type that is neither supported nor
   a framework type; it lists all violations. Marked `[EditorBrowsable(Never)]` (decisions 3-5): `BoardContext`
   `CurrentForumController`, `Globals`, `SessionMessageService`, `InlineElements`, `Settings`, `Vars`;
   `UserPageBase.PageData`, `PageLinks`; the full `BoardSettings` constructor and `Registry`, `RegistryBoard`; the
   `AddForumExtension` overload that takes a registry; `ForumExtensionRegistry` and `ForumExtensionBuilder`. The test
   also found three types the inventory had left supported, marked here rather than in step 5: `IRepositoryExtensions`
   (its `Fire*` methods take `IRepository<T>`), `ITestDataService` (`TestDataInputModel`) and `TopicDiscussionModel`
   (`QuickReplyModal`); all three are used only by the forum. No code changed, only attributes.
5. **Unsupported types marked** (step 4 of the order above). 165 public types of the supported namespaces got
   `[EditorBrowsable(Never)]` (the inventory's 169 less the 4 marked in note 4), all in `YAF.Types`:
   `Objects` 64, `Interfaces` 29, `Interfaces.Services` 23, `Constants` 21, `Models` 12, `Objects.Model` 6,
   `Attributes` 4, `Interfaces.Events` 3, `Notifications` 2, `Objects.Commands.Admin` 1. Only attributes and
   `using System.ComponentModel;` changed. The snapshot has 376 types (541 after note 4).
   `PublicApi.UnsupportedNamespaces` lists the 70 namespaces with public types that are not supported, and a fourth
   test fails when a namespace is in neither list (or a listed one has no public types any more);
   `docs/extensions.md` has the same list under "Unsupported namespaces". The 10 types of supported namespaces that
   the inventory makes `internal` were left for the hiding (notes 8 and 10).
6. **`InternalsVisibleTo`** (step 5 of the order). One conditioned item list in `yafsrc/Directory.Build.props`:
   `YAF.Types`, `YAF.Configuration`, `YAF.Core`, `YAF.Web` and every `YAF.Data*` assembly give access to each other
   and to `YAF.Tests`, `YAF.Tests.EfParity`, `YAF.Tests.HostIntegration` and `YAF.Tests.UpgradeTests`; not to the web
   project `YAF` or the sample. The assemblies are not strong-named, so the names suffice. The single entry of
   `YAFNET.Data.SqlServer.csproj` (to `YAF.Tests`) is now part of the list. Nothing is `internal` yet.
7. **Hidden, area 1: the EF assemblies** (137 types `internal`). `YAF.Data.EF`: the 68 entity configurations, the
   43 stores (`EfEntityStore<T>`, `EfKeyedEntityStore<T>` and the nested `SearchHit` included), the 4
   infrastructure types (`EfDataModule`, `YafDbContextFactory`, `IYafDbContextFactory`, the OrmLite null-semantics
   interceptor), `YafModel`, `YafModelCacheKeyFactory`, `YafDbContextOptionsExtension`. The three providers: the
   Autofac modules, design-time factories, `*YafDbProvider`, maintenance and full-text SQL, names, the MySQL lock
   interceptor and the migrations (`Baseline`, PostgreSQL `FullTextSearch`; their designer parts have no modifier).
   EF finds migrations and the Autofac module scan finds modules among non-public types too. Still public
   (unsupported): `YafDbContext`, `IYafDbProvider`, `IYafMaintenanceSql`, `IYafFullTextSearchSql`, `YafDbNames`,
   the options and property-builder extensions and `YafMigration`/`YafMigrationSql`/`YafMigrator`/`YafMigrationNames`,
   as the document classifies them. `YAF.Tests.EfParity` (74, against the three servers) passes too.
8. **Hidden, area 2: the store interfaces of `YAF.Types`** (67 types `internal`): the 60 interfaces of
   `YAF.Types.Interfaces.Data.Stores` and the 7 types nothing outside the forum's assemblies uses
   (`ILocatablePageExtensions`, `INavigatablePage`, `IRequireStartupServices`, `IAuthBase`,
   `QueryCollectionExtensions`, `SimpleEvent`, `UpdateDBFailureType`). One public signature exposed a store: the
   constructor of `DataBroker` (public and unsupported, because `YAF`'s `Index` page uses it) is now `internal`;
   Core's `ServicesModule` creates it with a lambda already, and the seven test classes that registered it with
   `RegisterType<DataBroker>()` (Autofac sees only public constructors) register the same lambda.
   The mocking library proxies internal interfaces in two tests, so the `InternalsVisibleTo` list also names
   `DynamicProxyGenAssembly2` (Castle DynamicProxy; test-only, as the assemblies are not strong-named).
   `YAF.Types.Interfaces.Data.Stores` and `YAF.Types.Interfaces.Auth` have no public types any more and left the
   unsupported list. `verify.sh` now compares the failed unit tests by name with the 29 known Lucene failures; the
   earlier runs had 28 or 29 failures in total, so none was hidden by the old count-only check.
9. **Hidden, area 3: the OrmLite data layer** (101 types `internal`): 11 of `YAF.Core.Data` (`BasicRepository<T>`,
   `DbAccessProvider`, the engine selection `DataEngines`, `DataEngineScope`, `DataEngineSelector`, `DataEngineStores`,
   `DataStoreRegistration` and their helpers), the 60 OrmLite stores of `YAF.Core.Data.OrmLite` and
   the 30 types of `YAF.Core.Migrations` (the OrmLite migrations, `LegacySchemaAlignment`,
   `MembershipMigration`, `LegacyUser`). ServiceStack's `Migrator` finds migrations
   with `Assembly.GetTypes()`, so internal ones still run. `DbAccessBase` stays public (the five OrmLite provider
   assemblies derive from it). `YAF.Core.Data.OrmLite` and `YAF.Core.Migrations` have no public types any more and left
   the unsupported list. No other change was needed. `YAF.Tests.UpgradeTests` (9) pass.
10. **Hidden, area 4: security and extensibility implementations** (21 types `internal`): the 14 page rules of
    `YAF.Core.Security.PageRules` (their base `PageSecurityRule` included), `PageSecurityPipeline`,
    `ForumAuthorization`, `ForumAuthorizationHandler`, `ForumClaimsTransformation`, `ExtensionSettingsService`,
    `ForumExtensionBuilder` and `ForumExtensionInstaller`. The Autofac scan registers the rules and the services as
    before. The supported contracts (`IPageSecurityRule`, `PageSecurityContext`, `ForumSecurityAttribute`, the
    policies of `YAF.Core.Security.Authorization`) are unchanged. The snapshot loses the five implementations that
    were public in supported namespaces (`ExtensionSettingsService`, `ForumExtensionInstaller`, `ForumAuthorization`,
    `ForumAuthorizationHandler`, `ForumClaimsTransformation`); `YAF.Core.Security.PageRules` left the unsupported list.
11. **Hidden, area 5: BBCode engine, base modules, forum modules, Autofac modules** (30 types `internal`):
    `YAF.Core.BBCode` (4: `HighLighter`, `ProcessReplaceRules`, its provider, `ReplaceBlocksCollection`) and the
    9 replace rules of `YAF.Core.BBCode.ReplaceRules`; `YAF.Core.BaseModules` (6: `BaseForumModule`,
    `ModuleScanner`, `PageBBCodeRegistration`, `PmFriendNotification`, `StandardModuleManager<T>`, `StartStopWatch`);
    the 5 task modules of `YAF.Core.ForumModules`; the 6 Autofac modules of `YAF.Core.Modules`. All are found by the
    Autofac scans (`RegisterAssemblyTypes`, the module scan), which include internal types. The BBCode modules that
    the database names by type (`YAF.Web.BBCodes`) stay public. `YAF.Core.BBCode.ReplaceRules`, `YAF.Core.BaseModules`,
    `YAF.Core.ForumModules` and `YAF.Core.Modules` left the unsupported list.
12. **Hidden, area 6: middleware, identity, logger, membership, handlers, cache** (25 types `internal`): the 12
    middleware types of `YAF.Core.Middleware` (the banned-IP/country/user-agent checks, `CrawlerSession`,
    `InitializeDb`, the anti-XSS, robots.txt and security-header middleware with their extensions, `ErrorResponse`),
    `AspNetUsersManager`, `AspNetRoleManager`, `UserStore`, `RoleStore`, `DbLogger`, `DbLoggerProvider`,
    `SQLPasswordHasher`, `LocalizationProvider`, `ThemeProvider`, the three cache types of `YAF.Core.Services.Cache`
    and the two cache event handlers of `YAF.Core.Events.Cache`. `UseMiddleware<T>` and the DI container create
    internal classes as before. Seven namespaces (`Events.Cache`, `Handlers`, `Identity`, `Logger`, `Membership`,
    `Middleware`, `Services.Cache`) left the unsupported list.
13. **Hidden, area 7: event handlers, navigation, pages, notifications** (32 types `internal`): the 16 event
    handlers and raisers of `YAF.Core.Events` (`FireEvent<T>`, `FireEventAsync<T>`, the service-locator event
    raisers, `AppInitTaskManager` and the handlers); `CoreNavigationContributor`, `NavigationService`;
    `AttributePageDescriptorProvider`, `PageRegistry`; 12 of `YAF.Core.Notifications` (the three channels, the
    preference, render and notification services, `NotificationTypeRegistry`, the five recipient resolvers).
    **Correction to the inventory:** `CoreNotificationTypes` stays public (unsupported): the web project's
    `Profile/Subscriptions` page uses it, which the inventory missed (rule: what the web project uses stays
    public). The test helper `NotificationPipeline` (in `YAF.Tests`) is now `internal`, as its signature names the
    internal registry. A search of the `.cshtml` files of the web project, `YAF.Web` and `YAFNET.UI` for the names of
    every type hidden so far finds no other use; nor does a search of the `.cs` files of `YAFNET.UI` (the RazorPages
    package and the chat), which build against the NuGet packages and so are not compiled here.
    `YAF.Core.Navigation` left the unsupported list.
14. **Hidden, area 8: tasks** (8 types `internal`): `BaseTaskModuleManager`, `CleanUpTask`, `DatabaseBackupTask`,
    `DigestSendTask`, `ForumDeleteTask`, `LinkedTopicCleanUpTask`, `UpdateSearchIndexTask`, `UserCleanUpTask`.
    **Correction to the inventory:** `BaseBackgroundTask`, `IntermittentBackgroundTask` and `LongBackgroundTask` stay
    public (unsupported). They are the base classes of `PruneTopicTask`, which stays public because the `Admin/Prune`
    page of the web project (and of the RazorPages package) starts it; a public class can't derive from an internal
    one (CS0060).
15. **Hidden, area 9: service implementations** (88 types `internal`): the `[ExportService]` and registered
    implementations of `YAF.Core.Services` (40) and its sub-namespaces (`Admin` 22, `Profiles` 4, `Social` 3,
    `CheckForSpam` 3, `Actors` 3, `Queries` 2, `Posting` 2, `Moderation` 2, `Localization` 2, `Syndication`,
    `Import`, `Accounts`, `Access` 1 each). Five of them are partial classes with `public` on more than one part
    (`AccountService`, `UserAdminService`, `Album`, `PostingService`, `UserProfileService`); every part changed.
    `SyndicationItemExtensions` (area 10) became `internal` here, as its public method takes the now internal
    `FeedItem`. **Correction to the inventory:** `AchievementService` stays public (unsupported): the
    `MyAchievements` view of the web project and of the RazorPages package reads `AchievementService.MaxFeatured`.
    Eleven sub-namespaces of `YAF.Core.Services` have no public types any more and left the unsupported list;
    `YAF.Core.Services`, `.Admin` and `.Localization` keep public (unsupported) types.
16. **Hidden, area 10: helpers, extensions, utilities, container bootstrap** (46 types `internal`): 24 of
    `YAF.Core.Helpers`, 13 of `YAF.Core.Extensions` (14 with `SyndicationItemExtensions` from area 9),
    `GlobalContainer` and `AutoFacServiceLocatorProvider` of `YAF.Core`, `CrossSiteScriptingValidation`, `MimeTypes`,
    `JsMinify`, `EmojiOne`, `Unidecoder`, `UnicodeEncoder`, and `PreviousNameAndId` of `YAF.Web.ViewFeatures`.
    `EmojiOne` and `Unidecoder` are partial classes; every part changed (`EmojiOne.generated.cs` has no generator in
    the repository). **Correction to the inventory:** the enum `Operation` stays public (unsupported), because the
    public members of `Diff` use it, and `Diff`/`DiffMatchPatch` stay public for the web project's `MessageHistory`
    page. `IDateTimeServiceExtensions` stays public for the chat, as decided.
    `YAF.Core`, `YAF.Core.Utilities.MinifyUtils` and `YAF.Web.ViewFeatures` left the unsupported list.
17. **Documentation and package versions** (step 7 of the order, and decision 4). `docs/extensions.md` has "What you
    can use" (the supported namespaces and types, the extension points to implement, a link to
    `docs/api/public-api.txt`), "Versioning" (the policy above, short) and "Unsupported namespaces". The services
    catalogue says that the service interfaces are for calling, not implementing, names the extension points, and
    marks `IUserNotificationService`, `IMaintenanceService`, `ITestDataService` and `IDatabaseBackupService`
    "(unsupported)". The dependencies between the forum's packages are exact: `[4.1.1]` in every `YAFNET.*`
    `<dependency>` of the nuspec files and in the `YAFNET.*` package references of `YAFNET.RazorPages` and
    `YAFNET.UI.Chat` (both still restore). `YAFNET.Web.nuspec` had no dependency on Types, Configuration and Core at
    all; it has them now. The version itself stays 4.1.1: it becomes 5.0.0 when the release is made (with it the
    exact ranges become `[5.0.0]`), as RazorPages and the chat build against the 4.1.1 packages until then.

**Result of step 4.** Supported: 367 types in `docs/api/public-api.txt` (546 in the first snapshot).
`[EditorBrowsable(Never)]`: 170 public types and 12 members. `internal`: 556 types in ten areas (562 listed, less
the 6 kept public below), plus `NotificationPipeline` of the tests. Corrections to the inventory, all by its own
rule that what the web project uses stays public: `CoreNotificationTypes`, `AchievementService`, `PruneTopicTask`'s
three base classes and `Diff`'s `Operation`.

**Left public (unsupported) that should become internal later:** `YAF.Core.Model` (the repository extensions) and
`IRepository<T>`/`IDbAccess`, once the 24 views use services and 50-15 has decided the extension data; the view
models and modals in service signatures (`YAF.Types.Modals`, `YAF.Types.InputModels`, borderline 6), once the
services take commands; the unsupported members of `BoardContext` and `UserPageBase`, once an `IForumPageContext`
(borderline 4) replaces them; the types the views use only for a constant or a helper (`AchievementService`,
`CoreNotificationTypes`, `Diff`/`DiffMatchPatch`, `PruneTopicTask`, `DataBroker`), once that moves to a supported
or view-model place; `YAF.Data.EF`'s `YafDbContext`, provider interfaces and migration base classes (50-15).
