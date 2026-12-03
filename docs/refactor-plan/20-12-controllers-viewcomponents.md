# 20-12 – API controllers and view components

The same refactoring for the non-page entry points. Do each controller together with the
matching area part where possible (listed below). This file lists what is left over.

## Controllers (`YAFNET.Core/Controllers`, base `ForumBaseController`)

| Controller | Goes with |
|---|---|
| `PostsController`, `TopicController`, `MultiQuoteController` | 20-12 (deferred from 20-03; use `IPostingService` / `ITopicService` / `IForumAccessService`) |
| `ForumController`, `AccessMaskController` | 20-10 |
| `AvatarController`, `UserController`, `UserInfoController`, `AttachmentController`, `AttachmentsController`, `FileUploadController` | 20-07 |
| `FriendsController`, `IgnoredUserController`, `AlbumController`, `AlbumsController`, `PollController`, `ReactionController`, `ReputationController` | 20-08 |
| `NotifyController`, `SubscriptionController` | 40-x |
| `SearchController` | 50-07 (search) |
| `TagsController`, `CustomBBCodesController`, `AchievementController`, `StatsController`, `LoginBoxController`, `FeedController`, `PwaController` | here |
| `Controllers/Modals/*` | the area of each modal |

## View components

`YetAnotherForum.NET/ViewComponents/*` and `Pages/Components/*`: list them with
`ls YetAnotherForum.NET/ViewComponents` and move any `GetRepository` calls into the query
services (20-05 `IForumQueryService`, 20-07 `IMemberQueryService`, a new
`IBoardStatsService` for the stats/"who is online" boxes).

## Done when

`grep -rn "GetRepository<\|DbAccess" YAFNET.Core/Controllers YetAnotherForum.NET/ViewComponents`
returns nothing.

## Implementation notes

### Part 1: the admin dialogs and the forum select

- `MedalController`: `IMedalAdminService.SaveUserAwardAsync` (`ADMIN_EDITMEDAL` `MSG_VALID_USER`; not found for a
  medal or user of another board, which the controller answers with "bad request" as before; a new award is mailed
  when the board mails medal awards) and `SaveGroupAward`.
- `SpamWordsController`, `ReplaceWordsController`: `IWordListAdminService.SaveSpamWordAsync` and
  `SaveReplaceWordAsync` (html is removed from the good word in the service); the XML import keeps the parsing in
  the controller and uses `GetReplaceWordsAsync` and `SaveReplaceWordAsync`.
- `ProfileDefinitionController`: `IProfileDefinitionAdminService.SaveAsync(EditProfileDefinitionModal)`
  (`NEED_NAME`; not found for a field of another board).
- The five ban controllers: `IBanAdminService.Save<T>` (the mask checks stay in the controllers; a saved IP ban is
  logged by the service when the board logs them). The imports use `IDataImporter` as before.
- `AccessMaskController`: `IGroupAdminService.SetForumAccessAsync` (false for a role, mask or forum of another
  board; "bad request" as before).
- `ForumController` (the forum selects): `IForumQueryService.SearchForumSelect` and `GetForumSelectPage`.
- Kept as is: the logger category of a saved IP ban is now `BanAdminService`.
- Tests: `AdminDialogServiceTests.cs`.

### Part 2: polls, reactions, reputation, friends and albums

- `PollController`: `IPollService.RemovePoll` (not found or access denied, which the controller answers with the
  "invalid" info page as before) and `VoteAsync` (not found when the ids don't belong together or the voter has no
  access; otherwise the topic and the warning, `PollVoteResult`, which the controller shows). The code is in
  `PollService.Vote.cs`.
- `ReactionController`: `IReactions.ReactAsync` (false for guests, the own messages and messages the user can't
  read).
- `ReputationController`: `IReputation.CanVoteAsync`, `VoteUpAsync` (with the achievement check) and
  `VoteDownAsync`.
- `FriendsController`: `IMemberQueryService.GetUser`.
- `Albums` and `AlbumController`: `IAlbum.GetImageAsync`, `IncrementImageDownloadAsync`, `GetAlbumImages`,
  `GetUserImagesPaged` and `GetUserImageCount` (`Album.Images.cs`).
- The test board context registers `IPollService`, `IAlbum` and `IMemberQueryService`.
- Tests: `Services/Social/SocialControllerServiceTests.cs`.

### Part 3: uploads, attachments, avatars and the user search

- `FileUploadController`: `IAttachmentService.Save` (the file handling stays in the controller).
- `AttachmentController` (the list and the previews of the editor): `IAttachmentService.GetOwnPaged`, `CountOwn` and
  `GetOwn`.
- `AttachmentsController` (the download): `IAttachmentService.GetAsync` and `IncrementDownloadAsync`; the signed
  link and the download access are checked in the controller as before.
- `AvatarController`: `IMemberQueryService.GetUser`.
- `UserController` (the mentions): `IMemberQueryService.FindUsersAsync` (the filters of ignored, deleted and not
  approved users stay in the controller).
- `UserInfoController`: `IMemberQueryService.GetOnlineUsers` (the cached online list).
- The test board context registers `IAttachmentService`.
- Tests: `Services/Profiles/UserControllerServiceTests.cs`.
