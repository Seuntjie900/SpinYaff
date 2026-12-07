# Services catalogue

The business logic of the forum lives in injectable services (workstream 20). Pages, controllers and view
components call them; they don't use `GetRepository<T>()`, `IRepository<T>` or `IDbAccess`. The test
`Tests/YAFNET.Tests/Architecture/LayeringTests.cs` enforces that for `YetAnotherForum.NET/Pages`,
`YetAnotherForum.NET/ViewComponents`, `YAFNET.Core/Controllers` and the copies in `YAFNET.RazorPages`.

This page lists the services for developers of custom pages. The interfaces are in `YAFNET.Types`
(namespace `YAF.Types.Interfaces.Services`); `ISettingsAdminService` is in `YAFNET.Core` because it uses
`BoardSettings`.

## The basics

**Getting a service.** In a page, controller or view component: `this.Get<IForumQueryService>()`. The services
are registered per request (`[ExportService(ServiceLifetimeScope.InstancePerScope)]`).

**The actor.** Methods that act for a user take an `IForumActor` (board, user, guest/admin/host admin flags, IP
address, display name). For the user of the request use `this.Get<ICurrentForumUser>()`; for another user (a
background job, a test) use `this.Get<IForumActorFactory>().ForUser(userId)`. The services check the rights of the
actor themselves (forum access, moderator, admin, own data).

**Results.** Commands return a `ServiceResult` (or `ServiceResult<T>`): `Succeeded`, `Failure`
(`Validation`, `NotFound`, `AccessDenied`, ...), `Severity` and `Error` (a localization page and tag with
arguments). In a page:

```csharp
var result = await this.Get<IPostingService>().ReplyAsync(this.Get<ICurrentForumUser>(), command);

if (!result.Succeeded)
{
    // NotFound → the info page, AccessDenied → the access denied page, otherwise the message
    return this.FailureResult(result);
}
```

`this.NotifyIfFailed(result)` only shows the message. Controllers use
`this.Get<ILocalization>().GetErrorText(result.Error)`.

**Queries** return the data or `null` / empty when the actor can't see it. Admin services check that the ids
belong to the board of the admin (`IsBoard...` methods) and deny other boards.

**Use them, don't implement them.** The service interfaces are implemented by the forum only, so a minor release
may add members to them (versioning policy, `docs/extensions.md`). An extension calls them; it does not implement
or replace them. The interfaces an extension implements are the extension points: `IForumExtension`,
`INavigationContributor`, `IPageSecurityRule`, `IForumRequirement`, `ILanguageResourceSource`,
`INotificationTypeProvider`, `INotificationChannel`, `IRecipientResolver`, `INotificationRenderer`,
`IExternalLinkRenderer` and `IHandleEvent<T>` / `IHandleEventAsync<T>`.

**Unsupported services.** `IUserNotificationService`, `IMaintenanceService`, `ITestDataService` and
`IDatabaseBackupService` serve the forum's own pages and are not part of the public API (`[EditorBrowsable(Never)]`);
they can change in any release. They are marked "(unsupported)" below.

## An example custom page

```csharp
public class LatestDiscussionModel : ForumPage
{
    public List<PagedTopic> Topics { get; private set; }

    public LatestDiscussionModel()
        : base("LATEST_DISCUSSION", ForumPages.Index)
    {
    }

    public async Task<IActionResult> OnGetAsync(int f)
    {
        var actor = this.Get<ICurrentForumUser>();

        // null / empty when the user cannot read the forum
        this.Topics = await this.Get<ITopicQueryService>().GetTopicsAsync(actor, f, DateTime.MinValue, 0, 20);

        if (this.Topics.Count == 0 && !await this.Get<IForumAccessService>().HasRightAsync(actor, f, ForumRight.Read))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        return this.Page();
    }

    public async Task<IActionResult> OnPostWatchAsync(int f)
    {
        var result = await this.Get<IForumQueryService>().SetForumWatchAsync(this.Get<ICurrentForumUser>(), f, true);

        return this.NotifyIfFailed(result) ? this.Page() : this.RedirectToPage();
    }
}
```

More examples of single calls:

