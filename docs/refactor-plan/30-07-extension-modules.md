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
