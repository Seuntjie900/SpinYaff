# 30-01 – Page registry and page identity

## Types (YAFNET.Types)

```csharp
public readonly record struct PageKey(string Value)          // "Admin/Users", "Content/Submit"
{
    public static PageKey From(ForumPages page) => new(page.ToString().Replace('_', '/'));
    public string PagePath => "/" + Value;                    // what asp-page / LinkGenerator use
    public override string ToString() => Value;
}

public sealed class PageDescriptor
{
    public PageKey Key { get; init; }
    public ForumPages BuiltIn { get; init; } = ForumPages.Custom;   // the enum value for built-ins
    public string Area { get; init; }                               // null = BoardConfiguration.Area
    public string TranslationPage { get; init; }                    // the resource page for TITLE etc.
    public string ShortRouteSegment { get; init; }                  // optional, replaces ForumRouteHelper.PageSegments entry
    public PageSecurity Security { get; init; } = PageSecurity.Default;   // see 30-03
    public PageKind Kind { get; init; }                             // Forum, Account, Profile, Moderate, Admin, HostAdmin, Install, Custom
    public string LocationTextTag { get; init; }                    // for ActiveLocation (30-02)
    public string ModuleName { get; init; }                         // null for core
}

public interface IPageRegistry
{
    PageDescriptor Get(PageKey key);                 // throws if unknown
    bool TryGet(PageKey key, out PageDescriptor descriptor);
    bool TryGetByPath(string viewEnginePath, out PageDescriptor descriptor);   // "/Admin/Users"
    PageDescriptor Get(ForumPages page);
    IReadOnlyCollection<PageDescriptor> All { get; }
}
```

Registration:

- `[ForumPageDescriptor("Content/Submit", TranslationPage = "CONTENT_SUBMIT", Kind = PageKind.Custom, …)]`
  on a `PageModel` class. The registry scans the same assemblies as `DynamicServicesModule`
  (`ExtensionAssemblies` + Core) and the Razor `ApplicationPartManager` page assemblies.
- Or an `IPageDescriptorProvider` service that returns descriptors in code. Use this for
  complex security setup.
- Built-ins: `BuiltInPageDescriptorProvider` creates one descriptor per enum value. It fills
  `Kind` and `Security` from what `ForumPage` and its subclasses (`AdminPage`,
  `ForumPageRegistered`, `AccountPage`, `ModerateForumPage`, `ProfilePage`, `InstallPage`) and
  `ForumPagesExtensions.HostAdminPages` encode today. **Write a test** that checks, for every
  enum value, that the descriptor matches the flags the page class sets (create each page model
  type through reflection with a test `BoardContext`, or read the base class plus the overridden
  `IsProtected`/`IsAccountPage`).
- Duplicate keys → startup exception with both module names.

## ForumPage changes

```csharp
protected ForumPage(string transPage, ForumPages page)          // existing — looks up the descriptor
protected ForumPage(PageKey key)                                // new — for custom pages; translation page comes from the descriptor
public PageDescriptor Descriptor { get; }
public PageKey PageKey => this.Descriptor.Key;
public ForumPages PageName { get; }                             // Custom for custom pages
```

- `IsAccountPage`, `IsAdminPage`, `IsHostAdminOnly`, `IsProtected`, `IsRegisteredPage` stay as
  properties (pages override them today). Their defaults come from the descriptor. In 30-03 the
  security rules read the descriptor, and the properties become obsolete.
- Add `CustomForumPage : ForumPage` with just the `PageKey` ctor, the base class for developers.

## Steps

1. Add the types, the attribute, the registry, and the built-in provider + test.
2. Add `ForumPages.Custom` (append it at the end so numeric values do not change, because
   enum values may be persisted. Check `grep -rn "(int)ForumPages\|ForumPages)" --include=*.cs`).
