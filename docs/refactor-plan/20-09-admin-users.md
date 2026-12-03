# 20-09 – Admin: user management

Prerequisites: 20-06, 20-07 (admin tabs reuse the profile and account services).

## Source

| Page | Lines | Notes |
|---|---|---|
| `Admin/Users.cshtml.cs` | 749 | list/filter/paging, bulk actions (approve, delete, export/import CSV/XML), sync |
| `Admin/EditUser.cshtml.cs` + `Admin/EditUser/*` (UsersInfo, UsersGroups, UsersProfile, UsersSettings, UsersAvatar, UsersSignature, UsersSuspend, UsersPoints, UsersChangePass, UsersAttachments, UsersKill) | ~3.3k total | |
| `Admin/RegisterUser.cshtml.cs` | 208 | uses `IAccountService.RegisterAsync` (20-06) |
| `Services/Import/*` | | user import (`IDataImporter`) |

## API

```csharp
public interface IUserAdminService
{
    Task<PagedList<UserListItem>> SearchAsync(IForumActor admin, UserSearchFilter filter, int page, int size);
    Task<ServiceResult> ApproveAsync(IForumActor admin, int userId);
    Task<ServiceResult> ApproveAllAsync(IForumActor admin);
    Task<ServiceResult> DeleteAsync(IForumActor admin, int userId, DeleteUserOptions options);   // UsersKill: delete posts, ban IP/name/e-mail, report spam
    Task<ServiceResult> SetRolesAsync(IForumActor admin, int userId, IReadOnlyCollection<int> groupIds);  // UsersGroups → raises role (un)assignment notifications as today
    Task<ServiceResult> SuspendAsync(IForumActor admin, int userId, DateTime until, string reason);
    Task<ServiceResult> UnsuspendAsync(IForumActor admin, int userId);
    Task<ServiceResult> SetPointsAsync(IForumActor admin, int userId, int points, bool add);
    Task<ServiceResult> SetPasswordAsync(IForumActor admin, int userId, string password, bool notify);
    Task<ServiceResult> UpdateInfoAsync(IForumActor admin, int userId, UserInfoCommand cmd);  // name, e-mail, flags, rank
    Task<Stream> ExportAsync(IForumActor admin, ExportFormat format);
    Task<ServiceResult<int>> ImportAsync(IForumActor admin, Stream file, ExportFormat format);
}
```

- **Admin rights check in the service**: `actor.IsAdmin`. Host-admin-only operations check
  `actor.IsHostAdmin`. Guard against editing a host admin when not a host admin, the same as
  the current pages do. Check each page for these guards and move them.
