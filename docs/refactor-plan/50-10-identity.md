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

## Implementation notes

1. **No new seam needed.** `UserStore` and `RoleStore` only call the generic repository operations (`GetSingleAsync`,
   `GetAsync`, `InsertAsync`, `UpdateAsync`, `DeleteAsync`, `CountAsync`, `GetAll`) on the `AspNet*` entities. Those
   run on the engine of `IEntityStore<T>` (50-06), and the `AspNet*` tables are in the EF model (50-02). So the
   identity stores already work on EF, and `IAspNetUserStoreData` would only repeat the generic store. The classes,
   their interfaces and the legacy hash handling (`AspNetUsersManager`) are unchanged.
2. **Tests:** `Tests/YAFNET.Tests.EfParity/IdentityStoreParityTests.cs` runs the forum's `UserStore`/`RoleStore`
   on both engines and compares results, rows and events:
   - create, find by id, name, email and login (the names compare in lower case);
   - roles (add, is-in, list, users in role, remove), claims, logins, update, the queryable `Users`/`Roles`;
   - deletes.

   `EngineInstallParityTests` (50-07) already creates the admin through the identity stores on EF.
3. **Host identity tests on EF:** `ForumOwnedIdentityTests`/`HostOwnedIdentityTests` run the forum on SQLite. The EF
   engine has only the PostgreSQL provider until 50-13, so these tests switch to EF in 50-13. `Tests/YAFNET.Tests`
   (Membership) does not touch the database.
4. **Existing schema limit, kept:** `AspNetUserClaims` has `UserId` as its primary key (OrmLite takes the first
   property as the key), so a user can hold only one claim. A second `AddClaimAsync` fails with a duplicate key on
   both engines. The identity of the forum stores no claims today. Changing the key changes the schema, so it is a
   follow-up for 50-04 (migrations), not part of this port.
5. `MembershipMigration` (the 1.x/2.x import) stays on OrmLite with the other legacy migrations (50-04).
