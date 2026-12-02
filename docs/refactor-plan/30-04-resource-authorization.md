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
