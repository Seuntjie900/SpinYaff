# 30-04 – Roles, policies and resource-based authorization

Prerequisites: 30-03, 20-10 (group service).

## Why

The reference scenario needs rules on **items**, not only on pages: "a declined submission is
visible only to its author and to users in roles X/Y. An approved one is visible to everyone."
This is resource-based authorization. ASP.NET Core provides it (`IAuthorizationService`,
`AuthorizationHandler<TRequirement, TResource>`), and YAF should plug its concepts into it
instead of inventing another mechanism.

## Steps

1. **Claims.** Make sure the forum principal carries what handlers need. Check the claims YAF
   issues on sign-in (`AspNetUserManager`/`SignInManager` claims factory. Grep `ClaimTypes` in
   `YAFNET.Core/Identity` and `AspNetUsersHelper`). Add a claims transformation
   (`IClaimsTransformation`) that adds `yaf:userId`, `yaf:boardId`, and role claims for **YAF
   groups** (`Group.Name` through `UserGroup`), cached per request. This also covers
   `HostManagesAccounts` (host identity with `ForumUserStoreAdapter`, see the host-integration
   tests). For a guest, add `yaf:guest`.
2. **Requirements and handlers** (`YAFNET.Core/Security/Authorization`):
   - `ForumRoleRequirement(params string[] groupNames)` → handler: user is in any of the YAF groups.
   - `ForumAdminRequirement`, `HostAdminRequirement`, `ForumModeratorRequirement(int? forumId)`.
   - `ForumRightRequirement(ForumRight)` with resource `int forumId` or `Topic`/`Message` → `IForumAccessService`.
   - `BoardPermissionSettingRequirement(Func<BoardSettings,int>)`.
   - `OwnerRequirement` with resource `IHaveOwner { int OwnerUserId }`: a generic "is the author" check.
3. **Policy registration helper**: `services.AddForumAuthorization(o => o.AddPolicy("Content.ViewDeclined",
   p => p.AddRequirements(new OwnerOrRoleRequirement("Moderators","Editors"))))`. Built-in
   policies get names in `ForumPolicies` (`ForumPolicies.Registered`, `.Admin`, `.HostAdmin`,
   `.Moderator`).
4. `PolicyRule` (30-03) evaluates `descriptor.Security.Policy` for page-level checks, and
   `RoleRule` uses `ForumRoleRequirement`.
