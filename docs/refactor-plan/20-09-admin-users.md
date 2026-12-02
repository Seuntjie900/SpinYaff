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
