# 20-08 – Social features service

Prerequisite: 20-01. Low priority for the website goal. Do it after 20-02..20-07.

| Area | Source | Service |
|---|---|---|
| Friends / buddies | `MyFriends.cshtml.cs`, `FriendsController`, `YAFNET.Core/Services/Friends.cs` (`IFriends` already exists) | extend `IFriends` with actor-based methods, move page logic |
| Ignore users | `Profile/BlockOptions`, `IgnoredUserController`, `UserIgnored.cs` | `IUserIgnored` (exists) |
| Albums | `Albums`, `Album`, `EditAlbumImages` (543), `AlbumController`, `AlbumsController`, `Services/Album.cs` | `IAlbumService` (extend `IAlbum`) |
| Polls | `PollEdit` (452), `PollController`, `Services/PollService.cs` | `IPollService`: create/edit/vote/close. Polls are useful for custom content too ("community vote on a submission") |
| Thanks / reactions / reputation | `ReactionController`, `ReputationController`, `Services/Reactions.cs`, `Reputation.cs` | already services. Only make them actor-based |
| E-mail a user / topic | `Email.cshtml.cs`, `EmailTopic.cshtml.cs` | `IUserMailService.SendToUserAsync`, `SendTopicLinkAsync` |
| Private messages | `MyMessages` (246) | check whether PMs are still in the code base (`PrivateMessage` model exists) → `IPrivateMessageService` |
| Activity stream | `MyAccount`, `Notification`, `Services/ActivityStream.cs` | moves to 40-x (notification inbox) |
| Achievements | `MyAchievements`, `AchievementService` | already a service. Only actor-based |

Steps: one sub-area per commit, same recipe as in the overview. Existing `I*` services get
**new overloads that take `IForumActor`**. Keep the old signatures until 20-13, then remove them.

## Implementation notes

### Friends and email to a user

- `IFriends` has actor-based overloads of every method, plus `RemoveRequest`, `ApproveRequest(actor, userId)`
  (it returns the name, or null when there was no request), `GetFriends`, `GetReceivedRequests` and
  `GetSentRequests`. The old methods without an actor call the new ones with `ICurrentForumUser` (same behaviour).
  20-13 removes them. Sonar's S4136 wants overloads next to each other, so the members are grouped by name.
- `IUserMailService` / `UserMailService` (`Services/Social`): `GetRecipientAsync` holds the checks of the
  email page, and `SendToUserAsync` sends the email (subject and text, at most 5 emails an hour, the error
  message for admins). The log source stays "YAF.Pages.EmailModel". The page keeps its own check that the user is
  signed in with an account (`AspNetUser`). The service also refuses guests.
- Pages converted (and copied to YAFNET.RazorPages): `MyFriends`, `Email` (off the allow-list). The email page no
  longer takes `IMemoryCache` in its constructor.
- `IgnoredUserController`, `FriendsController` and the other controllers of this part are left for 20-12.
- Tests: `Tests/YAFNET.Tests/Services/Social/FriendsAndMailServiceTests.cs`.

### Notifications and topic lists of the account

- `IUserNotificationService` / `UserNotificationService` (`Services/Social`): the notification page's list and
  its mark-as-read actions. This is a stop-gap until the notification inbox of 40-x replaces it.
- `ITopicQueryService.GetTopicList(actor, TopicListMode, since, pageIndex, pageSize)`: the active, unanswered,
  watched and own topics of the `MyTopics` page. An unknown mode gives an empty list, as before. The lists join
  ActiveAccess, so the service fills it for the actor.
- Pages converted (and copied): `Notification`, `MyTopics` (off the allow-list).
- Tests: `Services/Social/UserNotificationServiceTests.cs`, `QueryServiceTests.Topic_Lists_Of_The_Account`.

### Private messages

- PMs are still in the code base (`PrivateMessage` model, `MyMessages` page with the conversations).
- `IPrivateMessageService` (`YAFNET.Types/Interfaces/Services/Social/`, implemented in
  `YAFNET.Core/Services/Social/PrivateMessageService.cs`):
  - `GetConversationsAsync(actor)` returns `PrivateMessageConversations` (the users of the conversations, the
    ones with unread messages first, then the latest; the unread counts; the last message of each conversation).
    The ordering, the unread counts and the last messages moved from the page.
  - `GetConversationPartnerAsync(actor, userId)`: the user of a conversation, null for the actor or for a user
    the actor cannot write to (the checks of the page).
  - `GetLatestConversationUserAsync(actor)`.
- `MyMessages` uses the service; the RazorPages copy is updated. Tests: `Services/Social/PrivateMessageServiceTests.cs`.

### Albums

- `IAlbum` is extended (the plan's `IAlbumService`); the new members are in `YAFNET.Core/Services/Album.Pages.cs`
  (`Album` is now partial):
  - reading: `GetAlbumOwnerAsync` (an approved user), `GetUserAlbum`, `GetAlbumsPaged` (with the image count of
    each album), `GetImagesPaged`, `GetLimitsAsync(actor)` → `AlbumLimits(Albums, ImagesPerAlbum, AlbumsUsed)`;
  - own albums: `IsOwnAlbum(actor, albumId)` (albums enabled, not a guest), `GetOwnAlbum`, `SetCover`
    (null removes it, only an image of the album), `UpdateTitle` (stored html encoded), `DeleteAlbumAsync`,
    `DeleteImageAsync` (the upload folder is resolved in the service), `UploadImagesAsync(actor, albumId, title,
    files)` → `(AlbumId, ServiceResult)`.
- The upload keeps its messages: `NO_FILE`, `FILEERROR`, `ALBUMS_COUNT_LIMIT`, `IMAGES_COUNT_LIMIT` (warning),
  `ERROR_TOOBIG` (danger). An empty file or a text file fails without a message, as before: the result is a
  failure without a tag, and the page shows only failures with a tag. Exceptions are still logged by the page.
- `Album`, `Albums` and `EditAlbumImages` use the service; the RazorPages copies are updated.
  `AlbumController`/`AlbumsController` move in 20-12. Tests: `Services/Social/AlbumServiceTests.cs`.

### Polls

- `IPollService` (`YAFNET.Types/Interfaces/Services/Social/`), implemented by the existing `PollService`
  (partial, `PollService.Edit.cs`; registered as `IPollService` too):
  - `GetPollEditAsync(actor, topicId, pollId)`: the form values (the poll, or empty values with as many choices
    as allowed);
  - `SavePollAsync(actor, topicId, input)`: changes the poll of the topic or creates one and attaches it.
  - The access checks of the page (poll right in the forum of the topic; a new poll only for an own topic
    without a poll, moderators any topic; a guest owns a guest topic only from the own address; a poll only
    by its owner or a moderator) use `IForumAccessService.GetRightsAsync` for the forum of the topic.
    Access denied and "invalid" (not found) stay as they were.
  - The removed `CanCreatePoll` of the page was always true after the access check (the topic is known).
  - Kept as found: an edited poll with one choice less than allowed gets no empty field (the count of the
    old page), so the last choice cannot be added. Reported, not fixed.
- Voting and closing stay in `PollController` until 20-12. Tests: `Services/Social/PollEditServiceTests.cs`.
