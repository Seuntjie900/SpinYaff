# 20-11 – Admin: other pages

Prerequisite: 20-01. Mostly simple CRUD pages. Each line below is one small, independent commit.
Order does not matter. Use the same recipe as in the overview.

| Page(s) | Service | Notes |
|---|---|---|
| `Admin/Ranks`, `EditRank` | `IRankAdminService` | |
| `Admin/Medals`, `EditMedal` (460) | `IMedalAdminService` | medal → users/groups. `ToUserWithNewMedalAsync` notification |
| `Admin/Achievements`, `EditAchievement` | `IAchievementAdminService` | `AchievementService` exists. Extend it |
| `Admin/BBCodes`, `EditBBCode` | `IBBCodeAdminService` | `IBBCodeService` exists |
| `Admin/BannedIps`, `BannedNames`, `BannedEmails`, `BannedUserAgents`, `BannedCountries` | `IBanService` (one service, 5 lists) | `BanUser` event handler. Import/export lists |
| `Admin/SpamWords`, `ReplaceWords` | `IWordListAdminService` | caches |
| `Admin/Tags` | `ITagAdminService` | |
| `Admin/ProfileDefinitions` | `IProfileDefinitionAdminService` | custom profile fields. Custom sites will use these |
| `Admin/Languages`, `EditLanguage` | `ILanguageAdminService` | writes JSON. **Do after 10-02** |
| `Admin/Settings` (board), `HostSettings` (716) | `ISettingsAdminService` | `BoardSettingsService` exists. The page maps ~200 fields; keep the mapping in the page and move only "save + cache reset + events" |
| `Admin/BoardAnnouncement` | `IBoardAdminService` | |
| `Admin/Digest`, `Mail` | `IDigestService` (exists), `IMailAdminService` | test mail, mass mail |
| `Admin/Pm` | `IPrivateMessageService` | |
| `Admin/Prune` | `ITopicService.PruneAsync` | `PruneTopicTask` |
| `Admin/ReIndex` | `IMaintenanceService` | DB reindex + Lucene rebuild. Provider-specific SQL → `IDbInformation` today, EF later |
| `Admin/Backup`, `Restore` (427) | `IDatabaseBackupService` (exists) | Restore has 20 direct data calls. Move them all |
| `Admin/EventLog`, `SpamLog` | `IEventLogService` | JSON parsing helper from 10-05 |
| `Admin/RunSql` | `IMaintenanceService.RunSqlAsync` | host admin only. **Disable for the EF provider until 50-x supports it** |
| `Admin/RestartApp` | `IMaintenanceService` | |
| `Admin/TestData` (863) | `ITestDataService` | Last. It is a dev tool, but it exercises most other services. Rewriting it on top of the new services is a good integration check |
| `Admin/Admin` (560) | `IAdminDashboardService` | stats, unverified users, latest info |
| `Admin/Attachments` | `IAttachmentService` (20-07) | |

## Implementation notes

The admin services of these pages don't require `IsAdmin` (the access to the admin pages can be given to users, the
pages check it); the actor gives the board. Records in `YAFNET.Types/Objects/Commands/Admin/`, tests in
`Tests/YAFNET.Tests/Services/Admin/`.

### Part 1: ranks, medals and achievements

- `IRankAdminService` (`RankAdminService.cs`): `ListAsync` (the ranks with the number of their users, `RankList`;
  the page still sorts the ladder and other ranks), `IsBoardRank`, `Get`, `GetOtherStartRankName`,
  `SaveAsync(SaveRankCommand)` (`ADMIN_EDITRANK` `NEED_NAME`, `MSG_RANK_EXISTS`, `MSG_START_RANK`; the page sets the
  start flag again on the last one) and `DeleteAsync` (`ADMIN_RANKS` `MSG_NOT_DELETE`, `MSG_START_RANK`).
- `IMedalAdminService` (`MedalAdminService.cs`): `List` (`MedalList`, by category then name, with the user and role
  counts), `IsBoardMedal`, `Get`, `GetCategories`, `GetGroups`, `GetUserAwards`/`GetGroupAwards`,
  `GetUserAward`/`GetGroupAward` (null for a medal of another board), `Save(SaveMedalCommand)` (`ADMIN_EDITMEDAL`
  `MSG_NAME`, `MSG_IMAGE`: the page passes the images of the medals folder it lists), `Delete`, `RemoveUserAsync` and
  `RemoveGroupAsync`. The adding and editing of awards is in `MedalController` (20-12), which can use this service.
  `Medals.MedalList` is now a `List<Medal>`.
- `IAchievementAdminService` (`AchievementAdminService.cs`, a new service next to `IAchievementService`): `List`
  (clears the cached list of the board first, as the page did), `IsBoardAchievement`, `Get`, `GetUserCountAsync`,
  `SaveAsync(SaveAchievementCommand)` (the checks of the page, `ADMIN_EDITACHIEVEMENT` `MSG_*`; the page resets the
  icon on `MSG_ICON`; the name for the message), `DeleteAsync` (not found for another board; the name for the
  message) and `CheckAllAsync` (`ADMIN_ACHIEVEMENTS` `MSG_DISABLED`). `SaveAchievementCommand.MaxValue` is the limit
  the page shows.
- The saves of a medal and an achievement of another board are refused by the services as well (the page handlers
  already deny them).
- Kept as is: deleting a rank checks the users and the start flag of any board before the delete of the board's rank;
  opening the edit dialog of a role award clears the medal cache (the page still raises the event).