3. `ForumPage` ctor overload + `Descriptor`. `BoardContext.CurrentForumPage` stays.
4. Replace `string.ToPageName()` in `LoadPageFromDatabase` with
   `IPageRegistry.TryGetByPath(routedPage)`. Store `descriptor.Key.Value` in
   `Active.ForumPage` (string, max 1024, so no schema change). Built-in keys equal today's
   `ForumPages.ToString()` with `_` → `/`. **Check the readers** in `ActiveRepositoryExtensions`
   (lines ~241/384) and `ActiveLocation.cs`: they parse `ForumPage` back to the enum. Accept
   both formats during the transition (`Admin_Users` and `Admin/Users`).

## Done when

All built-in pages resolve through the registry, the descriptor test passes, and a custom test
page (in the test project) registers itself and gets a descriptor.

## Implementation notes

1. **Types** (`YAFNET.Types/Pages`, namespace `YAF.Types.Pages`, a global using in `YAFNET.Core`): `PageKey` (compared
   without case, implicit conversion from `string`), `PageKind`, `PageAudience`, `PageSecurity` (all the fields of
   30-03 as data already, so the descriptors are complete), `PageDescriptor`, `IPageRegistry`, `IPageDescriptorProvider`
   and `ForumPageDescriptorAttribute` (the module name defaults to the assembly name).
   - Deviation: `PageSecurity.ViewPermissionSetting` is the **name** of the board setting
     (`"MembersListViewPermissions"`), not a `Func<BoardSettings, ViewPermissions>`: `BoardSettings` lives in
     `YAFNET.Configuration`, which references `YAFNET.Types`, and an attribute can't take a delegate. The rule in 30-03
     reads the `int` property by name; a test checks that the four names exist.
2. **Registry** (`YAFNET.Core/Pages`): `BuiltInPageDescriptorProvider` (one descriptor per enum value, with the
   translation pages of the page classes and the flags of their base classes), `AttributePageDescriptorProvider`
   (classes with the attribute), `PageRegistry` (lookup by key, enum value and view engine path; a duplicate key or
   a page without a key throws at startup, naming both modules). `PageRegistry.Create(assemblies, providers)` builds it
   without the container (for 30-02's startup route convention). `GeneralModule` registers it as a singleton over
   `ExtensionAssemblies` + Core; more `IPageDescriptorProvider`s can come from `[ExportService]`.
   - The host settings tabs (`Host_*`) are no pages, they get `Kind = HostAdmin` and the translation page
     `ADMIN_HOSTSETTINGS`. `Post`, `Digest` have descriptors although no page model uses them.
3. **`ForumPages.Custom`** is appended (no enum value is persisted as a number, the admin page access stores names).
4. **`ForumPage`**: the enum ctor looks up `Descriptor` (the flags still come from the subclasses, unchanged); the new
   `ForumPage(PageKey)` ctor takes the translation page and the flags (`IsAccountPage`, `IsProtected`,
   `IsRegisteredPage`, `IsAdminPage`, `IsHostAdminOnly`) from the descriptor. `CustomForumPage` is the base class for
   developers. `ILocatablePage` gained `Descriptor` and `PageKey`. `PageName` keeps its setter (the host settings set
   the tab); `Descriptor` stays the constructed page.
5. **Active users**: `LoadPageFromDatabase` stores `descriptor.Key.Value` (`Admin/Users`) from
   `IPageRegistry.TryGetByPath`, an unknown page stays empty. The path lookup ignores case (the enum parse did not).
   Pages without their own enum value (the `Admin/EditUser/*` tabs) stay empty as before. The readers
   (`ActiveLocationHtmlHelper.ActiveLocation`/`LocationTag`) turn `/` back into `_`, so old rows (`Admin_Users`)
   and new ones show the same text; custom pages show the board index text until 30-02.
6. **Tests**: `Pages/BuiltInPageDescriptorTests` reads every page class in `YetAnotherForum.NET/Pages` with Roslyn
   (base class, enum value, translation page, overridden `IsProtected`) and compares it with its descriptor; every
   enum value has a descriptor. `Pages/PageRegistryTests`: keys, attribute pages (`TestCustomPage`,
   `TestCustomAdminPage` in the test infrastructure), providers, duplicates, a custom page model built in a
   `TestBoardContext` (which now registers `TestPageRegistry.Instance`). `LoadPageFromDatabaseTests` stores the key
   of a nested, a custom and an unregistered page.