- `SetRolesAsync` is the operation custom workflows use most often ("approved contributors get
  role X"). Raise `UserRolesChangedEvent(userId, added, removed)` (new).

## Steps

One EditUser tab per commit, then Users, then Import/Export. The ~3.3k lines of EditUser tabs
are small pages, and each one is a short commit.

## Implementation notes

### Part 1: the user editor, info, roles, points and suspension

- `IUserAdminService` (`YAFNET.Types/Interfaces/Services/Admin/`, implemented in
  `YAFNET.Core/Services/Admin/UserAdminService.cs`); commands in `YAFNET.Types/Objects/Commands/Admin/`.
- Every method needs `actor.IsAdmin` (access denied otherwise).
- The "opened user" guard of the tabs stays: `OpenUserAsync` (the EditUser page) loads the user, checks
  that only a host admin opens a host admin, and puts the user into the cache entry
  `Constants.Cache.EditUser` of this admin. The tab methods only change a user the admin opened
  (`GetOpenedUser`); otherwise they return "not found" and the pages redirect as before.
- Tabs: `UpdateInfoAsync` (flags of the database user, the host admin flag only by a host admin, only a rank
  of the board), `ApproveAsync`, `UnlockAsync`, `GetRoles`/`SetRolesAsync`, `SetPointsAsync` (`PointsOperation`
  add/remove/set), `SuspendAsync` (`SuspendUnit`, at most 100 years; the `PROFILE` errors for admins, forum
  moderators and the guest) and `UnsuspendAsync`. The event log entries keep their source
  `YAF.Controls.EditUsersSuspend`.
- `SetRolesAsync(admin, userId, groupIds, notify)` takes the selected roles and goes through all roles of the
  board (the page sent all of them with their selection; ids of other boards were skipped). It raises the new
  `UserRolesChangedEvent(UserId, Added, Removed)` when roles of the account changed.
- The rank list of the info tab uses `IMemberQueryService.GetRanks()`.
- Pages: EditUser, UsersInfo, UsersGroups, UsersPoints, UsersSuspend (and the RazorPages copies).
  Tests: `Services/Admin/UserAdminServiceTests.cs`.

### Part 2: attachments and the deletion of a spammer ("kill")

- `GetAttachments`, `DeleteAttachmentsAsync` (only the attachments of the opened user, with their files).
- `GetPostsAndAddresses(admin, userId)` (the post count and the addresses the tab shows; the view uses
  `Model.PostCount` instead of the post list) and `KillAsync(admin, userId, KillUserCommand)` in
  `UserAdminService.Kill.cs`: the checks first (`ADMIN_USERS` `MSG_SELF_DELETE`, `MSG_DELETE_GUEST`,
  `MSG_DELETE_ADMIN`), then the bans (email, addresses without the own address of the admin, name), the
  deleted posts, the StopForumSpam report (`BOT_REPORTED_FAILED` after the bans and deletions, as before) and
  `KillUserAction` delete/suspend (five years). The value says whether the account was deleted.

### Part 3: signature, settings and profile

- `ValidateSignatureAsync`, `UpdateSignatureAsync` and `UpdateSettingsAsync(admin, userId,
  AdminUserSettingsCommand)` in `UserAdminService.Profile.cs`. The signature rules of the user come from
  `IUserProfileService.GetSignatureRulesAsync` (without rules nothing is allowed, as before); the texts stay
  those of `ADMIN_EDITUSER`. The preview now checks against the rules in the database, not the values the
  form sent back (the same for an honest client). The spam word log of the signature keeps its wording
  ("user was deleted" in case 2, although nobody is deleted here); its logger category is now the service.
- `UpdateProfileAsync(admin, userId, EditProfileInputModel)` calls `IUserProfileService.UpdateProfileAsync`
  with the new `ProfileEditor.Admin`: the texts of the user editor for the name and field lengths, no spam
  check of the home page and no required custom fields (the old admin page did the same). The page maps its
  `UsersProfileInputModel` (it keeps its own length attributes) to the input of the profile. Differences: the
  user and the membership user are read from the database instead of the cached editor entry (the cache is
  cleared after a save anyway), and the name of an invalid custom field is encoded with the XSS encoder of the
  profile service instead of `HtmlEncode`.
- Settings: a missing database user goes to the "invalid" info page as before; a user that is not opened goes
  back to the user editor.
- Bug fix in its own commit before this part: the preview of an empty signature failed with a
  NullReferenceException.
- Left as is (existing behaviour): "get location" on the profile tab reads the region of the edited user,
  which is not loaded on that post (it fails when the address has a country).
- Tests: `Services/Admin/UserAdminProfileTests.cs`.

### Part 4: avatar

- `DeleteAvatarAsync`, `SetGalleryAvatarAsync` and `UploadAvatarAsync` of the opened user call the avatar methods of
  `IUserProfileService` (the checks, the resizing and the saving of the own avatar page). The gallery comes from
  `IUserProfileService.GetAvatarGallery()`, the page adds the "our avatars" entry.
- The page keeps its own checks first: without the upload setting, without a file or with a file that is not an
  image the tab is shown again without a message, as before. The texts of the warnings are the same (the
  `WARN_*` texts exist only in `EDIT_AVATAR`; the page found them by the fallback).
- Bug fix in its own commit before this part: the tab saved an uploaded avatar in the file table in its original
  format with the content type `image/webp`; it is converted to webp now, like the own avatar page does.

### Part 5: the user list

- `UserAdminService.Users.cs`: `GetListRoles`, `GetListRanks`, `GetUsersPaged(admin, UserListQuery)` (the "since"
  option is parsed in the service; note that "show all" is 9999 days back, as before), `DeleteUserAsync` (the
  `ADMIN_USERS` errors `MSG_SELF_DELETE`, `MSG_DELETE_GUEST`, `MSG_DELETE_ADMIN`; not found for a user of another
  board), the bulk actions `BulkApproveAsync`, `BulkSuspendAsync`, `BulkUnsuspendAsync`, `BulkSetRoleAsync`
  (`BULK_NO_ROLE`) and `BulkDeleteAsync` (`BulkOutcome(Count, Skipped, RoleName)`), `LockInactiveAccountsAsync`
  (1 to 100 years) and `GetUsersForExport` (the page writes the XML).
- These methods don't require an admin: the access to the Users page can be given to other users (the admin
  page checks it), and the bulk suspension and deletion skip moderators when the actor isn't an admin, as before.
- The event log entries keep their source `YAF.Pages.Admin.UsersModel`.
- Tests: `Services/Admin/UserAdminServiceTests.cs` (the list) and `UserAdminProfileTests.cs` (the avatar).
- Not changed: `RegisterUser` already uses `IAccountService.RegisterAsync` (20-06); `UsersChangePass` has no
  repository access (only the identity helper and the editor cache) and is not on the allow-list, so it stays as
  it is.
