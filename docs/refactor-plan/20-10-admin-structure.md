# 20-10 – Admin: board structure, roles and access

Prerequisite: 20-01. Recommended before 30-x, because custom page permissions (30-03) build on
groups/roles and the admin page-access pages.

## Source

| Page | Lines |
|---|---|
| `Admin/Boards`, `Admin/EditBoard` | 365 |
| `Admin/EditCategory` | |
| `Admin/Forums` (350), `Admin/EditForum` (508), `Admin/DeleteForum` (+ `ForumDeleteTask`) | |
| `Admin/Groups` (248), `Admin/EditGroup` (372) | roles + forum access per role |
| `Admin/AccessMasks`, `Admin/EditAccessMask` | |
| `Admin/PageAccessList`, `Admin/PageAccessEdit` (300) | admin page access per user. **30-03 generalizes this** |
| `AccessMaskController`, `ForumController` | |

## API

```csharp
public interface IBoardAdminService      { /* create/update/delete board, board settings */ }
public interface ICategoryAdminService   { /* CRUD + sort */ }
public interface IForumAdminService
{
    Task<ServiceResult<int>> SaveAsync(IForumActor admin, SaveForumCommand cmd);   // incl. per-group access masks
    Task<ServiceResult> DeleteAsync(IForumActor admin, int forumId, int? moveTopicsToForumId); // schedules ForumDeleteTask as today
    Task<IReadOnlyList<ForumAccessEntry>> GetAccessAsync(int forumId);
    Task<ServiceResult> SetAccessAsync(IForumActor admin, int forumId, int groupId, int accessMaskId);
}
public interface IGroupAdminService      // "roles" for website developers
{
    Task<IReadOnlyList<Group>> ListAsync(int boardId);
    Task<ServiceResult<int>> SaveAsync(IForumActor admin, SaveGroupCommand cmd);   // keeps AspNetRoles in sync (AspNetRolesHelper)
    Task<ServiceResult> DeleteAsync(IForumActor admin, int groupId);
    Task<Group> FindByNameAsync(int boardId, string name);
}
public interface IAccessMaskAdminService { /* CRUD */ }
public interface IAdminPageAccessService { /* list/grant/revoke page access per user — generalised in 30-03 */ }
```

## Notes

- `EditForum` / `EditGroup` both write `ForumAccess` rows and must clear the same caches
  (`DataCache.Remove(Constants.Cache.ForumList…)`, `ActiveAccess` reset). Gather the cache
  invalidation into one private method `InvalidateAccessCaches(boardId)` and keep it in sync.
- Custom websites will often want a **dedicated forum category per content type** (for
  example "Submissions"). `IForumAdminService.SaveAsync` lets a custom module create it at
  startup (see 30-05 "module install hooks").

## Implementation notes

### Part 1: access masks and admin page access

- `IAccessMaskAdminService` (`YAFNET.Types/Interfaces/Services/Admin/`, `YAFNET.Core/Services/Admin/AccessMaskAdminService.cs`):
  `ListAsync` (the masks with the number of roles and users that use them, `AccessMaskList`), `IsBoardAccessMask`
  (the handler check of EditAccessMask), `GetAsync`, `GetNextSortOrderAsync`, `SaveAsync(SaveAccessMaskCommand)`
  (the board of the actor; an id of another board is not changed, as in the repository) and `DeleteAsync`
  (access denied for a mask of another board, `ADMIN_ACCESSMASKS` `MSG_NOT_DELETE` for a used mask).
- `IAdminPageAccessService` (`AdminPageAccessService.cs`): `GetOverviewAsync` (the admins without host admins and the
  number of granted pages, `AdminPageAccessOverview`), `GetAccess(userId)`, `SetAccess`, `GrantAll` and `RevokeAll`
  (the pages of the host admin are never granted, the admin index always is; the cached page access of the user
  is removed). The page keeps the sections and the order of the admin menu. 30-03 generalizes this service.
- The admin services of the board structure don't require `IsAdmin`: the access to the admin pages can be given
  to users (the pages check it), the actor gives the board. Records in `Objects/Commands/Admin/AccessCommands.cs`.
- Tests: `Services/Admin/AccessMaskAdminServiceTests.cs`, `AdminPageAccessServiceTests.cs`.
