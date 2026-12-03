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

### Part 2: bb codes, bans, word lists, tags and profile fields

- `IBBCodeAdminService` (`BBCodeAdminService.cs`): `ListPaged`, `GetDefaultNames`, `IsBoardBBCode`, `Get`,
  `SaveAsync(SaveBBCodeCommand)` (`ADMIN_BBCODE_EDIT` `MSG_NAME`, `ADMIN_REPLACEWORDS_EDIT` `MSG_REGEX_BAD`; a
  required extension keeps its name), `DeleteAsync` (`ADMIN_BBCODE` `MSG_REQUIRED`), `RestoreAsync` (`MSG_NO_DEFAULT`)
  and `ExportAsync` (`MSG_NOTHING_SELECTED`; the XML file).
- `IBanAdminService` (`BanAdminService.cs`, the plan's `IBanService`): one service for the five lists, generic over
  `BannedIP`, `BannedName`, `BannedEmail`, `BannedUserAgent` and `BannedCountry` (the mask column of each type is
  mapped in the service, the models have no common interface): `GetPaged` (with the search and the number of matches,
  `PagedItems<T>`), `Get`, `Test` (IP masks with `IPHelper.IsBanned`, the others with `ValidationHelper.IsBanMatch`),
  `ExportAsync` (one mask per line), `DeleteAsync` (null for a ban of another board; a lifted IP ban is logged when
  `LogBannedIP` is set) and `ImportAbuseIpDbBlackListAsync` (`ADMIN_BANNEDIP` `MSG_BLACKLIST_FAILED` as danger). The
  adding and the import of the dialogs are in the controllers (20-12). The `BanUser` event handler is not changed.
- `IWordListAdminService` (`WordListAdminService.cs`): the paged spam words with the search, the replace words, `Get`,
  the XML exports and the deletes (the cached lists are removed as before). The test of the replace words stays in the
  page (`IBadWordReplace`).
- `ITagAdminService` (`TagAdminService.cs`): `ListAsync` (the page of tags, the number of matches and the topics of
  each listed tag) and `DeleteAsync` (false for a tag of another board; the page shows access denied).
- `IProfileDefinitionAdminService` (`ProfileDefinitionAdminService.cs`): `ListAsync` (with the number of users with a
  value), `Get` and `DeleteAsync` (with the values of the users). The save of the dialog is in a controller (20-12).
- `PagedItems<T>` (`Objects/Commands/Admin/PagedItems.cs`) is the page of a list with the number of all matches.
- Kept as is: the exports of the banned names and user agents are still called `BannedEmailsExport.txt`; the
  logger category of a lifted IP ban is now `BanAdminService` (the source text is the same).
- Tests: `BBCodeAdminServiceTests.cs`, `BanAdminServiceTests.cs`, `WordListAdminServiceTests.cs` (also tags and
  profile fields).

### Part 3: maintenance, mail, event log, recycle bin, private messages and attachments

- `IMaintenanceService` (`MaintenanceService.cs`, host admins only): the server info, the database size, the index
  fragmentation, the recovery mode, the reindex and the shrink (the ReIndex page) and `RunSql` (the RunSql page;
  `ServiceResult<RunSqlResult>`, access denied for other users; the timeout is `Config.SqlCommandTimeout`). The
  methods of the ReIndex page throw `UnauthorizedAccessException` for other users (the page is host only). The
  error texts are the same: a provider without the feature gives the exception text as a warning, other errors
  `ADMIN_REINDEX` `INDEX_STATS_FAIL`.
- `IMailAdminService` (`MailAdminService.cs`): the roles of the board with the number of recipients and
  `SendToRoleAsync` (`ADMIN_MAIL` `MSG_NO_RECIPIENTS`; the mail server error text, logged as before). The test mail
  stays in the page (`IMailService`).
- `IEventLogService` (`EventLogService.cs`): the paged entries with the filters (also the spam log, `spamOnly`), the
  counts by type and the deletes (one entry or all; host admins also see the entries without a board).
- `IRecycleBinService` (`RecycleBinService.cs`, the Restore page; the plan named `IDatabaseBackupService`): the deleted
  topics and posts, restoring and erasing one topic or post (false for one of another board), and the bulk erases.
- `IPrivateMessageService` gets `CountBoardMessages` and `PruneAllAsync` (the Pm page), `IAttachmentService`
  `GetBoardAttachments` and an admin `DeleteAsync` (false for an attachment of a user of another board).
- Tests: `MaintenanceServiceTests.cs` (host check, RunSql, event log, mail), `RecycleBinServiceTests.cs` (recycle
  bin, attachments and private messages of the board).

### Part 4: board settings, host settings and the backup settings

- `ISettingsAdminService` (`SettingsAdminService.cs`): the board, the access masks of the board, the default access
  mask of new forums and `Save(SaveBoardSettingsCommand)` (`ADMIN_EDITBOARD` `MSG_NAME_BOARD`, `ADMIN_BOARDSETTINGS`
  `MSG_DIGEST_HOURS`; the name, the culture with its language file, the save of the registry and the reset of the
  cached settings). As the plan says, the mapping of the fields stays in the page: the command carries an
  `Action<BoardSettings>` that sets them. The interface and the command are in `YAFNET.Core/Services/Admin`
  (namespace `YAF.Core.Services.Admin`), not in YAFNET.Types, because `BoardSettings` is in YAFNET.Configuration.
- `IDatabaseBackupService.SaveSettings(host, enabled, keep)`: the host settings of the nightly backup (an invalid
  number, `null`, keeps the setting) and the start of the backup task; it throws for other users.
- `IMaintenanceService.GetSqlVersionAsync(host)` for the HostSettings page. The rest of HostSettings uses
  `BoardSettingsService` and the caches as before (no data access).
- Tests: `SettingsAdminServiceTests.cs`.

### Part 5: admin dashboard and test data

- `IAdminDashboardService` (`AdminDashboardService.cs`, the Admin page): the page access of the admin (host admins
  use all pages), the unapproved users of the board (the newest first), a new verification mail (access denied for
  another user), the approval, the IP ban of an active user (false when the address is banned already; the check
  looks at the bans of all boards, as before), the cached statistics, the database size (null when it can't be
  read) and the active users and their IP addresses. The delete of unapproved users stays in the page
  (`IAspNetUsersHelper`).
- `ITestDataService` (`TestDataService.cs`, host admins only, it throws for other users): the lists of the page and
  `CreateAsync(host, TestDataInputModel)`, which returns a `TestDataReport` (the text and the notices, e.g. a user
  that was not created, which the page shows in their order). The generator code of the page moved unchanged into a
  private `Generator` class of the service (the page user is the actor). The plan's "rewrite on top of the new
  services" was not done: the generator creates boards, forums, topics and posts in other boards, which the board
  services don't allow, and the rewrite would change the generated data.
- Kept as is: the logger category of the test data report is now `TestDataService`.
- Tests: `AdminDashboardServiceTests.cs`, `TestDataServiceTests.cs`.
- With this part the admin pages no longer access the database; the allow-list keeps the posting pages, Install
  and SiteMap (20-12).
