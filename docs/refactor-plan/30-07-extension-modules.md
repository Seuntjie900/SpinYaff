# 30-07 – Extension packaging (`IForumExtension`)

Prerequisites: 30-01..30-06. 40-x and 50-x add hooks to this.

## Today's extension points

- `BaseModule.ExtensionAssemblies` (`YAFNET.Core/Modules/BaseModule.cs`): assemblies whose
  **file name matches `YAF*.dll`** in the bin folder (`ModuleScanner.GetModules`), plus some
  framework assemblies. Autofac `IModule`s in them are registered (`BootstrapModule`), and
  `[ExportService]` classes are registered (`DynamicServicesModule`).
- "Forum modules" (`YAFNET.Core/ForumModules`, `BaseModules/BaseForumModule`,
  `StandardModuleManager`): `IBaseForumModule` with `Init()`, run on page load (for example
  `PageBBCodeRegistration`, `PmFriendNotification`).
- Events: `IHandleEvent<T>` / `IHandleEventAsync<T>` services.
- Board settings: `Registry` table (`Name`/`Value`/`BoardID`), wrapped by `BoardSettings`.

The `YAF*.dll` name rule is fragile for website projects (their assembly is `MySite.dll`).

## Target API (YAFNET.Types)

```csharp
public interface IForumExtension
{
    string Name { get; }                       // "Content" — prefix for page keys, language pages, settings, tables
    Version Version { get; }
    void ConfigureServices(IServiceCollection services, IConfiguration configuration) { }   // MS DI (Autofac populates)
    void ConfigureContainer(ContainerBuilder builder) { }                                   // optional Autofac
    void ConfigureForum(IForumExtensionBuilder forum);                                      // pages, nav, notifications, languages, policies, settings
    Task InstallAsync(IForumExtensionContext ctx) => Task.CompletedTask;                   // first run per board (create forum category, groups, settings)
    Task UpgradeAsync(IForumExtensionContext ctx, Version from) => Task.CompletedTask;
}

public interface IForumExtensionBuilder
{
    IForumExtensionBuilder AddPages(Assembly assembly);                 // scans [ForumPageDescriptor]
    IForumExtensionBuilder AddNavigation<T>() where T : INavigationContributor;
    IForumExtensionBuilder AddLanguageResources(Assembly assembly, string prefix);
    IForumExtensionBuilder AddNotificationTypes(Action<INotificationTypeRegistry> configure);   // 40-01
    IForumExtensionBuilder AddPolicies(Action<AuthorizationOptions> configure);                 // 30-04
    IForumExtensionBuilder AddSettings<TSettings>() where TSettings : class, new();            // persisted in Registry as "<ext>.<prop>"
    IForumExtensionBuilder AddEntityModel(Action<ModelBuilder> configure);                      // 50-x (EF)
    IForumExtensionBuilder AddPageSecurityRule<T>() where T : IPageSecurityRule;
}
```

Registration in the website's `Program.cs`:

```csharp
builder.Services.AddYafCore(builder.Configuration, "/")
       .AddForumExtension<ContentExtension>();     // explicit — no file-name scanning required
```

## Steps

1. Add the interfaces plus `AddForumExtension<T>()` in `ServiceCollectionExtensions`. Keep the
   explicit extensions in an `ExtensionRegistry` singleton. `BaseModule.ExtensionAssemblies`
   = scanned `YAF*.dll` ∪ the assemblies of explicit extensions, so `[ExportService]` in the
   website assembly works too.
2. Extension settings: `ExtensionSettings<T>` stored in `Registry` with a name prefix, using the
   same per-board override behaviour as `BoardSettings` (`RegistryDictionaryOverride`). Admin
   UI: a generic "Extension settings" admin page that renders a form from the settings type
   through reflection (string/int/bool/enum, `[Display]` attributes), as a custom admin page
   (dogfooding 30-01/30-03).
