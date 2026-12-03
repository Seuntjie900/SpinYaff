# 30-03 – Declarative page security and an extensible rule pipeline

Prerequisites: 30-01, 20-02 (forum rights for any forum), 20-01 (actor).

## Today (YAFNET.Core/BasePages)

`ForumPage.OnPageHandlerExecutionAsync`, in order:
1. `ForumPageInitEvent`. If no database, return.
2. `ForumPagePreLoadEvent`.
3. `HostManagesAccounts` + a hard-coded list of account pages → AccessDenied.
4. `IsAccountPage` → skip everything else.
5. `RequireLogin && IsGuest && IsProtected` → `IPermissions.HandleRequest(RegisteredUsers)` (redirect to login).
6. Suspension check (ends the suspension and notifies, or redirects to the Suspended info page).
7. `IsRegisteredPage && AspNetUser == null` → login.
8. `IsAdminPage`: must be admin, then `AdminPageUserAccess.HasAccess(userId, PageName)` unless
   `Admin_Admin`, host admin bypass, and `IsHostAdminPage()` only for host admins → info page.
9. `Account_Register && DisableRegistrations` → AccessDenied.
10. A switch of 5 pages → `BoardSettings.*ViewPermissions` (`ViewPermissions` enum: Everyone / RegisteredUsers / Admin).
11. The page's own `OnPageHandlerExecuting` (`ModerateForumPage`: forum moderator or any-forum moderator or admin. Many pages check forum access here).
12. `ForumPagePostLoadEvent`, then the handler.

Base classes only set flags: `AdminPage` (IsAdminPage), `ForumPageRegistered`/`ProfilePage`
(IsRegisteredPage), `AccountPage` (IsAccountPage, !IsProtected).

## Target

```csharp
public sealed class PageSecurity
{
    public PageAudience Audience { get; init; }        // Everyone, Registered, Moderator, Admin, HostAdmin
    public bool IsProtected { get; init; } = true;     // RequireLogin applies
    public bool IsAccountPage { get; init; }           // bypasses the pipeline (login/register…)
    public bool HostManagedAccountsBlock { get; init; }// unavailable when HostManagesAccounts
    public bool AdminPageAccessGrantable { get; init; }// AdminPageUserAccess applies (admin pages except Admin/Admin)
    public string[] RequiredRoles { get; init; }       // any-of, by group name (30-04)
    public string Policy { get; init; }                // ASP.NET Core authorization policy name (30-04)
    public Func<BoardSettings, ViewPermissions> ViewPermissionSetting { get; init; } // e.g. s => (ViewPermissions)s.MembersListViewPermissions
    public ForumRight? RequiredForumRight { get; init; }// checked against PageForumID (route/query f/t/m)
    public static PageSecurity Default => new();
}

public interface IPageSecurityRule
{
    int Order { get; }
    Task<IActionResult> EvaluateAsync(PageSecurityContext ctx);   // null = continue
}
public sealed class PageSecurityContext { PageDescriptor Page; ICurrentForumUser User; HttpContext Http; BoardSettings Settings; }
```

Built-in rules (each its own class in `YAFNET.Core/Security/PageRules/`, ordered as today):
`HostManagedAccountsRule (100)`, `AccountPageShortCircuit (150)`, `RequireLoginRule (200)`,
`SuspensionRule (300)`, `RegisteredRule (400)`, `AdminRule (500)`, `HostAdminRule (510)`,
`RegistrationDisabledRule (600)`, `ViewPermissionSettingRule (700)`, `RoleRule (800)`,
`ForumRightRule (850)`, `PolicyRule (900)`. Custom rules are `IPageSecurityRule` services
registered by extensions, for example "content section closed for maintenance".

`ForumPage.OnPageHandlerExecutionAsync` becomes: events → `IPageSecurityPipeline.EvaluateAsync`
→ `OnPageHandlerExecuting` (still supported for page-specific checks) → post-load event → handler.

## Steps

1. Add `PageSecurity`, the rules and the pipeline. Fill the built-in descriptors (30-01) with the
   matching flags: the account-page list from step 3 above → `HostManagedAccountsBlock`, the
   switch in step 10 → `ViewPermissionSetting`, `HostAdminPages` → `Audience = HostAdmin`,
   `ModerateForumPage` → `Audience = Moderator`.
2. **Parity test first**: a table-driven test that runs the old method and the new pipeline
   for every built-in page × {guest, member, suspended member, moderator, admin without page
   access, admin with access, host admin} × {RequireLogin on/off, HostManagesAccounts on/off,
   DisableRegistrations on/off}, and compares the results (null / redirect target). Keep the old
   method as `LegacySecurityCheck` until the test passes, then delete it.
3. Switch `ForumPage` to the pipeline. Move `ModerateForumPage.OnPageHandlerExecuting` into
   `Audience = Moderator`, handled by `AdminRule`'s sibling `ModeratorRule`.
4. Mark `IsAdminPage`/`IsRegisteredPage`/... `[Obsolete]`. Remove their setters in base classes,
   because they now come from the descriptor.
5. Controllers: `ForumBaseController` gets the same pipeline through an action filter attribute
   `[ForumSecurity(Audience = ...)]` for API endpoints used by custom pages.