```csharp
var actor = this.Get<ICurrentForumUser>();

// can the user moderate the forum?
var canModerate = await this.Get<IForumAccessService>().CanModerateAsync(actor, forumId);

// the posts of a topic (null when the topic can't be read)
var topic = await this.Get<ITopicQueryService>().GetTopicAsync(actor, topicId);

// lock a topic (moderators)
var locked = await this.Get<ITopicService>().SetLockedAsync(actor, topicId, true);

// report a post
var reported = await this.Get<IMessageReportService>().ReportAsync(actor, messageId, "Spam");

// the watched topics of the user
var (watched, count) = await this.Get<ISubscriptionService>().GetWatchedTopicsAsync(actor, 0, 20);

// an admin page: the ranks of the board
var ranks = await this.Get<IRankAdminService>().ListAsync(actor);
```

Check the XML documentation of each method for its parameters and the errors it returns.

## The services

### Access

| Interface | What it is for | Methods |
| --- | --- | --- |
| `IForumAccessService` | The rights of any user in any forum ("can user X do Y in forum Z"). | `CanModerateAsync`, `CanReadMessageAsync`, `CanReadTopicAsync`, `GetForumIdsWithRightAsync`, `GetRightsAsync`, `GetUserIdsWithRightAsync`, `GetUsersWithRightAsync`, `HasRightAsync` |

### Accounts

| Interface | What it is for | Methods |
| --- | --- | --- |
| `IAccountService` | The accounts of the forum: registration, e-mail verification, sign in (with two factor authentication), sign out, password reset and change, deleting the own account. The operations of the forum's own account management are denied (`ServiceFailure.AccessDenied`) when the host application manages the accounts, like the pages (sign in, sign out and the self registration stay available, the host redirects them). | `ChangePasswordAsync`, `ConfirmEmailAsync`, `DeleteAccountAsync`, `GetRegistrationProfileFieldsAsync`, `RegisterAsync`, `ResendVerificationAsync`, `ResetPasswordAsync`, `SendPasswordResetAsync`, `SignInAsync`, `SignOutAsync`, `VerifyTwoFactorAsync` |

### Posting

| Interface | What it is for | Methods |
| --- | --- | --- |
| `IPostingService` | Creating topics, replying and editing messages: validation, access, flood delay, spam check, approval, watch, tags, notifications and the activity stream. | `CanDeleteAsync`, `CanEditAsync`, `CanRestoreAsync`, `CheckFloodDelayAsync`, `CreateTopicAsync`, `DeleteMessageAsync`, `EditAsync`, `MoveMessageAsync`, `QuickReplyAsync`, `ReplyAsync`, `RestoreHistoryAsync`, `RestoreMessageAsync`, `SplitToNewTopicAsync`, `ValidateEditAsync`, `ValidateNewTopic`, `ValidateReply` |
| `ITopicService` | Moderating and watching topics: lock, delete, move, watch. | `DeleteTopicAsync`, `IsWatchingAsync`, `MoveTopicAsync`, `SetLockedAsync`, `SetWatchAsync`, `ToggleAnswerAsync` |

### Queries

| Interface | What it is for | Methods |
| --- | --- | --- |
| `IForumQueryService` | Reading the forums of a board and watching forums. | `GetForum`, `GetForumSelectPage`, `GetForumsWithAccess`, `GetReadableForums`, `IsWatchingForumAsync`, `SearchForumSelect`, `SearchForums`, `SetForumWatchAsync`, `WatchAllForumsAsync` |
| `ITopicQueryService` | Reading topics and their posts: what a custom page shows as the "discussion" of a topic. The methods with an actor return nothing (`null` / empty) when the actor cannot read the forum. The methods that only take ids (the messages, replies, revisions and tags of the posting pages, the cached topics of a forum) do not check the access: the caller has checked the forum already. | `CanListMoveTargets`, `CanReadMessage`, `FindMessageAsync`, `GetAdjacentTopicAsync`, `GetAnnouncementsAsync`, `GetBoardTagsAsync`, `GetForumTopicsCached`, `GetForumTopicsPaged`, `GetMessage`, `GetMessageRevisions`, `GetMessages`, `GetPostsAsync`, `GetReplies`, `GetTopicAsync`, `GetTopicList`, `GetTopicTags`, `GetTopicsAsync`, `MarkMessageNotificationSeen`, `MarkTopicNotificationsSeen`, `ShowDeletedAsync` |