5. **Role-based admin page access** (generalizing `AdminPageUserAccess`): today access is granted
   per **user** per admin page in `Admin/PageAccessEdit`. Add an optional
   `GroupPageAccess(GroupID, PageName)` table, so custom admin pages (for example "Content
   review dashboard") can be granted to a role. `AdminRule` allows the page if the user has a
   user grant **or** a group grant. List custom pages with `AdminPageAccessGrantable` in
   `PageAccessEdit` from `IPageRegistry`, not from the enum. Schema change: OrmLite migration
   now (Migration1009), EF later (50-x).
6. `IPermissions` (`Check(ViewPermissions)`, `HandleRequest`) stays, implemented through the new handlers.

## Tests

Handler unit tests. A host-integration test with a custom policy on a test page (guest denied,
owner allowed, role allowed). `GroupPageAccess` grants a custom admin page to a non-host admin.

## Implementation notes

1. **Where**: `YAFNET.Core/Security/Authorization` (the requirements need `BoardSettings`, repositories and the
   forum services). `IHaveOwner` is in Types (`YAF.Types.Interfaces`), so an entity of an extension can implement it
   without Core.
2. **One handler, requirements that check themselves**: every requirement of the forum implements
   `IForumRequirement : IAuthorizationRequirement` with `IsMetAsync(ForumRequirementContext)`; one
   `ForumAuthorizationHandler` (an `IAuthorizationHandler`) meets the pending ones. The context holds the user of the
   forum (`IForumActor`), the resource and the services, and reads the groups of the user once. An extension writes
   its own requirement the same way, without its own handler. `IForumAuthorization.IsMetAsync(actor, requirement,
   resource)` checks a requirement without a policy (the page rules use it).
3. **Requirements**: `ForumRegisteredRequirement`, `ForumRoleRequirement(params groupNames)` (names ignoring case, a
   guest is in no group), `ForumAdminRequirement`, `HostAdminRequirement`, `ForumModeratorRequirement(int? forumId)`
   (admin, else the `Moderate` right in the given forum or the forum of the resource, else moderator in any forum),
   `ForumRightRequirement(ForumRight)` (resource: `int` forum id, `Forum`, `Topic`, `Message` (through its topic);
   with no resource, or the `HttpContext` that endpoint authorization passes, the forum of the current page; no forum
   = not met), `BoardPermissionSettingRequirement(Func<BoardSettings,int>)`, `OwnerRequirement` (resource
   `IHaveOwner`), `OwnerOrRoleRequirement(params groupNames)`.
4. **The user of a principal** (`IForumAuthorization.GetActor`): the `yaf:userId` claim (the current user when it
   is the same, else `IForumActorFactory.ForUser(userId, yaf:boardId)`); the principal of the request without the claim
   → the current user as the page load found it; a signed-in principal without the claim → the current user only if
   the name is the same, else null (nothing is met); not signed in → a guest.
5. **Claims**: `ForumClaimsTransformation` adds a second identity (authentication type `YAF`) with `yaf:userId`,
   `yaf:boardId` and the group names as `ClaimTypes.Role`, so `User.IsInRole(...)` and `[Authorize(Roles = ...)]` see
   the YAF groups. It finds the user by name through `IAspNetUsersHelper` (the user manager, so it also works with
   `HostManagesAccounts` and the host's user store), caches the identity per request in `HttpContext.Items`, skips a
   principal that has the claim, and swallows errors (no database yet: the principal stays as it is).
   - **Deviation**: no `yaf:guest` claim. ASP.NET Core only transforms an authenticated principal, so a guest never
     reaches the transformation; `GetActor` treats a principal that is not signed in as the guest instead.
   - Cost: two lookups (user, groups) on the first authenticated `AuthenticateAsync` of a request. It does not touch
     `BoardContext` page data, so the page load is not started early in the middleware.
6. **Registration**: `services.AddForumAuthorization(Action<AuthorizationOptions> configure = null)`, called by
   `AddYafCore` in both identity modes: the `ForumPolicies` (`Forum.Registered`, `Forum.Admin`, `Forum.HostAdmin`,
   `Forum.Moderator`), the handler (`TryAddEnumerable`, once), and the claims transformation, which replaces only
   ASP.NET Core's `NoopClaimsTransformation` (or the missing one). A host's own transformation stays, whether it was
   registered before or after. A host or an extension calls `AddForumAuthorization(o => o.AddPolicy(...))` again to
   add policies.
7. **Page rules**: `PolicyRule` (30-03) is unchanged; `RoleRule` now checks `ForumRoleRequirement` with the current
   user through `IForumAuthorization` (same result; the parity test still passes). `IPermissions` stays;
   `Permissions.Check` uses the same view permission check as `BoardPermissionSettingRequirement.IsAllowed`.
8. **Group page access**: new table `GroupPageAccess(GroupID, PageName)` (composite key, FK to the group), created
   by `Migration01` on install and by `Migration1009` on upgrade (also in `UpgradeService.CreateTablesIfNotExists`);
   `BoardInfo.AppVersion` is 1009. `AdminPageUserAccess.HasAccess(userId, page)` is now "the user **or** one of the
   user's groups" (one place, so `AdminRule`, `AdminAuthorizationAttribute` and the dashboard all follow), and the
   admin menu / spam nav read `ListGranted` (user + group grants). The group grants are deleted with the group and
   with the board. `IAdminPageAccessService` got `GetGroupAccess(groupId)` and `SetGroupAccess(groupId, page,
   granted)` (host admin pages refused; clears the cached menu access of all users).
   - **Not done: no admin UI for group grants.** The plan asks for the table and the check; the grants are set
     through `IAdminPageAccessService.SetGroupAccess` (e.g. by the extension that installs the page). A tab on
     `Admin/EditGroup` is a follow-up.
   - `PageAccessEdit` lists the custom pages with `Audience = Admin` and `AdminPageAccessGrantable` from
     `IPageRegistry` (by key, in the "other pages" section, titled by the `TITLE` tag of their localization page),
     after the forum's admin pages from the enum (both page trees).
9. **Tests** (`Security/ForumAuthorizationTests`): every requirement with the user and resources (forum id, topic,
   message, the page forum, owner items), guests, the user of a principal, the handler leaving unmet requirements
   pending, policies through the real `IAuthorizationService` (a custom "Content.ViewDeclined" policy: owner allowed,
   other's item denied), the registration (Noop replaced, host transformation kept, handler once), the claims
   transformation (claims, roles, cached per request, untouched principals, errors), a custom admin page granted to
   a group, and the page access list from the registry.
   - **Deferred to 30-09**: the host-integration test (custom policy on a test page) cannot run here (no host test
     run in this environment); it is written with the sample in 30-09.
