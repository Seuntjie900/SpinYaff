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
