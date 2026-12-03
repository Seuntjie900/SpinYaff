# 30-05 – Navigation contributions

Prerequisite: 30-01 (30-03 for visibility checks).

## Today

- Main nav: hard-coded `<li>` items in `YetAnotherForum.NET/Pages/Shared/_Layout.cshtml`
  (Search, Members, Team, ... each with `Current.CurrentForumPage.PageName == ForumPages.X` for `active`).
- User menu: `_UserMenu.cshtml`. Host menu: `_HostMenu.cshtml`.
- Admin menu: `YAFNET.Web/HtmlHelpers/AdminMenu.cs`, a hard-coded tree with
  `PageName is ForumPages.A or ForumPages.B` for expanded/active.
- Breadcrumbs: `PageLinks` (`CreatePageLinks()` on each page). This already works for custom pages.

## Target

```csharp
public enum NavMenu { Main, User, Admin, Host, Footer }
public sealed record NavItem(NavMenu Menu, string Section, int Order, PageKey Page, string TextPage, string TextTag,
    string Icon, object RouteValues = null, string Policy = null, PageKey[] ActiveFor = null, Func<ICurrentForumUser,int?> Badge = null);

public interface INavigationContributor { IEnumerable<NavItem> GetItems(ICurrentForumUser user); }
public interface INavigationService { IReadOnlyList<NavItem> GetMenu(NavMenu menu); }   // filters by Policy / page security, sorts by Order
```

## Steps

1. Add the types. `CoreNavigationContributor` produces **exactly** today's items (same order,
   icons, text keys, visibility conditions). Write a snapshot test of the rendered HTML for
   guest/member/admin/host-admin before switching.
2. `_Layout.cshtml` main nav: render `INavigationService.GetMenu(Main)` with a partial
   `_NavItems.cshtml`. Items with conditions that cannot be expressed as a policy (for example
   "show Members only if `MembersListViewPermissions` allows") use `Policy` with the
   `BoardPermissionSettingRequirement` (30-04), or a `Visible` delegate.
3. Admin menu: change `AdminMenu.cs` to build its tree from `GetMenu(Admin)`. The `Section`
   becomes the collapsible group. `ActiveFor` replaces the `PageName is …` lists. Also hide
   items whose page the admin has no `AdminPageUserAccess` for. Check whether that happens
   today, and keep the behaviour the same.
4. User menu + host menu, the same way.
5. The notification badge count for the user menu comes from 40-x (`Badge` delegate).

## Website note

A site built on the forum often wants **its own** top navigation with the forum as one entry.
`INavigationService` is a public service, so the host layout can render the same items.
Document how to use the forum layout or a site layout for custom pages (`Layout = "_Layout"` vs
the site's layout + forum partials). Check what `_ViewStart.cshtml` in Pages sets.

## Implementation notes

1. **Types** (`YAFNET.Types/Navigation`): `NavMenu`, `NavItem` (record: `Menu, Section, Order, Page, TextPage,
   TextTag, Icon` plus init properties `RouteValues`, `Policy`, `ActiveFor`, `Badge`, `Visible`, and three the
   menus of the forum needed: `CssClass` (the settings entry has `dropdown-item dropdown`), `Text` (the
   debug-only "Test Generator" entry has no localization) and `ActiveOnPage` (the host settings entries link to
   `Admin_HostSettings` with a `tab` and are active only on their `Host_*` page)), `NavSection` (a sub menu:
   key, order among the top-level entries, text, icon; it is only shown when it has a visible entry),
   `INavigationContributor` (`GetItems(user)`, `GetSections()` with an empty default), and `INavigationService`
   (`GetMenuAsync(menu)`, `GetSections(menu)`, `IsActive(item)`, `IsActive(section)`).
   - **Deviation**: `GetMenuAsync` is async, because policies go through `IAuthorizationService` and the forum
     right handlers read the database. `AdminMenu()`/`HostMenu()` became `AdminMenuAsync()`/`HostMenuAsync()`
     (`@await` in both page trees).
2. **Visibility** (`YAFNET.Core/Navigation/NavigationService`): `Visible(user)`, then the audience of the page from
   the registry (host admin; admin, and for a page whose access can be granted the user or group grant, read from
   the same cache as the admin menu; moderator; registered), then `Policy`. Sorted by `Order` (stable). Contributors
   and the service are registered by `GeneralModule` from the forum and the extension assemblies.
3. **Admin and host menu** are now built from `CoreNavigationContributor` by one renderer
   (`YAFNET.Web/HtmlHelpers/NavMenu.cs`), with the old markup. `Section` is the collapsible group,
   `ActiveFor` replaces the `PageName is ...` lists, the backup entry keeps its condition (`Visible`). The access
   filtering of today (an admin who is no host admin sees only granted pages, and a section only with a visible
   entry) is kept; a section header stays active on any page of the section, also one the admin cannot see, as
   before.
   - **Snapshot test** (`Navigation/MenuSnapshotTests`): written and recorded **before** the switch with the
     hand-written menus: the admin menu for a host admin, an admin with some user and group grants, and an admin
     without grants, and the host menu, each with every `Admin_*`/`Host_*` page (and the index) as the current page,
     links with route values. After the switch they are identical (`YAF_RECORD_SNAPSHOTS=1` records them again).
4. **Main navigation and user menu: deviation.** Their entries of the forum stay in `_Layout.cshtml` and
   `_UserMenu.cshtml` (Razor tag helpers, badges, the notification dropdown); Razor partials cannot be rendered in
   the unit tests here, so a conversion could not be checked against the old HTML. The entries of extensions are
   rendered by the new partial `_NavItems.cshtml` (both page trees): in the main navigation after Help (before the
   login partial), in the user menu before the logout divider, with the same classes as the entries next to them
   and an optional badge (`Badge`). `CoreNavigationContributor` therefore contributes only the admin and host
   menus. Converting the main/user menu is left until those views can be compared (e.g. with the UI tests).
5. **Footer**: the enum value exists, nothing renders it yet (no footer menu today).
6. **Badge**: the delegate is rendered; the notification count of 40-x is not wired (the user menu keeps its own
   badges, see 4).
7. **Website note**: `Pages/_ViewStart.cshtml` (both trees) sets `Layout = "_Layout"`, so a custom page under
   `Pages` gets the forum layout with all menus. A site with its own layout sets `Layout` in its custom page (or a
   `_ViewStart` in its folder) to the site layout, and renders the forum entries where it wants them:
   `@await Html.PartialAsync("_NavItems", NavMenu.Main)` for the extension entries, or its own markup over
   `INavigationService.GetMenuAsync(...)`; `@await Html.AdminMenuAsync()` renders the admin menu items.
8. **Tests**: `NavigationServiceTests` (condition, policy, audience of the page for guests, order; a custom admin
   page in the settings section only with the grant of a group, rendered in the admin menu; active state with
   `ActiveFor`, `ActiveOnPage` and a section) and the snapshot tests.
