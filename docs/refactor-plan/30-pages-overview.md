# 30 – Custom page types and security

## Problem

A page's identity, security and placement in the UI are all tied to the closed
`enum ForumPages` (`YAFNET.Types/Constants/ForumPages.cs`):

- `ForumPage` ctor requires `(string transPage, ForumPages page)` and sets `BoardContext.Current.CurrentForumPage`.
- Security is hard-coded in `ForumPage.OnPageHandlerExecutionAsync`
  (`YAFNET.Core/BasePages/ForumPage.cs`): HostManagesAccounts page list, `IsAccountPage`,
  `RequireLogin` + `IsProtected`, suspension, `IsRegisteredPage`, `IsAdminPage` +
  `AdminPageUserAccess.HasAccess(userId, PageName.ToString())` + `IsHostAdminPage()`,
  `DisableRegistrations`, a `switch` mapping 5 pages to `BoardSettings.*ViewPermissions`, then
  the page's own `OnPageHandlerExecuting`.
- URLs: `ILinkBuilder.GetLink(ForumPages, values)` → `page.GetPageName()` (`Admin_Users` → `/Admin/Users`).
  Short routes come from `ForumRouteHelper.PageSegments` + `ShortRouteConvention`.
- "Who is where": `LoadPageFromDatabase` turns the routed path into a page name through
  `string.ToPageName()` (enum parse). An unknown page throws, and the exception handler stores an
  empty string in `Active.ForumPage`. `ActiveLocation.cs` maps the enum to text with a hard-coded `PageTags`.
- Menus: `_Layout.cshtml` nav, `_UserMenu.cshtml`, `AdminMenu.cs` (hard-coded enum list),
  `_HostMenu.cshtml`.
- Translations: one JSON file per language in `wwwroot/languages`. Custom pages cannot add resource pages.

The existing host-integration tests (`Tests/YAFNET.Tests.HostIntegration`, `HostApplication`
with `SitePage = "/site"`, `BoardConfiguration.Area`, `HostManagesAccounts`) already prove that
the forum can be **hosted inside** a website. The parts below let the website **build on** the
forum: its pages take part in the forum's security, navigation, localization and "active users".

## Design decisions

1. **Keep the enum, add a string page key.** `ForumPages` is used in ~300 files. Replacing it
   is a lot of churn with no benefit. Introduce `PageKey` (a string, `"Admin/Users"` style,
   the same as `GetPageName()` without the leading `/`) and a `IPageRegistry` of
   `PageDescriptor`s. Every enum value gets a descriptor automatically. Custom pages register
   descriptors with their own keys (convention: `"<Module>/<Page>"`, for example `"Content/Submit"`).
   The enum gets one extra member `Custom`, which is what `PageName` returns for custom pages.
   Code that compares `PageName == ForumPages.X` keeps working.
2. **Security is declarative data on the descriptor**, evaluated by an ordered, extensible
   pipeline of rules. `ForumPage` keeps calling the pipeline, so existing pages behave the same.
3. **Use ASP.NET Core authorization for resource checks** ("can this user see this content
   item"): YAF provides `IAuthorizationHandler`s for its requirements (role, forum right,
   board permission setting), so custom code can use `IAuthorizationService.AuthorizeAsync(user, resource, policy)`.
   Page-level redirects (login page, info page "access denied") stay in the YAF pipeline.

## Parts

| Part | File | Depends on |
|---|---|---|
| 30-01 | [30-01-page-registry.md](30-01-page-registry.md): `PageKey`, `PageDescriptor`, `IPageRegistry`, `ForumPage` ctor overload | — |
| 30-02 | [30-02-links-routing.md](30-02-links-routing.md): `ILinkBuilder` by key, routes, active location | 30-01 |
| 30-03 | [30-03-page-security.md](30-03-page-security.md): declarative security + rule pipeline | 30-01, 20-02 |
| 30-04 | [30-04-resource-authorization.md](30-04-resource-authorization.md): roles, policies, resource handlers, role-based page access | 30-03, 20-10 |
| 30-05 | [30-05-navigation.md](30-05-navigation.md): nav/user/admin menu contributions | 30-01 |
| 30-06 | [30-06-localization.md](30-06-localization.md): language resources from modules | 10-02 |
| 30-07 | [30-07-extension-modules.md](30-07-extension-modules.md): `IForumExtension` packaging (services, pages, settings, migrations, install hooks) | 30-01..06 |
| 30-08 | [30-08-entity-links.md](30-08-entity-links.md): link forum topics and attachments to custom entities | 20-03, 20-07, 30-07 |
| 30-09 | [30-09-sample-and-tests.md](30-09-sample-and-tests.md): sample extension + host-integration tests | all |
