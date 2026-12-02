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