### Moderation

| Interface | What it is for | Methods |
| --- | --- | --- |
| `IMessageReportService` | Reporting posts to the moderators. | `ReportAsync` |
| `IModerationService` | The moderation of the forums: the posts that wait for the approval, the reported posts, the topics of a forum and the forum access of single users. Allowed for the moderators of the forum and the admins (like the moderation pages); the forum access of users only for admins. | `ApproveMessageAsync`, `CopyOverReportedAsync`, `DeleteReportedMessageAsync`, `GetForumTopicsAsync`, `GetForumUsersAsync`, `GetMessageTopicAsync`, `GetOverviewAsync`, `GetReportedAsync`, `GetUnapprovedAsync`, `IsTopicInForumAsync`, `RejectMessageAsync`, `RemoveUserForumAccessAsync`, `ResolveReportAsync`, `SetUserForumAccessAsync` |

### Profiles

| Interface | What it is for | Methods |
| --- | --- | --- |
| `IAttachmentService` | The attachments: the attachments page of the profile, the upload and the attachments of the editor, and the download. | `CountOwn`, `DeleteAsync`, `DeleteOwnAsync`, `GetAsync`, `GetBoardAttachments`, `GetOwn`, `GetOwnPaged`, `GetUserAttachmentsAsync`, `IncrementDownloadAsync`, `Save` |
| `IMemberQueryService` | The read side of the members: the profile of a user, the account page, the team, the active users and the members list. | `FindUsersAsync`, `GetActiveUsers`, `GetAlbums`, `GetBoardActiveAsync`, `GetBoardGroups`, `GetCustomProfile`, `GetFriends`, `GetGroups`, `GetLastPosts`, `GetOnlineUsers`, `GetRanks`, `GetReadableForumAsync`, `GetRecentRegistrationsAsync`, `GetTeamAdminsAsync`, `GetTeamModeratorsAsync`, `GetThanksReceived`, `GetTimeline`, `GetUser`, `GetUserAsync`, `HasFriend` |
| `ISubscriptionService` | The subscriptions of a user: the watched forums and topics and the notification settings (the subscriptions page). | `DeleteDeviceSubscriptionAsync`, `GetDeviceSubscriptionsAsync`, `GetWatchedForumsAsync`, `GetWatchedTopicsAsync`, `SaveDeviceSubscriptionAsync`, `UnwatchForumsAsync`, `UnwatchTopicsAsync`, `UpdateNotificationSettingsAsync` |
| `IUserProfileService` | The profile and the settings of a user (the profile pages). A user changes the own profile, an admin the profile of any user of the board (the admin's edit user pages). | `DeleteAvatarAsync`, `DisableTwoFactorAsync`, `EnableTwoFactorAsync`, `GetAvatarGallery`, `GetCustomProfileAsync`, `GetIgnoredUsersAsync`, `GetSignatureRulesAsync`, `SetGalleryAvatarAsync`, `UpdateBlockOptionsAsync`, `UpdateProfileAsync`, `UpdateSettingsAsync`, `UpdateSignatureAsync`, `UploadAvatarAsync`, `ValidateSignatureAsync` |

### Social

| Interface | What it is for | Methods |
| --- | --- | --- |
| `IPollService` | Creating and editing the poll of a topic (the PollEdit page). | `GetPollEditAsync`, `RemovePoll`, `SavePollAsync`, `VoteAsync` |
| `IPrivateMessageService` | The private messages (the messages page). | `CountBoardMessages`, `GetConversationPartnerAsync`, `GetConversationsAsync`, `GetLatestConversationUserAsync`, `PruneAllAsync` |
| `IUserMailService` | Emails from one user to another (the email page of a user). | `GetRecipientAsync`, `SendToUserAsync` |
| `IUserNotificationService` (unsupported) | The notifications of a user (the notification page; the notification inbox of 40-x replaces it). | `GetNotificationPageAsync`, `GetNotifications`, `MarkAchievementRead`, `MarkAllRead`, `MarkRead` |

### Admin

| Interface | What it is for | Methods |
| --- | --- | --- |
| `IAccessMaskAdminService` | The access masks of the board (the AccessMasks and EditAccessMask admin pages). | `DeleteAsync`, `GetAsync`, `GetNextSortOrderAsync`, `IsBoardAccessMask`, `ListAsync`, `SaveAsync` |
| `IAchievementAdminService` | The achievements of the board (the Achievements and EditAchievement admin pages). | `CheckAllAsync`, `DeleteAsync`, `Get`, `GetUserCountAsync`, `IsBoardAchievement`, `List`, `SaveAsync` |
| `IAdminDashboardService` | The admin dashboard (the Admin page): the statistics, the unapproved users and the active users. | `ApproveAsync`, `BanIpAsync`, `GetActiveIps`, `GetActiveUsers`, `GetDatabaseSizeAsync`, `GetStatsAsync`, `GetUnapprovedUsersAsync`, `HasPageAccess`, `ResendVerificationAsync` |
| `IAdminPageAccessService` | The admin pages that are granted to the admins of the board (the PageAccessList and PageAccessEdit pages of the host admin). The pages of the host admin are never granted. | `GetAccess`, `GetOverviewAsync`, `GrantAll`, `RevokeAll`, `SetAccess` |
| `IBBCodeAdminService` | The bb code extensions of the board (the BBCodes and EditBBCode admin pages). | `DeleteAsync`, `ExportAsync`, `Get`, `GetDefaultNames`, `IsBoardBBCode`, `ListPaged`, `RestoreAsync`, `SaveAsync` |
| `IBanAdminService` | The ban lists of the board: IP addresses, names, emails, user agents and countries (the Banned* admin pages). | `DeleteAsync`, `ExportAsync`, `Get`, `GetPaged`, `ImportAbuseIpDbBlackListAsync`, `Save`, `Test` |
| `IBoardAdminService` | The boards (the Boards and EditBoard admin pages of the host admin). | `DeleteAsync`, `Get`, `GetCulture`, `ListAsync`, `SaveAsync` |
| `ICategoryAdminService` | The categories of the board (the EditCategory admin page and the categories of the Forums page). | `DeleteAsync`, `GetNextSortOrder`, `IsBoardCategory`, `List`, `SaveAsync`, `SaveOrderAsync`, `SortAll` |
| `IEventLogService` | The event log of the board (the EventLog and SpamLog admin pages). | `CountByType`, `DeleteAsync`, `ListPaged` |
| `IForumAdminService` | The forums of the board (the Forums, EditForum and DeleteForum admin pages). | `DeleteAsync`, `Get`, `GetAccess`, `GetNextSortOrder`, `GetParentForums`, `GetSubForumCount`, `IsBoardForum`, `ListAll`, `SaveAsync`, `SaveOrderAsync`, `SortAll` |
| `IGroupAdminService` | The roles (groups) of the board and the access of a role to the forums (the Groups and EditGroup admin pages). The roles of the identity provider are kept in sync. | `AddAsync`, `DeleteAsync`, `DeleteProviderRoleAsync`, `Get`, `GetAccessMasks`, `GetForumAccess`, `GetForumAccessTree`, `GetList`, `IsBoardGroup`, `SaveAsync`, `SetForumAccessAsync`, `SyncRolesAsync` |
| `IMailAdminService` | The mails of the admins to the members of a role (the Mail admin page). | `GetRoles`, `SendToRoleAsync` |
| `IMaintenanceService` (unsupported) | The maintenance of the database (the ReIndex and RunSql admin pages of the host admin). | `ChangeRecoveryModeAsync`, `GetDatabaseSizeAsync`, `GetFragmentationInfoAsync`, `GetServerInfo`, `GetSqlVersionAsync`, `ReIndexAsync`, `RunSql`, `ShrinkAsync` |
| `IMedalAdminService` | The medals of the board and their awards (the Medals and EditMedal admin pages). | `Delete`, `Get`, `GetCategories`, `GetGroupAward`, `GetGroupAwards`, `GetGroups`, `GetUserAward`, `GetUserAwards`, `IsBoardMedal`, `List`, `RemoveGroupAsync`, `RemoveUserAsync`, `Save`, `SaveGroupAward`, `SaveUserAwardAsync` |
| `IProfileDefinitionAdminService` | The custom profile fields of the board (the ProfileDefinitions admin page). | `DeleteAsync`, `Get`, `ListAsync`, `SaveAsync` |
| `IRankAdminService` | The ranks of the board (the Ranks and EditRank admin pages). | `DeleteAsync`, `Get`, `GetOtherStartRankName`, `IsBoardRank`, `ListAsync`, `SaveAsync` |
| `IRecycleBinService` | The deleted topics and posts of the board (the Restore admin page). | `DeleteAllPostsAsync`, `DeleteAllTopicsAsync`, `DeleteEmptyTopicsAsync`, `DeletePostAsync`, `DeleteTopicAsync`, `GetDeletedMessagesPaged`, `GetDeletedTopicsPaged`, `RestorePostAsync`, `RestoreTopicAsync` |
| `ITagAdminService` | The tags of the board (the Tags admin page). | `DeleteAsync`, `ListAsync` |
| `ITestDataService` (unsupported) | The test data generator (the TestData admin page, host admins only). | `CreateAsync`, `GetAccessMasksAsync`, `GetBoardsAsync`, `GetCategories`, `GetForums`, `GetTopics` |
| `IUserAdminService` | The user management of the admins (the user editor and its tabs). | `ApproveAsync`, `BulkApproveAsync`, `BulkDeleteAsync`, `BulkSetRoleAsync`, `BulkSuspendAsync`, `BulkUnsuspendAsync`, `DeleteAttachmentsAsync`, `DeleteAvatarAsync`, `DeleteUserAsync`, `GetAttachments`, `GetListRanks`, `GetListRoles`, `GetOpenedUser`, `GetPostsAndAddresses`, `GetRoles`, `GetUsersForExport`, `GetUsersPaged`, `KillAsync`, `LockInactiveAccountsAsync`, `OpenUserAsync`, `SetGalleryAvatarAsync`, `SetPointsAsync`, `SetRolesAsync`, `SuspendAsync`, `UnlockAsync`, `UnsuspendAsync`, `UpdateInfoAsync`, `UpdateProfileAsync`, `UpdateSettingsAsync`, `UpdateSignatureAsync`, `UploadAvatarAsync`, `ValidateSignatureAsync` |
| `IWordListAdminService` | The spam words and the replace words of the board (the SpamWords and ReplaceWords admin pages). | `DeleteReplaceWordAsync`, `DeleteSpamWordAsync`, `ExportReplaceWordsAsync`, `ExportSpamWordsAsync`, `GetReplaceWord`, `GetReplaceWordsAsync`, `GetSpamWord`, `GetSpamWordsPaged`, `SaveReplaceWordAsync`, `SaveSpamWordAsync` |
| `ISettingsAdminService` | The settings of a board (the Settings admin page). | `GetAccessMasksAsync`, `GetBoardAsync`, `GetDefaultForumAccessMaskId`, `Save` |

### Other services with actor methods

The older services next to them (`YAF.Types.Interfaces.Services`) got actor-based methods in workstream 20:

| Interface | What it is for |
| --- | --- |
| `IFriends` | Friends and friend requests (`AddRequest`, `ApproveRequest`, `DenyRequest`, `Remove`, `IsBuddy`, ...); every method takes the actor (20-13 removed the methods without one). |
| `IAlbum` | The albums and images of a user (`UploadImagesAsync`, `SetCover`, `UpdateTitle`, `DeleteAlbumAsync`, `GetLimitsAsync`, ...). |
| `IReactions` | The reactions to a post (`ReactAsync`). |
| `IReputation` | The reputation votes (`CanVoteAsync`, `VoteUpAsync`, `VoteDownAsync`). |
| `IAchievementService` | The achievements of the users. |
| `IDatabaseBackupService` (unsupported) | The database backup settings of the host admin (`SaveSettings`). |
| `ICurrentForumUser`, `IForumActorFactory` | The actor of the request, and actors for other users. |

## Notes

- `ITopicQueryService`: the methods with an actor check the read access; the methods that only take ids
  (`GetMessage`, `GetMessages`, `GetReplies`, `GetMessageRevisions`, `GetTopicTags`, `GetForumTopicsCached`) do not,
  the caller checks the forum first.
- `IMemberQueryService.GetUser` / `GetUserAsync` and `IForumQueryService.GetForum` read by id without access checks.
- The services raise the same events (`UpdateUserEvent`, ...) and clear the same caches as the pages did.
