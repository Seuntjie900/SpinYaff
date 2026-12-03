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

### Part 2: roles (groups)

- `IGroupAdminService` (`GroupAdminService.cs`): `SyncRolesAsync`, `GetList` (the roles of the board, their member
  counts and the provider roles without a role of the board, `GroupList`), `AddAsync` (a role for a provider role,
  with the default access mask of new forums), `DeleteProviderRoleAsync` (only a provider role that is no role of
  any board), `DeleteAsync` (not the guest or admin role, not a role of another board; with medals, forum access
  and members), `IsBoardGroup`, `Get`, `GetAccessMasks`, `GetForumAccess`, `GetForumAccessTree` and
  `SaveAsync(SaveGroupCommand)`.
- `SaveAsync` keeps the checks of the page (`ADMIN_EDITGROUP` `MSG_LAST_ADMIN`, `MSG_GROUP_EXISTS`), the guest flag
  of the stored role, the changed access masks of the forums (only forums and masks of the board) and the rename or
  creation of the provider role. It also refuses a role of another board (the page handler did that before).
  The page still reads the posted `AccessMasks[i]` fields and passes them as `ForumAccessMasks`.
- `FindByNameAsync` of the plan was not needed by the pages and is not added (30-x can add it).
- The page keeps no cache invalidation of its own: as before, the repository methods clear what they need.
- Tests: `Services/Admin/GroupAdminServiceTests.cs`.

### Part 3: categories and forums

- `ICategoryAdminService` (`CategoryAdminService.cs`): `List`, `IsBoardCategory`, `GetNextSortOrder`,
  `SaveAsync(SaveCategoryCommand)` (`ADMIN_EDITCATEGORY` `MSG_CATEGORY_EXISTS`), `DeleteAsync` (access denied for a
  category of another board, `ADMIN_FORUMS` `MSG_NOT_DELETE`, the name for the message), `SaveOrderAsync` (the order
  of all categories of the board) and `SortAll`.
- `IForumAdminService` (`ForumAdminService.cs`): `ListAll`, `IsBoardForum`, `Get`, `GetSubForumCount`,
  `GetNextSortOrder`, `GetParentForums`, `GetAccess` (the posted access masks with the names of the roles, the
  access of the forum, or all roles with the default mask), `SaveAsync(SaveForumCommand)` (the `ADMIN_EDITFORUM`
  checks `MSG_CATEGORY`, `MSG_PARENT_SELF`, `MSG_CHILD_PARENT`, `MSG_FORUMNAME_EXISTS`, then the forum and the access
  of the roles), `SaveOrderAsync` (forums of one level), `SortAll` and `DeleteAsync` (the `ADMIN_DELETEFORUM`
  checks, then `ForumDeleteTask` as before; the service waits for the task like the page did).
- The plan's `GetAccessAsync`/`SetAccessAsync` are `GetAccess` and the access list of `SaveAsync` (the page saves the
  access only together with the forum).
- Kept as is: the sort order of a new forum is 1 when the board has a category without forums (the old
  `MaxBy` failed on it and the page used 1); the access masks of the roles are saved as posted (the ids of the
  roles and masks are not checked against the board, as before).
- The page access of the editors stays in the pages (`OnPageHandlerExecuting`), now with `IsBoardForum` and
  `IsBoardCategory`. The image lists of the editors read the folders as before (no data access).
- Tests: `Services/Admin/ForumAdminServiceTests.cs`.

### Part 4: boards

- `IBoardAdminService` (`BoardAdminService.cs`, host admins only): `ListAsync` (the boards with their statistics and
  the native names of their cultures, `BoardList`), `Get`, `GetCulture`, `DeleteAsync` (access denied for the own
  board, not found, `ADMIN_BOARDS` `DELETE_NAME_MISMATCH` as danger; the name for the message) and
  `SaveAsync(SaveBoardCommand)` (update, or create with a new admin user or the actor as admin: `ADMIN_EDITBOARD`
  `MSG_PASS_MATCH`, the text `Create User Failed: …` for an error of the identity, then the board, its folders and the
  default bb codes and spam words as before). Records in `Objects/Commands/Admin/BoardCommands.cs`.
- The actor as admin of a new board is read with `GetMembershipUserByIdAsync(actor.UserId)` (the page used the
  membership user of the context).
- A failed creation of the admin user without an identity error gives an empty error text (the page failed on it).
- Kept as is: the imports of the default bb codes and spam words are not awaited (the stream is closed right after).
- The board announcement of 20-11 can be added to this service.
- Tests: `Services/Admin/BoardAdminServiceTests.cs` (the cultures need a language folder in the test).
