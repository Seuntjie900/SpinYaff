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
