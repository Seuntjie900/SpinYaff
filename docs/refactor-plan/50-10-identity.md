# 50-10 – ASP.NET Identity stores on EF

## Today

`YAFNET.Core/Identity/UserStore.cs` and `RoleStore.cs` implement the Identity store interfaces
over OrmLite (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`,
`AspNetUserLogins`). `AspNetUserManager`/`AspNetRoleManager` subclass the managers.
`HostManagesAccounts` mode replaces them with the host's stores (`ForumUserStoreAdapter` in the
host-integration tests).

## Plan

- Keep the custom store classes and their interface set (do not switch to
  `Microsoft.AspNetCore.Identity.EntityFrameworkCore.UserStore<…>`). The YAF models are not the
  `IdentityUser` types, and the custom behaviour (legacy password hashes,
  `LegacyMembershipHash*`, YAF-specific lookups) is in these classes.
- Replace the OrmLite calls with `YafDbContext` queries through `IAspNetUserStoreData`, the same
  seam pattern as 50-01.
- Tests: `Tests/YAFNET.Tests/Membership` + the host-integration identity tests
  (`ForumOwnedIdentityTests`, `HostOwnedIdentityTests`) with the EF engine.
- Check `MembershipMigration` (1.x/2.x import): it stays in Legacy (50-04).