## Custom page example

```csharp
[ForumPageDescriptor("Content/Submit", TranslationPage = "CONTENT", Kind = PageKind.Custom,
    Audience = PageAudience.Registered, RequiredRoles = new[] { "Contributors" })]
public class SubmitModel : CustomForumPage { … }
```

## Implementation notes

1. **Where**: `IPageSecurityRule`, `IPageSecurityPipeline`, `PageSecurityPipeline`, `PageSecurityContext` and
   `ForumSecurityAttribute` are in `YAFNET.Core/Security` (namespace `YAF.Core.Security`), the rules in
   `YAFNET.Core/Security/PageRules`. Deviation: not in `YAFNET.Types`, because the context carries the
   `BoardContext`/`BoardSettings` (in `YAFNET.Core`/`YAFNET.Configuration`); a custom page assembly references Core
   anyway for `CustomForumPage`. `PageSecurity` itself (the data) is in Types since 30-01.
2. **Context**: `{ Page, Board (BoardContext), Http, Settings, Security, SkipPageChecks }`. The account page rule sets
   `SkipPageChecks`; the pipeline then stops, and `ForumPage` runs the handler without the page's own
   `OnPageHandlerExecuting` and without the post-load event, exactly as before.
3. **Rules and order** (one class each, registered by `GeneralModule` from Core and the extension assemblies,
   `InstancePerLifetimeScope`): 100 `HostManagedAccountsRule`, **110 `RegistrationDisabledRule`** (before the account
   page rule: the 20-06 fix closes the POST of the register page too), 150 `AccountPageRule`, 200 `RequireLoginRule`,
   300 `SuspensionRule`, 400 `RegisteredRule` (only `Audience = Registered`, like `IsRegisteredPage` before: a guest
   on an admin or moderator page still gets access denied, not the login), 500 `AdminRule`, 510 `HostAdminRule`,
   520 `ModeratorRule` (the check of `ModerateForumPage`, which no longer overrides `OnPageHandlerExecuting`), 700
   `ViewPermissionSettingRule` (reads the `int` board setting by name), 800 `RoleRule` (the user's groups by name,
   ignoring case; 30-04 moves it to `ForumRoleRequirement`), 850 `ForumRightRule` (`IForumAccessService.HasRightAsync`
   on `PageForumID`; no forum = denied), 900 `PolicyRule` (`IAuthorizationService.AuthorizeAsync(HttpContext.User,
   policy)`). Role/right/policy deny a guest with the login, others with access denied.
   - The admin page access name is the enum name for the forum pages (`Admin_Users`, as stored today) and the key
     for custom pages (`Content/Review`): `AdminRule.GetAccessName`. An `Audience = Admin` page that is not
     `AdminPageAccessGrantable` is open to every admin (that is the admin index).
4. **Parity**: `Security/PageSecurityParityTests` keeps the old checks of `ForumPage`/`ModerateForumPage` as
   `LegacySecurityCheck` (in the test, so it stays as a regression check) and compares them with the pipeline for
   every built-in page × {guest, member, suspended member, moderator, admin without / with page access, host admin} ×
   {RequireLogin, HostManagesAccounts, DisableRegistrations on/off} (6,776 cases) with the real `Permissions`. It
   passed without differences; breaking the moderator rule on purpose makes it fail. A second test checks the order.
   The expired-suspension side effects stay covered by `ForumPageFilterTests.Suspended_User_Test`.
5. **Flags removed, not `[Obsolete]`**: Sonar S1133 (warnings are errors) forbids `[Obsolete]`, and nothing reads the
   flags any more, so `IsAccountPage`, `IsAdminPage`, `IsHostAdminOnly`, `IsProtected`, `IsRegisteredPage` are gone
   from `ForumPage` and `ILocatablePage` (the public API is not published yet, 20-13 step 4). The base classes no
   longer set them, and the `IsProtected => false` overrides of the account pages, `Cookies` and `Privacy` are removed
   (both page trees). The layout, admin menu, page title and editor use `Descriptor.IsAdminPage`
   (`Kind` Admin or HostAdmin: the admin section, the same pages as before).
6. **Attribute defaults**: `ForumPageDescriptorAttribute.Audience` follows `Kind` when not set (Admin → Admin,
   HostAdmin → HostAdmin, Moderate → Moderator, Profile → Registered), and `IsAccountPage` defaults to
   `Kind == Account`, so `Kind = PageKind.Admin` alone is not open to everyone.
7. **Controllers**: `[ForumSecurity(Audience = ..., RequiredRoles = ..., Policy = ...)]` (an `IAsyncActionFilter`
   attribute) runs the pipeline with a descriptor `Api/<controller>/<action>`; a denied request gets 401 (guest) or
   403 instead of the page redirects. Opt-in: no existing controller uses it.
8. **Tests**: `ForumPageFilterTests` now use the real descriptors (the test page flags are gone; `Info` with
   `isProtected: false` became `Privacy`); `PageSecurityRuleTests` cover roles, forum right, policy, custom page
   audiences and grants by key, an extension rule (order 50, also before account pages), the attribute defaults and
   the controller attribute.