3. Install/upgrade: record installed extension versions in `Registry` (`ext.<name>.version`).
   Run `InstallAsync`/`UpgradeAsync` after the forum's own upgrade (`UpgradeService`), on startup
   or from the admin upgrade flow. Provide `IForumExtensionContext` with the actor factory
   (system actor), `IForumAdminService`, `IGroupAdminService` (create the "Submissions"
   category/forum and the "Reviewers" role).
4. Static files of an extension come from an RCL (`_content/<assembly>/…`), the standard ASP.NET
   behaviour. Document this.
5. Docs: `docs/extensions.md` (how to build an extension).

## Implementation notes

1. **API** in `YAFNET.Core/Extensibility` (namespace `YAF.Core.Extensibility`).
   - **Deviation**: the interfaces are in Core, not Types: `ConfigureContainer` needs Autofac's `ContainerBuilder`,
     and Types has no Autofac reference.
   - `IForumExtension` as planned, with default methods.
   - `IForumExtensionBuilder`:
     - also has `Extension` and `AddLanguageFiles(directory)`;
     - does not have `AddNotificationTypes` (40-01) or `AddEntityModel` (50-x). They are added with those
       workstreams.
2. **Registration**:
   - `services.AddForumExtension<T>()` or `AddForumExtension(instance, registry)`:
     - adds the extension to `ForumExtensionRegistry.Default`. The same type twice is ignored; another
       extension with the same name throws;
     - registers it as a singleton `IForumExtension`;
     - calls `ConfigureServices` with the `IConfiguration` instance of the service collection, then `ConfigureForum`.
   - The builder:
     - pages, navigation contributors and security rules add their assembly to the registry;
     - languages add an `ILanguageResourceSource` singleton (30-06);
     - policies use `AddForumAuthorization` (30-04);
     - settings record the owning extension.
   - `BaseModule.ExtensionAssemblies` is now a property: the scanned `YAF*.dll` assemblies (loaded once, as
     before) together with the registry's assemblies. So `[ExportService]`, modules, pages, rules and contributors
     of a `MySite.dll` are registered.
   - `ForumExtensionsModule` calls each extension's `ConfigureContainer` and registers the installer.
3. **Settings**: `IExtensionSettingsService` / `ExtensionSettingsService` ([ExportService], per scope).
   - `Get<T>(boardId?)` / `Save<T>(settings, boardId?)` use `Registry` names `<extension>.<property>`, lower case.
     The prefix is the type name for a type that no extension registered.
   - A board value overrides the value of all boards (the same rule as `RegistryDictionaryOverride`). Values are
     read from the table on each `Get`, so there is no cache to clear.
   - **Deferred**: the generic "Extension settings" admin page (a reflection form). The service is the base for it.
     It needs a page of its own with its own UI decisions, and it is a follow-up.
4. **Install/upgrade**: `ForumExtensionInstaller.RunAsync()`.
   - For each board and extension it reads `ext.<name>.version`: none → `InstallAsync`, lower → `UpgradeAsync(from)`,
     then it stores the version. An error is logged and the version is not stored.
   - The context has `BoardId`, `SystemActor` (`IForumActorFactory.System`) and the service locator, through which
     the admin services are reached.
   - It runs from the `InitializeDb` middleware once per application: on the first request after the forum's own
     upgrade, once the board exists, with a lock. It is skipped when no extension is registered, so a forum without
     extensions behaves as before.
   - A board created while the application runs gets the extensions at the next start.
5. **Static files** (RCL `_content/<assembly>/`) and the whole API are documented in `docs/extensions.md`.
6. **Tests** (`Extensibility/ForumExtensionTests`):
   - registration: services with the configuration, assembly, language source, policy, settings owner, dedup, and
     a duplicate name;
   - settings round trip with the database, the board override, a bad value, another board;
   - install, failure and retry, no repeat, upgrade.
   The registry is cleared around each test.
